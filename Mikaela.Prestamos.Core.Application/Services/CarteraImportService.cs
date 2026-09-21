using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Repository;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class CarteraImportService : ICarteraImportService
    {
        private readonly PrestamosDbContext _context;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CarteraImportService(
            PrestamosDbContext context,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser,
            IUnitOfWork unitOfWork)
        {
            _context = context;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Validación de solo lectura: parsea el archivo, resuelve catálogos y reporta
        /// errores por fila SIN escribir nada en la base de datos.
        /// </summary>
        public async Task<CarteraImportResultDto> ValidarAsync(byte[] archivo, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            Trace($"ValidarAsync inicio tenant={tenantId} bytes={archivo?.Length}");
            var preparacion = await PrepararCargaAsync(archivo, tenantId, cancellationToken);
            Trace($"ValidarAsync fin errores={preparacion.Resultado.Errores.Count} prestamos={preparacion.Resultado.PrestamosCreados} bloqueante={preparacion.ErrorBloqueante ?? "-"}");
            return preparacion.Resultado;
        }

        public async Task<CarteraImportResultDto> ImportarAsync(byte[] archivo, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            Trace($"ImportarAsync inicio tenant={tenantId} bytes={archivo?.Length}");
            var usuario = string.IsNullOrEmpty(_currentUser.UserId) ? "import" : _currentUser.UserId;
            var resultado = new CarteraImportResultDto();

            // 1) Validar todo el archivo primero (solo lectura). Si hay errores se aborta
            //    sin tocar la base de datos: el usuario corrige y reintenta.
            var preparacion = await PrepararCargaAsync(archivo, tenantId, cancellationToken);
            if (preparacion.ErrorBloqueante != null)
            {
                resultado.Errores.Add(new CarteraImportErrorDto
                {
                    Fila = "-",
                    Hoja = "Sistema",
                    Mensaje = preparacion.ErrorBloqueante,
                });
                return resultado;
            }

            if (preparacion.Resultado.Errores.Count > 0)
                return preparacion.Resultado;

            // 2) Consecutivo de recibos: se lee una sola vez y se incrementa en memoria.
            //    Evita el SaveChanges intermedio por pago que corrompía el ChangeTracker.
            var consecutivoRecibo = await ObtenerConsecutivoReciboAsync(tenantId, cancellationToken);
            Trace($"consecutivo_recibo={(consecutivoRecibo is null ? "NULL" : $"{consecutivoRecibo.Entidad}/{consecutivoRecibo.Codigo} valor={consecutivoRecibo.ValorActual}")}");
            if (consecutivoRecibo is null)
            {
                resultado.Errores.Add(new CarteraImportErrorDto
                {
                    Fila = "-",
                    Hoja = "Sistema",
                    Mensaje = "No hay un consecutivo configurado para la entidad 'Recibo'. Cree un consecutivo con Entidad='Recibo' o defina el parámetro general 'Consecutivo.Recibo'.",
                });
                return resultado;
            }

            // 3) Materializar TODO en una sola transacción con un único SaveChanges.
            using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                Trace("inicio materializacion");
                var valorRecibo = consecutivoRecibo.ValorActual;

                foreach (var fila in preparacion.Filas)
                {
                    foreach (var pago in fila.Prestamo.Pagos)
                        pago.NumeroRecibo = FormatearRecibo(++valorRecibo, consecutivoRecibo);

                    foreach (var cliente in fila.ClientesNuevos)
                        _context.Clientes.Add(cliente);

                    _context.Prestamos.Add(fila.Prestamo);
                    foreach (var cuota in fila.Cuotas)
                        _context.PlanesPago.Add(cuota);
                }

                foreach (var gestor in preparacion.GestoresNuevos)
                    _context.GestoresCobranza.Add(gestor);

                consecutivoRecibo.ValorActual = valorRecibo;
                _context.Consecutivos.Attach(consecutivoRecibo);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                Trace($"SaveChanges OK filas={preparacion.Filas.Count}");
                await _unitOfWork.CommitAsync(transaction, cancellationToken);
                Trace("Commit OK");

                var res = preparacion.Resultado;
                res.Success = true;
                res.GestoresCreados = preparacion.GestoresNuevos.Count;
                return res;
            }
            catch (Exception ex)
            {
                Trace($"SaveChanges ERROR: {ex.Message} {ex.InnerException?.Message}");
                await _unitOfWork.RollbackAsync(transaction, cancellationToken);
                // Se limpia el ChangeTracker para que ningún estado residual afecte
                // operaciones posteriores del request.
                _context.ChangeTracker.Clear();
                throw new InvalidOperationException($"No se pudo guardar la cartera. Ningún dato fue importado: {DetalleError(ex)}", ex);
            }
        }

        /// <summary>
        /// Concatena el detalle real del error (inner exception SQL + entidades del lote)
        /// para que el mensaje que llega al cliente sea diagnóstico y no solo genérico.
        /// </summary>
        private static string DetalleError(Exception ex)
        {
            var mensajes = new List<string>();
            if (ex is DbUpdateException due && due.Entries.Count > 0)
            {
                mensajes.Add($"Entidades del lote que fallaron: {string.Join(", ", due.Entries.Select(e => e.Entity.GetType().Name))}");
            }
            for (var e = ex; e != null; e = e.InnerException)
            {
                var msg = e.Message?.Trim();
                if (!string.IsNullOrWhiteSpace(msg) && !mensajes.Contains(msg))
                    mensajes.Add(msg);
            }
            return string.Join(" | ", mensajes);
        }

        /// <summary>
        /// Parsea y valida el archivo en memoria. No realiza ninguna escritura.
        /// </summary>
        private async Task<CargaPreparada> PrepararCargaAsync(byte[] archivo, Guid tenantId, CancellationToken cancellationToken)
        {
            var usuario = string.IsNullOrEmpty(_currentUser.UserId) ? "import" : _currentUser.UserId;
            var preparacion = new CargaPreparada();
            var resultado = preparacion.Resultado;
            var filaNumero = 1;

            // Modelo de amortización por defecto de la empresa.
            //  - Informe: interés simple (cuota = (capital + interés total) / nº pagos).
            //  - Sistema: usa el helper de amortización (Francés/Alemán/Americano/Flat/SoloInterés)
            //    parametrizado por empresa (Cartera.MetodoInteres, Cartera.TipoTasa).
            var parametrosEmpresa = await _context.ParametrosGenerales
                .AsNoTracking()
                .Where(p => p.TenantId == tenantId && (p.Clave == "Cartera.ModeloAmortizacion" || p.Clave == "Cartera.MetodoInteres" || p.Clave == "Cartera.TipoTasa"))
                .ToListAsync(cancellationToken);
            var modelo = ValorParam(parametrosEmpresa, "Cartera.ModeloAmortizacion", "informal");
            var metodoInteres = ParseCarteraInt(parametrosEmpresa, "Cartera.MetodoInteres", 1);
            var tipoTasa = ParseCarteraIntNullable(parametrosEmpresa, "Cartera.TipoTasa");
            Trace($"parametros_empresa={parametrosEmpresa.Count} modelo={modelo ?? "?"}");

            List<List<string?>>? tablaGestores = null;
            List<List<string?>>? tablaPagos = null;
            List<List<string?>>? tablaPrestamos = null;
            try
            {
                var hojas = ExcelLector.LeerHojas(archivo);
                tablaGestores = ObtenerTabla(hojas, "Gestores");
                tablaPagos = ObtenerTabla(hojas, "Pagos Históricos");
                tablaPrestamos = ObtenerTabla(hojas, "Préstamos");
            }
            catch (Exception ex)
            {
                Trace($"¿DEBE CORRER ACA: ExcelLector.LeerHojas lanzó {ex.GetType().Name}: {ex.Message} {ex.InnerException?.Message}");
                throw;
            }
            Trace($"hojas encontradas: Gestores={tablaGestores != null} Pagos={tablaPagos != null} Prestamos={tablaPrestamos != null}");

            if (tablaPrestamos == null)
            {
                preparacion.ErrorBloqueante = "La hoja 'Préstamos' no fue encontrada en el archivo.";
                return preparacion;
            }

            // Resolver catálogos de una sola vez.
            var catalogoTipoDoc = await ResolverCatalogoNombre<TipoDocumento>(cancellationToken);
            var catalogoTipoPersona = await ResolverCatalogoNombre<TipoPersona>(cancellationToken);
            var catalogoTipoPrestamo = await ResolverCatalogoNombre<TipoPrestamo>(cancellationToken);
            var catalogoEstadoPrestamo = await ResolverCatalogoNombre<EstadoPrestamo>(cancellationToken);
            var catalogoEstadoCuota = await ResolverCatalogoNombre<EstadoCuota>(cancellationToken);
            var catalogoTipoCuota = await ResolverCatalogoNombre<TipoCuota>(cancellationToken);
            var catalogoMetodoPago = await ResolverCatalogoNombre<MetodoPago>(cancellationToken);
            Trace($"catalogos: TipDoc={catalogoTipoDoc.Count} TipPer={catalogoTipoPersona.Count} TipPre={catalogoTipoPrestamo.Count} EstPre={catalogoEstadoPrestamo.Count} EstCuo={catalogoEstadoCuota.Count} TipCuo={catalogoTipoCuota.Count} MetPag={catalogoMetodoPago.Count}");

            // Datos existentes del tenant (solo lectura).
            var clientesExistentes = await _context.Clientes.AsNoTracking()
                .Where(c => c.TenantId == tenantId)
                .Select(c => new { c.Id, c.TipoDocumentoId, c.NumeroDocumento })
                .ToListAsync(cancellationToken);
            Trace($"clientes_existentes={clientesExistentes.Count}");
            var clientePorDocTipo = new Dictionary<string, Guid>();
            foreach (var c in clientesExistentes)
                clientePorDocTipo[ClaveCliente(c.TipoDocumentoId, c.NumeroDocumento)] = c.Id;

            var gestoresExistentes = await _context.GestoresCobranza.AsNoTracking()
                .Where(g => g.TenantId == tenantId)
                .Select(g => new { g.AuthUserId, g.NombreCompleto })
                .ToListAsync(cancellationToken);
            Trace($"gestores_existentes={gestoresExistentes.Count}");
            var gestorPorNombre = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var g in gestoresExistentes)
            {
                if (!gestorPorNombre.ContainsKey(g.NombreCompleto ?? ""))
                    gestorPorNombre[g.NombreCompleto ?? ""] = g.AuthUserId;
            }

            var codigosExistentes = await _context.Prestamos.AsNoTracking()
                .Where(p => p.TenantId == tenantId)
                .Select(p => p.Codigo)
                .ToListAsync(cancellationToken);
            var codigosExistentesSet = new HashSet<string>(codigosExistentes, StringComparer.OrdinalIgnoreCase);
            Trace($"prestamos_existentes={codigosExistentes.Count}");

            var monedaBase = await _context.Monedas.AsNoTracking()
                .FirstOrDefaultAsync(m => m.EsBase, cancellationToken);
            Trace($"moneda_base={(monedaBase is null ? "NULL" : monedaBase.Codigo)}");

            // ---- Gestores (hoja "Gestores") ----
            var gestoresHoja = new List<GestorCobranza>();
            if (tablaGestores != null)
            {
                foreach (var fila in FilasDesdeCabecera(tablaGestores, "Nombre completo"))
                {
                    var nombre = (Valor(fila, 0) ?? "").Trim();
                    if (nombre.Length == 0) continue;
                    if (gestorPorNombre.ContainsKey(nombre)) continue;

                    var gestor = new GestorCobranza
                    {
                        TenantId = tenantId,
                        AuthUserId = "gestor-" + Guid.NewGuid().ToString("N")[..16],
                        NombreCompleto = nombre,
                        Telefono = Nulo(Valor(fila, 1)),
                        Email = Nulo(Valor(fila, 2)),
                        CreatedBy = usuario,
                    };
                    gestorPorNombre[nombre] = gestor.AuthUserId;
                    gestoresHoja.Add(gestor);
                }
            }
            // Los gestores creados se registran en GestoresNuevos (IDs únicos por nombre).
            var gestoresNuevosPorNombre = new Dictionary<string, GestorCobranza>(StringComparer.OrdinalIgnoreCase);
            foreach (var gestor in gestoresHoja)
                gestoresNuevosPorNombre[gestor.NombreCompleto] = gestor;
            Trace($"gestores_hoja={gestoresHoja.Count}");

            // ---- Pagos: agrupar por código de préstamo ----
            var pagosPorPrestamo = new Dictionary<string, List<CarteraPagoRow>>(StringComparer.OrdinalIgnoreCase);
            if (tablaPagos != null)
            {
                foreach (var fila in FilasDesdeCabecera(tablaPagos, "Código préstamo"))
                {
                    var codigo = (Valor(fila, 0) ?? "").Trim();
                    if (codigo.Length == 0) continue;
                    var pago = new CarteraPagoRow
                    {
                        CodigoPrestamo = codigo,
                        FechaPago = ParseFecha(Valor(fila, 1), DateTime.UtcNow),
                        MontoPagado = ParseDecimal(Valor(fila, 2), 0),
                        MetodoPago = string.IsNullOrWhiteSpace(Valor(fila, 3)) ? "Efectivo" : Valor(fila, 3)!.Trim(),
                    };
                    if (!pagosPorPrestamo.TryGetValue(codigo, out var lista))
                        pagosPorPrestamo[codigo] = lista = new List<CarteraPagoRow>();
                    lista.Add(pago);
                }
            }

            // ---- Préstamos ----
            var codigosEnArchivo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var clientesNuevosPorClave = new Dictionary<string, Cliente>();
            var gestoresNuevosEnPrestamos = new List<GestorCobranza>();
            Trace("inicio procesamiento de filas");

            foreach (var fila in FilasDesdeCabecera(tablaPrestamos, "Código préstamo"))
            {
                filaNumero++;
                Trace($"--- fila {filaNumero} ---");

                try
                {
                    var row = ParsePrestamo(fila);
                    if (string.IsNullOrWhiteSpace(row.CodigoPrestamo)) continue;
                    // Omitir la fila de ejemplo de la plantilla.
                    if (row.NombreCompleto.Trim().StartsWith("Ejemplo", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.IsNullOrWhiteSpace(row.NombreCompleto) || string.IsNullOrWhiteSpace(row.NumeroDocumento))
                    {
                        resultado.Errores.Add(Error(filaNumero.ToString(), "Préstamos", row.CodigoPrestamo,
                            "Fila omitida: faltan 'Cliente' o 'Número de documento'."));
                        continue;
                    }
                    if (row.NumeroPagos <= 0 || row.MontoPrestado <= 0)
                    {
                        resultado.Errores.Add(Error(filaNumero.ToString(), "Préstamos", row.CodigoPrestamo,
                            "Fila omitida: 'Monto prestado' o 'N° pagos' inválidos."));
                        continue;
                    }
                    if (!codigosEnArchivo.Add(row.CodigoPrestamo.Trim()))
                    {
                        resultado.Errores.Add(Error(filaNumero.ToString(), "Préstamos", row.CodigoPrestamo,
                            "Código de préstamo duplicado en el archivo. Se omite esta fila."));
                        continue;
                    }
                    if (codigosExistentesSet.Contains(row.CodigoPrestamo.Trim()))
                    {
                        resultado.Errores.Add(Error(filaNumero.ToString(), "Préstamos", row.CodigoPrestamo,
                            "Código de préstamo ya existe en el sistema."));
                        continue;
                    }

                    // Catálogos: nombres desconocidos se reportan como error de fila.
                    var tipoDoc = CatalogoPorNombre(catalogoTipoDoc, row.TipoDocumento);
                    var tipoPersona = CatalogoPorNombre(catalogoTipoPersona, row.TipoPersona);
                    var estadoPrestamo = CatalogoPorNombre(catalogoEstadoPrestamo, row.Estado);
                    var tipoPrestamo = CatalogoPorNombre(catalogoTipoPrestamo, row.TipoPrestamo);
                    var tipoCuota = CatalogoPorNombre(catalogoTipoCuota, row.Frecuencia);

                    if (tipoDoc is null || tipoPersona is null)
                        throw new InvalidOperationException($"Tipo de documento o persona desconocido (doc='{row.TipoDocumento}', persona='{row.TipoPersona}').");
                    if (estadoPrestamo is null)
                        throw new InvalidOperationException($"Estado de préstamo '{row.Estado}' desconocido.");
                    if (tipoPrestamo is null)
                        throw new InvalidOperationException($"Tipo de préstamo '{row.TipoPrestamo}' desconocido.");
                    if (tipoCuota is null)
                        throw new InvalidOperationException($"Frecuencia '{row.Frecuencia}' desconocida.");

                    var moneda = await _context.Monedas.AsNoTracking()
                        .FirstOrDefaultAsync(m => m.Codigo.ToLower() == row.Moneda.ToLowerInvariant(), cancellationToken)
                        ?? monedaBase;
                    if (moneda is null)
                        throw new InvalidOperationException("Moneda no encontrada.");

                    // Gestor (si se indicó un nombre).
                    var gestorAuthUserId = (string?)null;
                    if (!string.IsNullOrWhiteSpace(row.NombreGestor))
                    {
                        var nombreGestor = row.NombreGestor!.Trim();
                        if (!gestorPorNombre.TryGetValue(nombreGestor, out gestorAuthUserId))
                        {
                            var gestor = new GestorCobranza
                            {
                                TenantId = tenantId,
                                AuthUserId = "gestor-" + Guid.NewGuid().ToString("N")[..16],
                                NombreCompleto = nombreGestor,
                                CreatedBy = usuario,
                            };
                            gestorPorNombre[nombreGestor] = gestor.AuthUserId;
                            gestoresNuevosEnPrestamos.Add(gestor);
                            gestorAuthUserId = gestor.AuthUserId;
                        }
                    }

                    // Cliente (reutilizar por documento+tipo).
                    var claveCliente = ClaveCliente(tipoDoc.Id, row.NumeroDocumento.Trim());
                    Cliente? cliente = null;
                    var clienteEsNuevo = false;
                    if (clientePorDocTipo.TryGetValue(claveCliente, out var clienteIdExistente))
                    {
                        cliente = new Cliente { Id = clienteIdExistente };
                        resultado.ClientesExistentes++;
                    }
                    else if (clientesNuevosPorClave.TryGetValue(claveCliente, out var clienteNuevo))
                    {
                        cliente = clienteNuevo;
                    }
                    else
                    {
                        cliente = new Cliente
                        {
                            TenantId = tenantId,
                            NombreCompleto = row.NombreCompleto.Trim(),
                            NumeroDocumento = row.NumeroDocumento.Trim(),
                            TipoDocumentoId = tipoDoc.Id,
                            TipoPersonaId = tipoPersona.Id,
                            Telefono = Nulo(row.Telefono),
                            Email = Nulo(row.Email),
                            Direccion = Nulo(row.Direccion),
                            EsNacional = true,
                            GestorId = gestorAuthUserId,
                            CreatedBy = usuario,
                        };
                        clientesNuevosPorClave[claveCliente] = cliente;
                        clienteEsNuevo = true;
                        resultado.ClientesCreados++;
                    }

                    var esEstadoTerminal = EsEstadoTerminal(estadoPrestamo.Nombre);

                    // Crear préstamo. Se asigna el Id explícitamente para que las cuotas y pagos
                    // referencien un PrestamoId válido antes de ser añadidos al contexto.
                    var prestamo = new Prestamo
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        Codigo = row.CodigoPrestamo.Trim(),
                        ClienteId = cliente.Id,
                        TipoPrestamoId = tipoPrestamo.Id,
                        TipoCuotaId = tipoCuota.Id,
                        MontoAprobado = row.MontoPrestado,
                        TasaInteres = row.TasaInteres,
                        PlazoMeses = row.NumeroPagos,
                        FechaDesembolso = row.FechaDesembolso,
                        MonedaId = moneda.Id,
                        EstadoId = estadoPrestamo.Id,
                        GestorId = gestorAuthUserId,
                        CreatedBy = usuario,
                    };

                    // Plan de pagos (modelo simple "informal" o "sistema" con AmortizacionHelper).
                    var plan = modelo == "sistema" || modelo == "formal" || modelo == "sistematizado"
                        ? GenerarPlanSistema(row, tipoCuota, prestamo.Id, tenantId, estadoCuota: catalogoEstadoCuota, metodoInteres, tipoTasa, usuario)
                        : GenerarPlanSimple(row, tipoCuota, prestamo.Id, tenantId, estadoCuota: catalogoEstadoCuota, usuario);

                    // Asignar Id a cada cuota para que los PagoCuota y la FK PrestamoId sean consistentes.
                    foreach (var cuota in plan)
                        cuota.Id = Guid.NewGuid();

                    // Aplicar pagos históricos sobre el plan.
                    if (pagosPorPrestamo.TryGetValue(row.CodigoPrestamo.Trim(), out var listaPagos))
                    {
                        var pagosOrdenados = listaPagos.OrderBy(p => p.FechaPago).ToList();
                        var aplicadoPorCuota = new int[plan.Count];
                        var pagoCuotas = new List<PagoCuota>();
                        var idxCuota = 0;

                        foreach (var pg in pagosOrdenados)
                        {
                            var metodo = CatalogoPorNombre(catalogoMetodoPago, pg.MetodoPago)
                                ?? throw new InvalidOperationException($"Método de pago '{pg.MetodoPago}' desconocido.");
                            var pago = new Pago
                            {
                                Id = Guid.NewGuid(),
                                TenantId = tenantId,
                                PrestamoId = prestamo.Id,
                                MontoPagado = pg.MontoPagado,
                                MonedaId = moneda.Id,
                                FechaPago = pg.FechaPago,
                                MetodoPagoId = metodo.Id,
                                UsuarioRegistra = usuario,
                                CreatedBy = usuario,
                            };

                            var montoRestante = pg.MontoPagado;
                            while (montoRestante > 0.0001m && idxCuota < plan.Count)
                            {
                                var cuota = plan[idxCuota];
                                var aplicar = Math.Min(montoRestante, cuota.MontoCuota - aplicadoPorCuota[idxCuota]);
                                if (aplicar <= 0.0001m) { idxCuota++; continue; }

                                if (pago.PlanPagoId is null)
                                    pago.PlanPagoId = cuota.Id;

                                pagoCuotas.Add(new PagoCuota
                                {
                                    Id = Guid.NewGuid(),
                                    TenantId = tenantId,
                                    PagoId = pago.Id,
                                    PlanPagoId = cuota.Id,
                                    NumeroCuota = cuota.NumeroCuota,
                                    MontoAplicado = aplicar,
                                    EstadoAnterior = aplicadoPorCuota[idxCuota] > 0 ? "Parcial" : "Pendiente",
                                    EstadoNuevo = aplicar + aplicadoPorCuota[idxCuota] >= cuota.MontoCuota - 0.0001m ? "Pagada" : "Parcial",
                                });
                                aplicadoPorCuota[idxCuota] += (int)Math.Round(aplicar * 100m);
                                montoRestante -= aplicar;
                                if (aplicadoPorCuota[idxCuota] >= (int)Math.Round(cuota.MontoCuota * 100m)) idxCuota++;
                            }

                            pago.Distribucion = pagoCuotas.Where(pc => pc.PagoId == pago.Id).ToList();
                            prestamo.Pagos.Add(pago);
                            resultado.PagosImportados++;
                        }

                        // Recaudar estados de cuota con lo aplicado (comparación en céntimos).
                        foreach (var cuota in plan)
                        {
                            var aplicadoPesto = aplicadoPorCuota[cuota.NumeroCuota - 1];
                            cuota.EstadoCuotaId = aplicadoPesto >= (int)Math.Round(cuota.MontoCuota * 100m) ? EstadoCuotaPagada(catalogoEstadoCuota) : EstadoCuotaPendiente(catalogoEstadoCuota);
                        }
                    }

                    // Saldo capital tras pagos = capital prestado - capital pagado (aprox. por cuotas cubiertas).
                    var capitalPagado = plan.Where(c => c.EstadoCuotaId == EstadoCuotaPagada(catalogoEstadoCuota)
                            || EstadoCuotaEsParcial(catalogoEstadoCuota, c.EstadoCuotaId))
                        .Sum(c => c.Capital);
                    prestamo.SaldoCapital = Math.Max(0, row.MontoPrestado - capitalPagado);
                    prestamo.SaldoPendiente = row.SaldoPendiente > 0 ? row.SaldoPendiente : plan.Where(c => c.EstadoCuotaId != EstadoCuotaPagada(catalogoEstadoCuota)).Sum(c => c.MontoCuota);
                    prestamo.FechaVencimiento = plan.Count > 0 ? plan[^1].FechaVencimiento : row.FechaDesembolso;

                    // Préstamos ya pagados, cancelados, castigados o refinanciados son histórico:
                    // se cierran con saldo en cero aunque no traigan pagos asociados.
                    if (esEstadoTerminal)
                    {
                        prestamo.SaldoCapital = 0;
                        prestamo.SaldoPendiente = 0;
                    }

                    var filaPreparada = new PrestamoRowPreparado { Prestamo = prestamo, Cuotas = plan };
                    if (clienteEsNuevo)
                        filaPreparada.ClientesNuevos.Add(cliente);

                    preparacion.Filas.Add(filaPreparada);
                    resultado.PrestamosCreados++;
                    resultado.CuotasGeneradas += plan.Count;
                }
                catch (Exception ex)
                {
                    var codigo = Valor(fila, 7) ?? "";
                    Trace($"fila {filaNumero} ERROR: {ex.Message} {ex.InnerException?.Message}");
                    resultado.Errores.Add(Error(filaNumero.ToString(), "Préstamos", codigo, ex.Message.Replace(Environment.NewLine, " ")));
                }
            }
            Trace($"fin filas OK={resultado.PrestamosCreados} errores={resultado.Errores.Count}");

            // Gestores nuevos (hoja + referenciados en préstamos) en una sola lista y sin duplicados.
            var nombreGestorVisto = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var gestor in gestoresHoja)
            {
                if (nombreGestorVisto.Add(gestor.NombreCompleto))
                    preparacion.GestoresNuevos.Add(gestor);
            }
            foreach (var gestor in gestoresNuevosEnPrestamos)
            {
                if (nombreGestorVisto.Add(gestor.NombreCompleto))
                    preparacion.GestoresNuevos.Add(gestor);
            }

            preparacion.Resultado.GestoresCreados = preparacion.GestoresNuevos.Count;

            return preparacion;
        }

        /// <summary>
        /// Resuelve el consecutivo usado para los números de recibo: override por
        /// parámetro general "Consecutivo.Recibo" o por entidad "Recibo".
        /// </summary>
        private async Task<Consecutivo?> ObtenerConsecutivoReciboAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            var clave = "Consecutivo.Recibo";
            var parametro = await _context.ParametrosGenerales
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Clave == clave, cancellationToken);

            if (parametro is not null)
                return await _context.Consecutivos.AsNoTracking()
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Codigo == parametro.Valor, cancellationToken);

            return await _context.Consecutivos.AsNoTracking()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Entidad == "Recibo", cancellationToken);
        }

        private static string FormatearRecibo(int valor, Consecutivo c) =>
            $"{c.Prefijo ?? ""}{valor.ToString($"D{c.Longitud}")}{c.Sufijo ?? ""}";

        /// <summary>Trazabilidad temporal para diagnosticar la carga en staging/dev. RETIRAR tras el fix.</summary>
        private static void Trace(string mensaje) => Console.WriteLine($"[CARTERA] {mensaje}");

        private static string ClaveCliente(Guid tipoDocumentoId, string numeroDocumento)
            => $"{tipoDocumentoId}|{numeroDocumento.Trim().ToUpperInvariant()}";

        #region Helpers de plan (modelo simple)

        private List<PlanPago> GenerarPlanSimple(
            CarteraPrestamoRow row, TipoCuota tipoCuota, Guid prestamoId, Guid tenantId,
            Dictionary<string, EstadoCuota> estadoCuota, string usuario)
        {
            var plan = new List<PlanPago>();
            var n = row.NumeroPagos;
            var totalInteres = row.MontoPrestado * row.TasaInteres / 100m;
            var total = row.MontoPrestado + totalInteres;
            var valorCuota = row.ValorCuota > 0 ? row.ValorCuota : Math.Round(total / n, 2);
            var capitalCuota = Math.Round(row.MontoPrestado / n, 2);
            var interesCuota = Math.Round(totalInteres / n, 2);
            var estadoPendienteId = EstadoCuotaPendiente(estadoCuota);
            var saldo = row.MontoPrestado;
            var fecha = row.FechaDesembolso;
            var diasPeriodo = tipoCuota.DiasPeriodo > 0 ? tipoCuota.DiasPeriodo : 1;

            for (int i = 1; i <= n; i++)
            {
                saldo -= capitalCuota;
                if (saldo < 0) saldo = 0;
                var cuota = new PlanPago
                {
                    TenantId = tenantId,
                    PrestamoId = prestamoId,
                    NumeroCuota = i,
                    FechaVencimiento = fecha,
                    MontoCuota = valorCuota,
                    Capital = i == n ? Math.Max(0, row.MontoPrestado - capitalCuota * (n - 1)) : capitalCuota,
                    Interes = i == n ? Math.Max(0, totalInteres - interesCuota * (n - 1)) : interesCuota,
                    SaldoRestante = saldo,
                    EstadoCuotaId = estadoPendienteId,
                    CreatedBy = usuario,
                };
                plan.Add(cuota);
                fecha = fecha.AddDays(diasPeriodo);
            }

            return plan;
        }

        /// <summary>
        /// Modelo "sistema": usa el generador estándar de amortización (Francés la mayoría de
        /// las veces, parámetro Cartera.MetodoInteres). El valor cuota de la fila, si fue
        /// diligenciado, se respeta ajustando el interés total en la última cuota.
        /// </summary>
        private List<PlanPago> GenerarPlanSistema(
            CarteraPrestamoRow row, TipoCuota tipoCuota, Guid prestamoId, Guid tenantId,
            Dictionary<string, EstadoCuota> estadoCuota, int metodoInteres, int? tipoTasa, string usuario)
        {
            var diasPorPeriodo = tipoCuota.DiasPeriodo > 0 ? tipoCuota.DiasPeriodo : 1;
            var periodosPorAnio = tipoCuota.PeriodosPorAnio > 0 ? tipoCuota.PeriodosPorAnio : 12;
            var estadoPendienteId = EstadoCuotaPendiente(estadoCuota);

            var plan = AmortizacionHelper.CalcularAmortizacion(
                tenantId,
                prestamoId,
                row.MontoPrestado,
                row.TasaInteres,
                row.NumeroPagos,
                diasPorPeriodo,
                periodosPorAnio,
                row.FechaDesembolso,
                estadoPendienteId,
                metodoInteres: metodoInteres,
                tipoTasa: tipoTasa);

            foreach (var cuota in plan)
                cuota.CreatedBy = usuario;

            return plan;
        }

        #endregion

        #region Helpers

        private static bool EsEstadoTerminal(string estadoNombre) => estadoNombre switch
        {
            "Pagado" or "Cancelado" or "Castigado" or "Refinanciado" => true,
            _ => false,
        };

        private Guid EstadoCuotaPagada(Dictionary<string, EstadoCuota> cat)
            => CatalogoPorNombre(cat, "Pagada")?.Id ?? Guid.Empty;
        private Guid EstadoCuotaPendiente(Dictionary<string, EstadoCuota> cat)
            => CatalogoPorNombre(cat, "Pendiente")?.Id ?? Guid.Empty;
        private bool EstadoCuotaEsParcial(Dictionary<string, EstadoCuota> cat, Guid id)
            => CatalogoPorNombre(cat, "Parcial")?.Id == id;

        private static CarteraPrestamoRow ParsePrestamo(List<string?> fila)
        {
            return new CarteraPrestamoRow
            {
                NombreCompleto = Valor(fila, 0) ?? "",
                NumeroDocumento = Valor(fila, 1) ?? "",
                TipoDocumento = string.IsNullOrWhiteSpace(Valor(fila, 2)) ? "Cédula" : Valor(fila, 2)!.Trim(),
                TipoPersona = string.IsNullOrWhiteSpace(Valor(fila, 3)) ? "Natural" : Valor(fila, 3)!.Trim(),
                Telefono = Valor(fila, 4),
                Email = Valor(fila, 5),
                Direccion = Valor(fila, 6),
                CodigoPrestamo = Valor(fila, 7) ?? "",
                FechaDesembolso = ParseFecha(Valor(fila, 8), DateTime.UtcNow.Date),
                MontoPrestado = ParseDecimal(Valor(fila, 9), 0),
                TasaInteres = ParseDecimal(Valor(fila, 10), 0),
                NumeroPagos = (int)Math.Round(ParseDecimal(Valor(fila, 11), 0)),
                ValorCuota = ParseDecimal(Valor(fila, 12), 0),
                Frecuencia = string.IsNullOrWhiteSpace(Valor(fila, 13)) ? "Diario" : Valor(fila, 13)!.Trim(),
                Moneda = string.IsNullOrWhiteSpace(Valor(fila, 14)) ? "NIO" : Valor(fila, 14)!.Trim(),
                TipoPrestamo = string.IsNullOrWhiteSpace(Valor(fila, 15)) ? "Personal" : Valor(fila, 15)!.Trim(),
                SaldoPendiente = ParseDecimal(Valor(fila, 16), 0),
                Estado = string.IsNullOrWhiteSpace(Valor(fila, 17)) ? "Activo" : Valor(fila, 17)!.Trim(),
                NombreGestor = Valor(fila, 18),
            };
        }

        private static string? Nulo(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

        private static string? Valor(List<string?> fila, int index) =>
            index < fila.Count ? fila[index] : null;

        private static decimal ParseDecimal(string? v, decimal def)
        {
            if (string.IsNullOrWhiteSpace(v)) return def;
            v = v.Trim().Replace(",", ".").Replace("\"", "");
            return decimal.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : def;
        }

        private static DateTime ParseFecha(string? v, DateTime def)
        {
            // Npgsql exige Kind=Utc para columnas 'timestamp with time zone'.
            def = DateTime.SpecifyKind(def, DateTimeKind.Utc);
            if (string.IsNullOrWhiteSpace(v)) return def;
            v = v.Trim();
            // Fecha serial de Excel (double).
            if (double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var serial) && serial > 20000)
            {
                try { return DateTime.SpecifyKind(DateTime.FromOADate(serial), DateTimeKind.Utc); } catch { return def; }
            }
            // dd-MMM-yyyy (ej: 27-ago-2026) o ISO.
            var cult = new CultureInfo("es-ES");
            if (DateTime.TryParseExact(v, new[] { "dd-MMM-yyyy", "dd-MM-yyyy", "yyyy-MM-dd", "dd/MM/yyyy", "M/d/yyyy" },
                cult, DateTimeStyles.None, out var d))
                return DateTime.SpecifyKind(d, DateTimeKind.Utc);
            return DateTime.TryParse(v, cult, DateTimeStyles.None, out var d2)
                ? DateTime.SpecifyKind(d2, DateTimeKind.Utc)
                : def;
        }

        private static CarteraImportErrorDto Error(string? fila, string hoja, string? codigo, string mensaje) => new()
        {
            Fila = fila,
            Hoja = hoja,
            CodigoPrestamo = codigo,
            Mensaje = mensaje,
        };

        private static List<List<string?>>? ObtenerTabla(Dictionary<string, List<List<string?>>> hojas, string nombre)
        {
            var key = hojas.Keys.FirstOrDefault(k => k.Equals(nombre, StringComparison.OrdinalIgnoreCase));
            return key != null ? hojas[key] : null;
        }

        /// <summary>
        /// Devuelve las filas de dato a partir de la fila que contenga la cabecera indicada
        /// (buscada dentro de las primeras filas), omitiendo filas totalmente vacías.
        /// </summary>
        private static IEnumerable<List<string?>> FilasDesdeCabecera(List<List<string?>> tabla, string cabecera)
        {
            int inicio = 0;
            foreach (var fila in tabla)
            {
                if (fila.Any(c => c != null && c.Trim().Equals(cabecera, StringComparison.OrdinalIgnoreCase)))
                {
                    inicio = tabla.IndexOf(fila) + 1;
                    break;
                }
            }
            for (int i = inicio; i < tabla.Count; i++)
            {
                var fila = tabla[i];
                if (fila.All(c => string.IsNullOrWhiteSpace(c))) continue;
                yield return fila;
            }
        }

        private async Task<Dictionary<string, T>> ResolverCatalogoNombre<T>(CancellationToken ct) where T : CatalogoBase
        {
            var items = await _context.Set<T>().AsNoTracking().ToListAsync(ct);
            var dict = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
            foreach (var it in items)
                dict[it.Nombre] = it;
            return dict;
        }

        private static T? CatalogoPorNombre<T>(Dictionary<string, T> dict, string nombre) where T : CatalogoBase =>
            dict.TryGetValue(nombre ?? "", out var v) ? v : null;

        private static string ValorParam(List<ParametroGeneral> parametros, string clave, string def)
            => parametros.FirstOrDefault(p => p.Clave == clave)?.Valor?.Trim() ?? def;

        private static int ParseCarteraInt(List<ParametroGeneral> parametros, string clave, int def)
        {
            var raw = parametros.FirstOrDefault(p => p.Clave == clave)?.Valor?.Trim();
            return int.TryParse(raw, out var v) ? v : def;
        }

        private static int? ParseCarteraIntNullable(List<ParametroGeneral> parametros, string clave)
        {
            var raw = parametros.FirstOrDefault(p => p.Clave == clave)?.Valor?.Trim();
            return int.TryParse(raw, out var v) ? v : null;
        }

        /// <summary>Resultado del parseo del archivo, completamente en memoria.</summary>
        private sealed class CargaPreparada
        {
            public CarteraImportResultDto Resultado { get; } = new();
            public List<PrestamoRowPreparado> Filas { get; } = new();
            public List<GestorCobranza> GestoresNuevos { get; } = new();
            public string? ErrorBloqueante { get; set; }
        }

        /// <summary>Fila de préstamo validada, lista para materializar en un único SaveChanges.</summary>
        private sealed class PrestamoRowPreparado
        {
            public Prestamo Prestamo { get; init; } = null!;
            public List<PlanPago> Cuotas { get; init; } = new();
            public List<Cliente> ClientesNuevos { get; init; } = new();
        }

        #endregion
    }
}