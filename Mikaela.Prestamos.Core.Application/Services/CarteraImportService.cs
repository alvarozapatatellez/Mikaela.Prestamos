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
        private readonly ICatalogoLookup _catalogoLookup;
        private readonly IConsecutivoService _consecutivoService;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUnitOfWork _unitOfWork;

        public CarteraImportService(
            PrestamosDbContext context,
            ITenantContext tenantContext,
            ICatalogoLookup catalogoLookup,
            IConsecutivoService consecutivoService,
            ICurrentUserContext currentUser,
            IUnitOfWork unitOfWork)
        {
            _context = context;
            _tenantContext = tenantContext;
            _catalogoLookup = catalogoLookup;
            _consecutivoService = consecutivoService;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<CarteraImportResultDto> ImportarAsync(byte[] archivo, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            var usuario = string.IsNullOrEmpty(_currentUser.UserId) ? "import" : _currentUser.UserId;
            var resultado = new CarteraImportResultDto();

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

            var hojas = ExcelLector.LeerHojas(archivo);

            var tablaGestores = ObtenerTabla(hojas, "Gestores");
            var tablaPagos = ObtenerTabla(hojas, "Pagos Históricos");
            var tablaPrestamos = ObtenerTabla(hojas, "Préstamos");

            if (tablaPrestamos == null)
                throw new InvalidOperationException("La hoja 'Préstamos' no fue encontrada en el archivo.");

            // Resolver catálogos de una sola vez.
            var catalogoTipoDoc = await ResolverCatalogoNombre<TipoDocumento>(cancellationToken);
            var catalogoTipoPersona = await ResolverCatalogoNombre<TipoPersona>(cancellationToken);
            var catalogoTipoPrestamo = await ResolverCatalogoNombre<TipoPrestamo>(cancellationToken);
            var catalogoEstadoPrestamo = await ResolverCatalogoNombre<EstadoPrestamo>(cancellationToken);
            var catalogoEstadoCuota = await ResolverCatalogoNombre<EstadoCuota>(cancellationToken);
            var catalogoTipoCuota = await ResolverCatalogoNombre<TipoCuota>(cancellationToken);
            var catalogoMetodoPago = await ResolverCatalogoNombre<MetodoPago>(cancellationToken);

            // ---- Gestores ----
            var gestoresPorNombre = new Dictionary<string, GestorCobranza>(StringComparer.OrdinalIgnoreCase);
            if (tablaGestores != null)
            {
                foreach (var fila in FilasDesdeCabecera(tablaGestores, "Nombre completo"))
                {
                    var nombre = Valor(fila, 0);
                    if (string.IsNullOrWhiteSpace(nombre)) continue;
                    nombre = nombre.Trim();
                    if (gestoresPorNombre.ContainsKey(nombre)) continue;

                    var gestor = new GestorCobranza
                    {
                        TenantId = tenantId,
                        AuthUserId = "gestor-" + Guid.NewGuid().ToString("N")[..16],
                        NombreCompleto = nombre,
                        Telefono = Nulo(Valor(fila, 1)),
                        Email = Nulo(Valor(fila, 2)),
                        CreatedBy = usuario,
                    };
                    gestoresPorNombre[nombre] = gestor;
                }
            }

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
                        FechaPago = ParseFecha(Valor(fila, 1), DateTime.Now),
                        MontoPagado = ParseDecimal(Valor(fila, 2), 0),
                        MetodoPago = string.IsNullOrWhiteSpace(Valor(fila, 3)) ? "Efectivo" : Valor(fila, 3)!.Trim(),
                    };
                    if (!pagosPorPrestamo.TryGetValue(codigo, out var lista))
                        pagosPorPrestamo[codigo] = lista = new List<CarteraPagoRow>();
                    lista.Add(pago);
                }
            }

            // ---- Préstamos ----
            var filaNumero = 1;
            foreach (var fila in FilasDesdeCabecera(tablaPrestamos, "Código préstamo"))
            {
                filaNumero++;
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

                    // Gestor (si se indicó un nombre).
                    GestorCobranza? gestor = null;
                    if (!string.IsNullOrWhiteSpace(row.NombreGestor))
                    {
                        var nombreGestor = row.NombreGestor!.Trim();
                        if (!gestoresPorNombre.TryGetValue(nombreGestor, out gestor))
                        {
                            gestor = new GestorCobranza
                            {
                                TenantId = tenantId,
                                AuthUserId = "gestor-" + Guid.NewGuid().ToString("N")[..16],
                                NombreCompleto = nombreGestor,
                                CreatedBy = usuario,
                            };
                            gestoresPorNombre[nombreGestor] = gestor;
                        }
                    }

                    // Cliente (reutilizar por documento+tipo).
                    var tipoDoc = CatalogoPorNombre(catalogoTipoDoc, row.TipoDocumento) ?? throw new InvalidOperationException($"Tipo de documento '{row.TipoDocumento}' desconocido.");
                    var tipoPersona = CatalogoPorNombre(catalogoTipoPersona, row.TipoPersona) ?? throw new InvalidOperationException($"Tipo de persona '{row.TipoPersona}' desconocido.");

                    var cliente = await _context.Clientes.AsNoTracking()
                        .FirstOrDefaultAsync(c => c.TenantId == tenantId
                            && c.TipoDocumentoId == tipoDoc.Id
                            && c.NumeroDocumento == row.NumeroDocumento.Trim(), cancellationToken);

                    if (cliente is null)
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
                            CreatedBy = usuario,
                        };
                        _context.Clientes.Add(cliente);
                        await _context.SaveChangesAsync(cancellationToken);
                        resultado.ClientesCreados++;
                    }
                    else
                    {
                        resultado.ClientesExistentes++;
                    }

                    // Estado del préstamo.
                    var estadoPrestamo = CatalogoPorNombre(catalogoEstadoPrestamo, row.Estado)
                        ?? throw new InvalidOperationException($"Estado de préstamo '{row.Estado}' desconocido.");
                    var esEstadoTerminal = EsEstadoTerminal(estadoPrestamo.Nombre);

                    var tipoPrestamo = CatalogoPorNombre(catalogoTipoPrestamo, row.TipoPrestamo)
                        ?? throw new InvalidOperationException($"Tipo de préstamo '{row.TipoPrestamo}' desconocido.");

                    var tipoCuota = CatalogoPorNombre(catalogoTipoCuota, row.Frecuencia)
                        ?? throw new InvalidOperationException($"Frecuencia '{row.Frecuencia}' desconocida.");

                    var moneda = await _context.Monedas.AsNoTracking()
                        .FirstOrDefaultAsync(m => m.Codigo.ToLower() == row.Moneda.ToLowerInvariant(), cancellationToken)
                        ?? await _context.Monedas.AsNoTracking().FirstOrDefaultAsync(m => m.EsBase, cancellationToken)
                        ?? throw new InvalidOperationException("Moneda no encontrada.");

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
                        GestorId = gestor?.AuthUserId,
                        CreatedBy = usuario,
                    };

                    // Plan de pagos (modelo simple "informal" o "sistema" con AmortizacionHelper).
                    var plan = modelo == "sistema" || modelo == "formal" || modelo == "sistematizado"
                        ? GenerarPlanSistema(row, tipoCuota, prestamo.Id, tenantId, estadoCuota: catalogoEstadoCuota, metodoInteres, tipoTasa)
                        : GenerarPlanSimple(row, tipoCuota, prestamo.Id, tenantId, estadoCuota: catalogoEstadoCuota);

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
                                NumeroRecibo = await _consecutivoService.GenerarSiguienteParaEntidadAsync("Recibo", cancellationToken),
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

                    _context.Prestamos.Add(prestamo);
                    foreach (var cuota in plan)
                        _context.PlanesPago.Add(cuota);
                    await _context.SaveChangesAsync(cancellationToken);

                    resultado.PrestamosCreados++;
                    resultado.CuotasGeneradas += plan.Count;
                }
                catch (Exception ex)
                {
                    var codigo = Valor(fila, 7) ?? "";
                    resultado.Errores.Add(Error(filaNumero.ToString(), "Préstamos", codigo, ex.Message.Replace(Environment.NewLine, " ")));
                    // Si el SaveChanges de la fila falló, sus entidades quedaron en Added y serían
                    // reintentadas en el guardado final provocando un 500. Se descartan del tracker.
                    foreach (var entry in _context.ChangeTracker.Entries().Where(e => e.State == EntityState.Added).ToList())
                        entry.State = EntityState.Detached;
                }
            }

            // Persistir gestores nuevos (los creados por nombre de gestor en préstamos).
            if (gestoresPorNombre.Count > 0)
            {
                var existentes = await _context.GestoresCobranza.AsNoTracking()
                    .Where(g => g.TenantId == tenantId)
                    .Select(g => g.NombreCompleto).ToListAsync(cancellationToken);
                var existentesSet = new HashSet<string>(existentes, StringComparer.OrdinalIgnoreCase);
                foreach (var gestor in gestoresPorNombre.Values)
                {
                    if (existentesSet.Contains(gestor.NombreCompleto)) continue;
                    _context.GestoresCobranza.Add(gestor);
                    resultado.GestoresCreados++;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            resultado.Success = true;
            return resultado;
        }

        #region Helpers de plan (modelo simple)

        private List<PlanPago> GenerarPlanSimple(
            CarteraPrestamoRow row, TipoCuota tipoCuota, Guid prestamoId, Guid tenantId, Dictionary<string, EstadoCuota> estadoCuota)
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
                    CreatedBy = _currentUser.UserId,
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
            Dictionary<string, EstadoCuota> estadoCuota, int metodoInteres, int? tipoTasa)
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
                FechaDesembolso = ParseFecha(Valor(fila, 8), DateTime.Today),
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
            if (string.IsNullOrWhiteSpace(v)) return def;
            v = v.Trim();
            // Fecha serial de Excel (double).
            if (double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var serial) && serial > 20000)
            {
                try { return DateTime.FromOADate(serial); } catch { return def; }
            }
            // dd-MMM-yyyy (ej: 27-ago-2026) o ISO.
            var cult = new CultureInfo("es-ES");
            if (DateTime.TryParseExact(v, new[] { "dd-MMM-yyyy", "dd-MM-yyyy", "yyyy-MM-dd", "dd/MM/yyyy", "M/d/yyyy" },
                cult, DateTimeStyles.None, out var d))
                return d;
            return DateTime.TryParse(v, cult, DateTimeStyles.None, out var d2) ? d2 : def;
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

        #endregion
    }
}
