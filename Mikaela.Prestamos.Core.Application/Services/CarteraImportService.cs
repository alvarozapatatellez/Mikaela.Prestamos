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
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Mikaela.Prestamos.Core.Application.Services
{
    /// <summary>
    /// Carga incremental de cartera (1 a 5 préstamos por archivo).
    ///
    /// Reglas de vinculación estricta:
    ///  - El gestor debe existir previamente y estar vinculado a un usuario real de Auth.
    ///    No se crean gestores ni identificadores sintéticos.
    ///  - El cliente se reutiliza por documento; si ya existe, el nombre debe coincidir.
    ///  - No se dejan préstamos huérfanos: cada préstamo se crea con su gestión de cobranza.
    ///  - Todo o nada: cualquier error impide la importación completa.
    /// </summary>
    public class CarteraImportService : ICarteraImportService
    {
        /// <summary>Tolerancia monetaria para comparar sumas de cuotas y saldos.</summary>
        private const decimal Tolerancia = 0.05m;

        /// <summary>Tope de préstamos por archivo para evitar recargar todo el histórico.</summary>
        private const int MaximoPrestamosPorArchivo = 5;

        private const string MetodoPagoReconstruido = "Efectivo";

        private readonly PrestamosDbContext _context;
        private readonly ITenantContext _tenantContext;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IGestorDirectorio _gestorDirectorio;

        public CarteraImportService(
            PrestamosDbContext context,
            ITenantContext tenantContext,
            ICurrentUserContext currentUser,
            IUnitOfWork unitOfWork,
            IGestorDirectorio gestorDirectorio)
        {
            _context = context;
            _tenantContext = tenantContext;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
            _gestorDirectorio = gestorDirectorio;
        }

        /// <summary>
        /// Validación de solo lectura: parsea el archivo, resuelve cliente, gestor, cuotas y
        /// pagos, y devuelve la previsualización sin escribir nada en la base de datos.
        /// </summary>
        public async Task<CarteraImportResultDto> ValidarAsync(byte[] archivo, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            var preparacion = await PrepararCargaAsync(archivo, tenantId, cancellationToken);
            return preparacion.Resultado;
        }

        public async Task<CarteraImportResultDto> ImportarAsync(byte[] archivo, CancellationToken cancellationToken = default)
        {
            var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("TenantId no disponible");
            var usuario = UsuarioActual();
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

            if (preparacion.Resultado.Errores.Count > 0 || !preparacion.Resultado.PuedeImportar)
                return preparacion.Resultado;

            // 2) Consecutivo de recibos: se lee una sola vez y se incrementa en memoria.
            var consecutivoRecibo = await ObtenerConsecutivoReciboAsync(tenantId, cancellationToken);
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

                    _context.GestionesCobranza.Add(fila.Gestion);
                }

                consecutivoRecibo.ValorActual = valorRecibo;
                _context.Consecutivos.Update(consecutivoRecibo);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitAsync(transaction, cancellationToken);

                var res = preparacion.Resultado;
                res.Success = true;
                res.GestoresCreados = 0;
                return res;
            }
            catch (Exception ex)
            {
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

        #region Preparación (solo lectura)

        /// <summary>
        /// Parsea y valida el archivo en memoria. No realiza ninguna escritura.
        /// </summary>
        private async Task<CargaPreparada> PrepararCargaAsync(byte[] archivo, Guid tenantId, CancellationToken cancellationToken)
        {
            var usuario = UsuarioActual();
            var preparacion = new CargaPreparada();
            var resultado = preparacion.Resultado;

            // Modelo de amortización por defecto de la empresa.
            //  - "informal": interés simple (cuota = (capital + interés total) / nº pagos).
            //  - "sistema": usa el helper de amortización (Francés/Alemán/Americano/Flat/SoloInterés)
            //    parametrizado por empresa (Cartera.MetodoInteres, Cartera.TipoTasa).
            var parametrosEmpresa = await _context.ParametrosGenerales
                .AsNoTracking()
                .Where(p => p.TenantId == tenantId && (p.Clave == "Cartera.ModeloAmortizacion" || p.Clave == "Cartera.MetodoInteres" || p.Clave == "Cartera.TipoTasa" || p.Clave == "Cartera.DiasNoCobro"))
                .ToListAsync(cancellationToken);
            var modelo = ValorParam(parametrosEmpresa, "Cartera.ModeloAmortizacion", "informal");
            var metodoInteres = ParseCarteraInt(parametrosEmpresa, "Cartera.MetodoInteres", 1);
            var tipoTasa = ParseCarteraIntNullable(parametrosEmpresa, "Cartera.TipoTasa");

            // Días que la empresa no cobra (0=Domingo..6=Sábado, acepta 7 como domingo). La
            // cartera importada no pasa por la solicitud, así que su único valor posible es
            // el parámetro general; cada préstamo puede sobrescribirlo después desde su detalle.
            var diasNoCobro = AmortizacionHelper.LeerDiasNoCobro(ValorParam(parametrosEmpresa, "Cartera.DiasNoCobro", string.Empty));

            Dictionary<string, List<List<string?>>> hojas;
            try
            {
                hojas = ExcelLector.LeerHojas(archivo);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("No se pudo leer el archivo .xlsx. Verifique que sea un Excel válido y no esté dañado.", ex);
            }

            var tablaPrestamos = ObtenerTabla(hojas, "Préstamos");
            if (tablaPrestamos == null)
            {
                preparacion.ErrorBloqueante = "La hoja 'Préstamos' no fue encontrada en el archivo.";
                return preparacion;
            }

            // Las columnas se resuelven por encabezado, no por posición, para tolerar
            // plantillas antiguas y nuevas.
            var columnas = MapaColumnas(tablaPrestamos, "Código préstamo");
            var faltantes = new List<string>();
            var colCliente = RequerirColumna(columnas, faltantes, "Cliente", "cliente (nombre completo)", "cliente", "nombre completo", "nombre cliente");
            var colDocumento = RequerirColumna(columnas, faltantes, "Número de documento", "numero de documento", "no documento", "numero documento", "documento", "cedula", "identificacion");
            var colCodigo = RequerirColumna(columnas, faltantes, "Código préstamo", "codigo prestamo", "codigo de prestamo", "codigo");
            var colFecha = RequerirColumna(columnas, faltantes, "Fecha desembolso", "fecha desembolso", "fecha de desembolso");
            var colMonto = RequerirColumna(columnas, faltantes, "Monto prestado", "monto prestado", "monto", "capital");
            var colPagos = RequerirColumna(columnas, faltantes, "N° pagos", "n pagos", "no pagos", "numero pagos", "num pagos", "plazo", "cuotas");
            var colSaldo = RequerirColumna(columnas, faltantes, "Saldo pendiente", "saldo pendiente", "saldo");
            var colGestor = RequerirColumna(columnas, faltantes, "Código gestor", "codigo gestor", "codigo de gestor", "gestor", "nombre gestor", "usuario gestor", "email gestor");

            if (faltantes.Count > 0)
            {
                preparacion.ErrorBloqueante = $"Faltan columnas obligatorias en la hoja 'Préstamos': {string.Join(", ", faltantes)}. Descargue la plantilla actualizada.";
                return preparacion;
            }

            var filasPrestamo = FilasDesdeCabecera(tablaPrestamos, "Código préstamo")
                .Where(f => !string.IsNullOrWhiteSpace(Valor(f.Valores, colCodigo)))
                // La fila de ejemplo de la plantilla no se procesa: se reconoce por el nombre
                // del cliente o por el código (EJEMPLO-0001).
                .Where(f => !(Valor(f.Valores, colCliente) ?? string.Empty).Trim().StartsWith("Ejemplo", StringComparison.OrdinalIgnoreCase))
                .Where(f => !(Valor(f.Valores, colCodigo) ?? string.Empty).Trim().StartsWith("EJEMPLO", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (filasPrestamo.Count == 0)
            {
                preparacion.ErrorBloqueante = "El archivo no contiene préstamos para cargar. Llene la hoja 'Préstamos' y elimine la fila de ejemplo.";
                return preparacion;
            }

            if (filasPrestamo.Count > MaximoPrestamosPorArchivo)
            {
                preparacion.ErrorBloqueante = $"El archivo contiene {filasPrestamo.Count} préstamos. El máximo por carga es {MaximoPrestamosPorArchivo}; divida la cartera en varios archivos.";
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
            var catalogoEstadoGestion = await ResolverCatalogoNombre<EstadoGestionCobranza>(cancellationToken);

            var estadoCuotaPagada = EstadoCuotaPagada(catalogoEstadoCuota);
            var estadoCuotaPendiente = EstadoCuotaPendiente(catalogoEstadoCuota);
            var estadoCuotaParcial = EstadoCuotaParcial(catalogoEstadoCuota);
            if (estadoCuotaPagada == Guid.Empty || estadoCuotaPendiente == Guid.Empty || estadoCuotaParcial == Guid.Empty)
                throw new InvalidOperationException("Faltan los estados de cuota 'Pendiente', 'Pagada' o 'Parcial' en el catálogo del tenant.");

            // Gestores: solo los que ya existen y tienen usuario de Auth activo.
            IReadOnlyList<CarteraGestorDisponibleDto> gestores;
            try
            {
                gestores = await _gestorDirectorio.ObtenerDisponiblesAsync(cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                preparacion.ErrorBloqueante = ex.Message;
                return preparacion;
            }

            if (gestores.Count == 0)
            {
                preparacion.ErrorBloqueante = "No hay gestores de cobranza configurados. Cree al menos un gestor vinculado a un usuario de Auth antes de cargar cartera.";
                return preparacion;
            }

            // Datos existentes del tenant (solo lectura).
            var clientesExistentes = await _context.Clientes.AsNoTracking()
                .Where(c => c.TenantId == tenantId)
                .Select(c => new { c.Id, c.TipoDocumentoId, c.NumeroDocumento, c.NombreCompleto })
                .ToListAsync(cancellationToken);
            var clientePorDocTipo = new Dictionary<string, Cliente>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in clientesExistentes)
                clientePorDocTipo[ClaveCliente(c.TipoDocumentoId, c.NumeroDocumento)] =
                    new Cliente { Id = c.Id, NombreCompleto = c.NombreCompleto, NumeroDocumento = c.NumeroDocumento, TipoDocumentoId = c.TipoDocumentoId };

            var prestamosExistentes = await _context.Prestamos.AsNoTracking()
                .Where(p => p.TenantId == tenantId)
                .Select(p => new { p.Codigo, p.ClienteId, p.MontoAprobado, p.FechaDesembolso })
                .ToListAsync(cancellationToken);
            var codigosExistentes = new HashSet<string>(prestamosExistentes.Select(p => p.Codigo), StringComparer.OrdinalIgnoreCase);
            var duplicadosBd = new HashSet<string>(
                prestamosExistentes.Select(p => ClaveDuplicado(p.ClienteId, p.MontoAprobado, p.FechaDesembolso)),
                StringComparer.OrdinalIgnoreCase);

            var monedaBase = await _context.Monedas.AsNoTracking()
                .FirstOrDefaultAsync(m => m.EsBase, cancellationToken);

            // ---- Pagos históricos opcionales (agrupados por código de préstamo) ----
            var pagosPorPrestamo = await LeerPagosAsync(hojas, cancellationToken);

            // La hoja "Gestores" ya no crea datos: solo se avisa si viene diligenciada.
            var tablaGestores = ObtenerTabla(hojas, "Gestores");
            if (tablaGestores != null && tablaGestores.Skip(1).Any(f => f.Any(c => !string.IsNullOrWhiteSpace(c))))
            {
                resultado.Advertencias.Add("La hoja 'Gestores' es solo de referencia y no se usa en la carga. Los gestores deben existir previamente en el sistema.");
            }

            // ---- Procesamiento de cada préstamo ----
            var codigosEnArchivo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var clientesNuevosPorClave = new Dictionary<string, Cliente>(StringComparer.OrdinalIgnoreCase);
            var duplicadosEnArchivo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var clientesExistentesVistos = new HashSet<Guid>();

            foreach (var (numeroFila, filaExcel) in filasPrestamo)
            {
                var row = ParsePrestamo(numeroFila, filaExcel, columnas);
                var dto = new CarteraImportFilaDto
                {
                    Fila = numeroFila,
                    CodigoPrestamo = row.CodigoPrestamo.Trim(),
                    Cliente = row.NombreCompleto.Trim(),
                    NumeroDocumento = row.NumeroDocumento.Trim(),
                    Monto = row.MontoPrestado,
                };

                try
                {
                    ValidarRequeridos(row);

                    // Código único en el archivo y en la base.
                    if (!codigosEnArchivo.Add(row.CodigoPrestamo.Trim()))
                        throw new InvalidOperationException($"El código de préstamo '{row.CodigoPrestamo}' está duplicado en el archivo.");
                    if (codigosExistentes.Contains(row.CodigoPrestamo.Trim()))
                        throw new InvalidOperationException($"El código de préstamo '{row.CodigoPrestamo}' ya existe en el sistema.");

                    // Catálogos: nombres desconocidos se reportan como error de fila.
                    var tipoDoc = CatalogoPorNombre(catalogoTipoDoc, row.TipoDocumento);
                    var tipoPersona = CatalogoPorNombre(catalogoTipoPersona, row.TipoPersona);
                    var estadoPrestamo = CatalogoPorNombre(catalogoEstadoPrestamo, row.Estado);
                    var tipoPrestamo = CatalogoPorNombre(catalogoTipoPrestamo, row.TipoPrestamo);
                    var tipoCuota = CatalogoPorNombre(catalogoTipoCuota, row.Frecuencia);

                    if (tipoDoc is null)
                        throw new InvalidOperationException($"Tipo de documento '{row.TipoDocumento}' desconocido.");
                    if (tipoPersona is null)
                        throw new InvalidOperationException($"Tipo de persona '{row.TipoPersona}' desconocido.");
                    if (estadoPrestamo is null)
                        throw new InvalidOperationException($"Estado de préstamo '{row.Estado}' desconocido. Use Activo, Mora, Pagado, Cancelado, Castigado o Refinanciado.");
                    if (tipoPrestamo is null)
                        throw new InvalidOperationException($"Tipo de préstamo '{row.TipoPrestamo}' desconocido.");
                    if (tipoCuota is null)
                        throw new InvalidOperationException($"Frecuencia '{row.Frecuencia}' desconocida. Use Diario, Semanal, Quincenal o Mensual.");

                    var moneda = await _context.Monedas.AsNoTracking()
                        .FirstOrDefaultAsync(m => m.Codigo.ToLower() == row.Moneda.ToLowerInvariant(), cancellationToken)
                        ?? monedaBase;
                    if (moneda is null)
                        throw new InvalidOperationException("Moneda no encontrada.");

                    // Gestor: debe existir y estar vinculado a un usuario de Auth activo.
                    var gestor = ResolverGestor(row.CodigoGestor, gestores);
                    dto.CodigoGestor = gestor.Codigo;
                    dto.GestorNombre = gestor.NombreCompleto;

                    // Cliente: reutilizar por documento y validar nombre.
                    var claveCliente = ClaveCliente(tipoDoc.Id, row.NumeroDocumento.Trim());
                    Cliente cliente;
                    var clienteEsNuevo = false;
                    var clienteCreadoEnArchivo = false;
                    if (clientePorDocTipo.TryGetValue(claveCliente, out var existente))
                    {
                        if (!NombreCoincide(existente.NombreCompleto, row.NombreCompleto))
                            throw new InvalidOperationException(
                                $"El documento '{row.NumeroDocumento}' ya pertenece a '{existente.NombreCompleto}', que no coincide con '{row.NombreCompleto}'. Corrija el nombre o el documento.");

                        cliente = existente;
                        clientesExistentesVistos.Add(existente.Id);
                        dto.ClienteExistente = true;
                    }
                    else if (clientesNuevosPorClave.TryGetValue(claveCliente, out var nuevo))
                    {
                        if (!NombreCoincide(nuevo.NombreCompleto, row.NombreCompleto))
                            throw new InvalidOperationException(
                                $"El documento '{row.NumeroDocumento}' aparece dos veces en el archivo con nombres distintos ('{nuevo.NombreCompleto}' y '{row.NombreCompleto}').");

                        cliente = nuevo;
                        clienteCreadoEnArchivo = true;
                    }
                    else
                    {
                        cliente = new Cliente
                        {
                            Id = Guid.NewGuid(),
                            TenantId = tenantId,
                            NombreCompleto = row.NombreCompleto.Trim(),
                            NumeroDocumento = row.NumeroDocumento.Trim(),
                            TipoDocumentoId = tipoDoc.Id,
                            TipoPersonaId = tipoPersona.Id,
                            Telefono = Nulo(row.Telefono),
                            Email = Nulo(row.Email),
                            Direccion = Nulo(row.Direccion),
                            EsNacional = true,
                            GestorId = gestor.AuthUserId,
                            CreatedBy = usuario,
                        };
                        clientesNuevosPorClave[claveCliente] = cliente;
                        clienteEsNuevo = true;
                    }

                    // Duplicado potencial: mismo cliente + mismo monto + misma fecha.
                    var claveDuplicado = ClaveDuplicado(cliente.Id, row.MontoPrestado, row.FechaDesembolso);
                    if (!clienteEsNuevo && duplicadosBd.Contains(claveDuplicado))
                        throw new InvalidOperationException("Ya existe un préstamo de este cliente con el mismo monto y la misma fecha de desembolso.");
                    if (duplicadosEnArchivo.TryGetValue(claveDuplicado, out var filaDuplicada))
                        throw new InvalidOperationException($"Duplicado en el archivo: la fila {filaDuplicada} tiene el mismo cliente, monto y fecha de desembolso.");
                    duplicadosEnArchivo[claveDuplicado] = numeroFila;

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
                        GestorId = gestor.AuthUserId,
                        CreatedBy = usuario,
                    };

                    var esEstadoTerminal = EsEstadoTerminal(estadoPrestamo.Nombre);

                    // Plan de pagos (modelo simple "informal" o "sistema" con AmortizacionHelper).
                    var plan = modelo == "sistema" || modelo == "formal" || modelo == "sistematizado"
                        ? GenerarPlanSistema(row, tipoCuota, prestamo.Id, tenantId, catalogoEstadoCuota, metodoInteres, tipoTasa, diasNoCobro, usuario)
                        : GenerarPlanSimple(row, tipoCuota, prestamo.Id, tenantId, catalogoEstadoCuota, diasNoCobro, usuario);

                    foreach (var cuota in plan)
                        cuota.Id = Guid.NewGuid();

                    if (plan.Count == 0)
                        throw new InvalidOperationException("No se pudo generar el plan de pagos del préstamo.");
                    if (plan.Any(c => c.MontoCuota <= 0))
                        throw new InvalidOperationException("El plan de pagos generó cuotas con monto cero. Revise el monto, la tasa y el número de pagos.");

                    var totalPlan = Math.Round(plan.Sum(c => c.MontoCuota), 2);
                    ValidarSaldoDeclarado(row.SaldoPendiente, totalPlan, esEstadoTerminal);

                    // Pagos: si el archivo trae históricos se usan; si no, se reconstruyen
                    // asumiendo que cada cuota se pagó en su fecha de vencimiento.
                    var aplicado = new decimal[plan.Count];
                    var pagos = new List<Pago>();
                    var pagosReconstruidos = false;

                    if (pagosPorPrestamo.TryGetValue(row.CodigoPrestamo.Trim(), out var pagosExplicit) && pagosExplicit.Count > 0)
                    {
                        AplicarPagosExplicit(
                            prestamo, plan, pagosExplicit, tenantId, moneda.Id, catalogoMetodoPago,
                            estadoCuotaPendiente, usuario, aplicado, pagos);

                        if (!esEstadoTerminal)
                        {
                            var saldoCalculado = Math.Round(totalPlan - aplicado.Sum(), 2);
                            if (Math.Abs(saldoCalculado - row.SaldoPendiente) > Tolerancia)
                            {
                                throw new InvalidOperationException(
                                    $"Los pagos históricos aplicados ({aplicado.Sum():0.00}) no cuadran con el saldo pendiente declarado ({row.SaldoPendiente:0.00}); diferencia {Math.Abs(saldoCalculado - row.SaldoPendiente):0.00}. Corrija los pagos o el saldo.");
                            }
                        }
                    }
                    else
                    {
                        pagosReconstruidos = true;
                    }

                    // Los préstamos cerrados (pagados, cancelados, castigados o refinanciados)
                    // se completan hasta cubrir el plan completo.
                    var objetivoPagado = esEstadoTerminal ? totalPlan : Math.Round(totalPlan - row.SaldoPendiente, 2);
                    CompletarPagos(
                        prestamo, plan, objetivoPagado, tenantId, moneda.Id, catalogoMetodoPago,
                        usuario, aplicado, pagos);

                    // Estados de cuota y saldo de capital.
                    // Para una cuota Parcial, SaldoRestante guarda el monto pendiente de la cuota
                    // (misma convención que PagoService), para que un pago posterior aplique bien.
                    for (var i = 0; i < plan.Count; i++)
                    {
                        var cuota = plan[i];
                        if (esEstadoTerminal || aplicado[i] >= cuota.MontoCuota - Tolerancia)
                        {
                            cuota.EstadoCuotaId = estadoCuotaPagada;
                            cuota.SaldoRestante = 0;
                        }
                        else if (aplicado[i] > Tolerancia)
                        {
                            cuota.EstadoCuotaId = estadoCuotaParcial;
                            cuota.SaldoRestante = Math.Round(cuota.MontoCuota - aplicado[i], 2);
                        }
                        else
                        {
                            cuota.EstadoCuotaId = estadoCuotaPendiente;
                        }
                    }

                    // Misma fórmula que PagoService: capital de todas las cuotas no pagadas.
                    prestamo.SaldoCapital = esEstadoTerminal
                        ? 0
                        : Math.Round(plan.Where(c => c.EstadoCuotaId != estadoCuotaPagada).Sum(c => c.Capital), 2);
                    prestamo.SaldoPendiente = esEstadoTerminal ? 0 : Math.Round(row.SaldoPendiente, 2);
                    prestamo.FechaVencimiento = plan[^1].FechaVencimiento;

                    // Gestión de cobranza: el préstamo nunca queda huérfano.
                    var estadoGestionNombre = EstadoGestionPara(estadoPrestamo.Nombre);
                    var estadoGestion = CatalogoPorNombre(catalogoEstadoGestion, estadoGestionNombre)
                        ?? throw new InvalidOperationException($"No existe el estado de gestión de cobranza '{estadoGestionNombre}' en el catálogo del tenant.");

                    var gestion = new GestionCobranza
                    {
                        TenantId = tenantId,
                        PrestamoId = prestamo.Id,
                        GestorId = gestor.AuthUserId,
                        GestorNombre = gestor.NombreCompleto,
                        GestorCobranzaId = gestor.Id,
                        EstadoId = estadoGestion.Id,
                        FechaAsignacion = row.FechaDesembolso,
                        Notas = "Carga de cartera",
                        CreatedBy = usuario,
                    };

                    var filaPreparada = new PrestamoRowPreparado
                    {
                        Prestamo = prestamo,
                        Cuotas = plan,
                        Gestion = gestion,
                        PagosReconstruidos = pagosReconstruidos,
                    };
                    if (clienteEsNuevo)
                        filaPreparada.ClientesNuevos.Add(cliente);

                    preparacion.Filas.Add(filaPreparada);
                    resultado.PrestamosCreados++;
                    resultado.CuotasGeneradas += plan.Count;
                    resultado.PagosImportados += pagosReconstruidos ? 0 : pagos.Count;
                    resultado.PagosReconstruidos += pagosReconstruidos ? pagos.Count : 0;

                    dto.SaldoPendiente = prestamo.SaldoPendiente;
                    dto.Cuotas = plan.Count;
                    dto.Pagos = pagos.Count;
                    dto.PagosReconstruidos = pagosReconstruidos;
                    dto.Estado = "OK";
                    var origenCliente = clienteEsNuevo
                        ? "Cliente nuevo."
                        : clienteCreadoEnArchivo
                            ? "Cliente creado en este archivo (reutilizado)."
                            : "Cliente existente reutilizado.";
                    dto.Mensaje = pagosReconstruidos
                        ? origenCliente + " Pagos reconstruidos según el saldo."
                        : origenCliente + " Pagos tomados de la hoja de pagos históricos.";
                    resultado.Filas.Add(dto);
                }
                catch (Exception ex)
                {
                    var mensaje = ex.Message.Replace(Environment.NewLine, " ");
                    resultado.Errores.Add(Error(numeroFila.ToString(), "Préstamos", row.CodigoPrestamo, mensaje));
                    dto.Estado = "Error";
                    dto.Mensaje = mensaje;
                    resultado.Filas.Add(dto);
                }
            }

            resultado.ClientesExistentes = clientesExistentesVistos.Count;
            resultado.ClientesCreados = clientesNuevosPorClave.Count;

            // Pagos que referencian préstamos que no vienen en el archivo: se ignoran, pero
            // se avisa para que el usuario detecte un código mal escrito.
            var codigosCargados = new HashSet<string>(
                resultado.Filas.Select(f => f.CodigoPrestamo), StringComparer.OrdinalIgnoreCase);
            foreach (var codigoHuerfano in pagosPorPrestamo.Keys.Where(k => !codigosCargados.Contains(k)))
            {
                resultado.Advertencias.Add(
                    $"Se ignoraron los pagos del préstamo '{codigoHuerfano}': ese código no aparece en la hoja 'Préstamos'.");
            }

            resultado.PuedeImportar = resultado.Errores.Count == 0
                && resultado.PrestamosCreados > 0
                && resultado.Filas.All(f => f.Estado != "Error");

            return preparacion;
        }

        private async Task<Dictionary<string, List<CarteraPagoRow>>> LeerPagosAsync(
            Dictionary<string, List<List<string?>>> hojas, CancellationToken cancellationToken)
        {
            var pagosPorPrestamo = new Dictionary<string, List<CarteraPagoRow>>(StringComparer.OrdinalIgnoreCase);
            var tablaPagos = ObtenerTabla(hojas, "Pagos Históricos");
            if (tablaPagos == null) return pagosPorPrestamo;

            var columnas = MapaColumnas(tablaPagos, "Código préstamo");
            var colCodigo = Indice(columnas, "codigo prestamo", "codigo de prestamo", "codigo");
            var colFecha = Indice(columnas, "fecha pago", "fecha de pago");
            var colMonto = Indice(columnas, "monto pagado", "monto", "abono");
            var colMetodo = Indice(columnas, "metodo de pago", "metodo", "forma de pago");
            if (colCodigo < 0 || colFecha < 0 || colMonto < 0)
                throw new InvalidOperationException("La hoja 'Pagos Históricos' no tiene las columnas 'Código préstamo', 'Fecha pago' y 'Monto pagado'.");

            foreach (var (numeroFila, fila) in FilasDesdeCabecera(tablaPagos, "Código préstamo"))
            {
                var codigo = (Valor(fila, colCodigo) ?? "").Trim();
                if (codigo.Length == 0) continue;

                // La fila de ejemplo de la plantilla no se procesa.
                if (codigo.StartsWith("EJEMPLO", StringComparison.OrdinalIgnoreCase)) continue;

                if (!TryParseFecha(Valor(fila, colFecha), out var fecha))
                    throw new InvalidOperationException($"Pago de la fila {numeroFila}: la fecha '{Valor(fila, colFecha)}' no es válida.");

                if (!TryParseDecimal(Valor(fila, colMonto), out var monto) || monto <= 0)
                    throw new InvalidOperationException($"Pago de la fila {numeroFila}: el monto pagado debe ser mayor que cero.");

                var pago = new CarteraPagoRow
                {
                    Fila = numeroFila,
                    CodigoPrestamo = codigo,
                    FechaPago = fecha,
                    MontoPagado = monto,
                    MetodoPago = string.IsNullOrWhiteSpace(Valor(fila, colMetodo)) ? MetodoPagoReconstruido : Valor(fila, colMetodo)!.Trim(),
                };

                if (!pagosPorPrestamo.TryGetValue(codigo, out var lista))
                    pagosPorPrestamo[codigo] = lista = new List<CarteraPagoRow>();
                lista.Add(pago);
            }

            return pagosPorPrestamo;
        }

        private static void ValidarRequeridos(CarteraPrestamoRow row)
        {
            if (string.IsNullOrWhiteSpace(row.NombreCompleto))
                throw new InvalidOperationException("Falta el nombre del cliente.");
            if (string.IsNullOrWhiteSpace(row.NumeroDocumento))
                throw new InvalidOperationException("Falta el número de documento del cliente.");
            if (!row.FechaDesembolsoInformada)
                throw new InvalidOperationException("Falta la fecha de desembolso o no tiene un formato válido.");
            if (!row.SaldoPendienteInformado)
                throw new InvalidOperationException("Falta el saldo pendiente.");
            if (row.MontoPrestado <= 0)
                throw new InvalidOperationException("El monto prestado debe ser mayor que cero.");
            if (row.NumeroPagos <= 0)
                throw new InvalidOperationException("El número de pagos debe ser mayor que cero.");
            if (row.TasaInteres < 0)
                throw new InvalidOperationException("El interés no puede ser negativo.");
            if (string.IsNullOrWhiteSpace(row.CodigoGestor))
                throw new InvalidOperationException("Falta el código del gestor.");

            // Límites reales de las columnas: se validan aquí para que el error sea de fila
            // y no una excepción de base de datos al final de la transacción.
            if (row.CodigoPrestamo.Trim().Length > 30)
                throw new InvalidOperationException($"El código de préstamo '{row.CodigoPrestamo}' supera los 30 caracteres permitidos.");
            if (row.NombreCompleto.Trim().Length > 200)
                throw new InvalidOperationException("El nombre del cliente supera los 200 caracteres permitidos.");
            if (row.NumeroDocumento.Trim().Length > 20)
                throw new InvalidOperationException($"El documento '{row.NumeroDocumento}' supera los 20 caracteres permitidos.");
            if (row.Telefono is { Length: > 20 })
                throw new InvalidOperationException("El teléfono supera los 20 caracteres permitidos.");
            if (row.Email is { Length: > 200 })
                throw new InvalidOperationException("El correo supera los 200 caracteres permitidos.");
            if (row.Direccion is { Length: > 500 })
                throw new InvalidOperationException("La dirección supera los 500 caracteres permitidos.");
        }

        private static void ValidarSaldoDeclarado(decimal saldo, decimal totalPlan, bool esEstadoTerminal)
        {
            if (saldo < -Tolerancia)
                throw new InvalidOperationException("El saldo pendiente no puede ser negativo.");

            if (esEstadoTerminal)
            {
                if (saldo > Tolerancia)
                    throw new InvalidOperationException($"El préstamo está en estado cerrado pero declara saldo pendiente {saldo:0.00}. Use saldo 0 o corrija el estado.");
                return;
            }

            if (saldo <= Tolerancia)
                throw new InvalidOperationException("Un préstamo vigente no puede tener saldo pendiente 0. Si está pagado, use el estado 'Pagado'.");

            if (saldo > totalPlan + Tolerancia)
                throw new InvalidOperationException($"El saldo pendiente ({saldo:0.00}) es mayor que el total del plan de pagos ({totalPlan:0.00}). Revise el monto, la tasa o el número de pagos.");
        }

        private static CarteraGestorDisponibleDto ResolverGestor(string? codigo, IReadOnlyList<CarteraGestorDisponibleDto> gestores)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                throw new InvalidOperationException("Falta el código del gestor.");

            var buscado = Normalizar(codigo);
            var candidatos = gestores.Where(g => CoincideGestor(g, buscado)).ToList();

            if (candidatos.Count == 0)
                throw new InvalidOperationException($"El gestor '{codigo.Trim()}' no existe. Use el código de usuario de Auth (por ejemplo jperez) de un gestor ya registrado.");

            if (candidatos.Count > 1)
                throw new InvalidOperationException($"El gestor '{codigo.Trim()}' es ambiguo: coincide con {string.Join(", ", candidatos.Select(c => c.Codigo))}. Use el código de usuario exacto.");

            var gestor = candidatos[0];
            if (!gestor.Vinculado || !gestor.Activo)
                throw new InvalidOperationException($"El gestor '{codigo.Trim()}' no está disponible. {gestor.Mensaje}");

            return gestor;
        }

        private static bool CoincideGestor(CarteraGestorDisponibleDto gestor, string buscado)
        {
            if (string.IsNullOrWhiteSpace(buscado)) return false;

            return Normalizar(gestor.Codigo) == buscado
                || Normalizar(gestor.Email) == buscado
                || Normalizar(gestor.Email?.Split('@').FirstOrDefault()) == buscado
                || Normalizar(gestor.NombreCompleto) == buscado;
        }

        #endregion

        #region Pagos: históricos y reconstrucción

        /// <summary>
        /// Aplica los pagos históricos del archivo en orden FIFO sobre las cuotas y
        /// devuelve el monto aplicado por cuota. Falla si un pago excede el plan.
        /// </summary>
        private static void AplicarPagosExplicit(
            Prestamo prestamo,
            List<PlanPago> plan,
            List<CarteraPagoRow> pagos,
            Guid tenantId,
            Guid monedaId,
            Dictionary<string, MetodoPago> catalogoMetodoPago,
            Guid estadoPendiente,
            string usuario,
            decimal[] aplicado,
            List<Pago> pagosCreados)
        {
            foreach (var pg in pagos.OrderBy(p => p.FechaPago).ThenBy(p => p.Fila))
            {
                var metodo = CatalogoPorNombre(catalogoMetodoPago, pg.MetodoPago)
                    ?? throw new InvalidOperationException($"Pago de la fila {pg.Fila}: método de pago '{pg.MetodoPago}' desconocido.");

                var pago = new Pago
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PrestamoId = prestamo.Id,
                    MontoPagado = Math.Round(pg.MontoPagado, 2),
                    MonedaId = monedaId,
                    FechaPago = pg.FechaPago,
                    MetodoPagoId = metodo.Id,
                    UsuarioRegistra = usuario,
                    CreatedBy = usuario,
                    Notas = $"Pago histórico importado (fila {pg.Fila})",
                };

                var restante = Math.Round(pg.MontoPagado, 2);
                for (var i = 0; i < plan.Count && restante > 0.0001m; i++)
                {
                    var cuota = plan[i];
                    var capacidad = Math.Round(cuota.MontoCuota - aplicado[i], 2);
                    if (capacidad <= 0.0001m) continue;

                    var aplicar = Math.Min(restante, capacidad);
                    var estadoAnterior = aplicado[i] > 0.0001m ? "Parcial" : "Pendiente";
                    aplicado[i] += aplicar;
                    var estadoNuevo = aplicado[i] >= cuota.MontoCuota - Tolerancia ? "Pagada" : "Parcial";

                    if (pago.PlanPagoId is null)
                        pago.PlanPagoId = cuota.Id;

                    pago.Distribucion.Add(new PagoCuota
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        PagoId = pago.Id,
                        PlanPagoId = cuota.Id,
                        NumeroCuota = cuota.NumeroCuota,
                        MontoAplicado = Math.Round(aplicar, 2),
                        EstadoAnterior = estadoAnterior,
                        EstadoNuevo = estadoNuevo,
                    });

                    restante -= aplicar;
                }

                if (restante > 0.0001m)
                    throw new InvalidOperationException($"Pago de la fila {pg.Fila}: el monto ({pg.MontoPagado:0.00}) excede el saldo del plan de pagos.");

                prestamo.Pagos.Add(pago);
                pagosCreados.Add(pago);
            }
        }

        /// <summary>
        /// Completa los pagos hasta cubrir <paramref name="objetivoPagado"/> del plan.
        /// Cada pago se registra en la fecha de vencimiento de su cuota. Se usa tanto para
        /// reconstruir el historial completo como para cerrar préstamos en estado terminal.
        /// </summary>
        private static void CompletarPagos(
            Prestamo prestamo,
            List<PlanPago> plan,
            decimal objetivoPagado,
            Guid tenantId,
            Guid monedaId,
            Dictionary<string, MetodoPago> catalogoMetodoPago,
            string usuario,
            decimal[] aplicado,
            List<Pago> pagosCreados)
        {
            var restante = Math.Round(objetivoPagado - aplicado.Sum(), 2);
            // Diferencias de centavos por redondeo no generan pagos espurios: el saldo
            // declarado sigue siendo la fuente de verdad.
            if (restante <= Tolerancia) return;

            var metodo = CatalogoPorNombre(catalogoMetodoPago, MetodoPagoReconstruido)
                ?? throw new InvalidOperationException($"No existe el método de pago '{MetodoPagoReconstruido}' en el catálogo del tenant.");

            for (var i = 0; i < plan.Count && restante > 0.0001m; i++)
            {
                var cuota = plan[i];
                var capacidad = Math.Round(cuota.MontoCuota - aplicado[i], 2);
                if (capacidad <= 0.0001m) continue;

                var aplicar = Math.Round(Math.Min(restante, capacidad), 2);
                if (aplicar <= 0.0001m) continue;

                var estadoAnterior = aplicado[i] > 0.0001m ? "Parcial" : "Pendiente";
                aplicado[i] += aplicar;
                var estadoNuevo = aplicado[i] >= cuota.MontoCuota - Tolerancia ? "Pagada" : "Parcial";

                var pago = new Pago
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PrestamoId = prestamo.Id,
                    PlanPagoId = cuota.Id,
                    MontoPagado = aplicar,
                    MonedaId = monedaId,
                    FechaPago = cuota.FechaVencimiento,
                    MetodoPagoId = metodo.Id,
                    UsuarioRegistra = usuario,
                    CreatedBy = usuario,
                    Notas = "Pago reconstruido en la carga de cartera (fecha de vencimiento)",
                };

                pago.Distribucion.Add(new PagoCuota
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PagoId = pago.Id,
                    PlanPagoId = cuota.Id,
                    NumeroCuota = cuota.NumeroCuota,
                    MontoAplicado = aplicar,
                    EstadoAnterior = estadoAnterior,
                    EstadoNuevo = estadoNuevo,
                });

                prestamo.Pagos.Add(pago);
                pagosCreados.Add(pago);
                restante -= aplicar;
            }

            if (restante > 0.0001m)
                throw new InvalidOperationException("No se pudo reconstruir el historial de pagos: el saldo declarado no cuadra con el plan.");
        }

        #endregion

        #region Planes de pago

        private static List<PlanPago> GenerarPlanSimple(
            CarteraPrestamoRow row, TipoCuota tipoCuota, Guid prestamoId, Guid tenantId,
            Dictionary<string, EstadoCuota> estadoCuota, List<int>? diasExcluidos, string usuario)
        {
            var plan = new List<PlanPago>();
            var n = row.NumeroPagos;
            var totalInteresTeorico = row.MontoPrestado * row.TasaInteres / 100m;
            var totalTeorico = row.MontoPrestado + totalInteresTeorico;
            var capitalCuota = Math.Round(row.MontoPrestado / n, 2);

            // Si la plantilla informa el valor de la cuota real, ese manda: la cartera histórica
            // puede tener una cuota distinta a la teórica por redondeos o acuerdos previos.
            var valorCuota = row.ValorCuota > 0
                ? Math.Round(row.ValorCuota, 2)
                : Math.Round(totalTeorico / n, 2);

            if (valorCuota < capitalCuota - Tolerancia)
                throw new InvalidOperationException(
                    $"El valor de cuota ({valorCuota:0.00}) es menor que la cuota de capital ({capitalCuota:0.00}); el préstamo no amortiza.");

            // El total de intereses del plan se deriva de la cuota real para que
            // MontoCuota = Capital + Interes en todas las filas.
            var totalInteresPlan = Math.Round(valorCuota * n - row.MontoPrestado, 2);
            if (totalInteresPlan < -Tolerancia)
                throw new InvalidOperationException(
                    $"El valor de cuota ({valorCuota:0.00}) por {n} pagos no cubre el monto prestado ({row.MontoPrestado:0.00}).");

            var interesCuota = Math.Round(totalInteresPlan / n, 2);
            var estadoPendienteId = EstadoCuotaPendiente(estadoCuota);
            var saldo = row.MontoPrestado;
            var fecha = row.FechaDesembolso;

            for (var i = 1; i <= n; i++)
            {
                // La primera cuota vence un período después del desembolso, igual que el
                // generador estándar de amortización.
                fecha = AvanzarFecha(fecha, tipoCuota);

                // Días que la empresa no cobra: en cuotas diarias se salta al siguiente día
                // hábil, misma convención que AmortizacionHelper.CalcularFechas.
                if (tipoCuota.DiasPeriodo == 1 && diasExcluidos is { Count: > 0 })
                {
                    while (diasExcluidos.Contains((int)fecha.DayOfWeek))
                        fecha = fecha.AddDays(1);
                }

                var capital = i == n
                    ? Math.Round(row.MontoPrestado - capitalCuota * (n - 1), 2)
                    : capitalCuota;
                var interes = i == n
                    ? Math.Round(totalInteresPlan - interesCuota * (n - 1), 2)
                    : interesCuota;

                saldo = Math.Max(0, Math.Round(saldo - capital, 2));

                plan.Add(new PlanPago
                {
                    TenantId = tenantId,
                    PrestamoId = prestamoId,
                    NumeroCuota = i,
                    FechaVencimiento = fecha,
                    MontoCuota = Math.Round(capital + interes, 2),
                    Capital = capital,
                    Interes = interes,
                    SaldoRestante = saldo,
                    EstadoCuotaId = estadoPendienteId,
                    CreatedBy = usuario,
                });
            }

            return plan;
        }

        /// <summary>Avanza una fecha según la periodicidad de la cuota (misma convención que AmortizacionHelper).</summary>
        private static DateTime AvanzarFecha(DateTime fecha, TipoCuota tipoCuota)
        {
            var dias = tipoCuota.DiasPeriodo > 0 ? tipoCuota.DiasPeriodo : 30;
            return dias switch
            {
                1 => fecha.AddDays(1),
                7 => fecha.AddDays(7),
                15 => fecha.AddDays(15),
                30 => fecha.AddMonths(1),
                _ => fecha.AddDays(dias),
            };
        }

        /// <summary>
        /// Modelo "sistema": usa el generador estándar de amortización (Francés la mayoría de
        /// las veces, parámetro Cartera.MetodoInteres).
        /// </summary>
        private static List<PlanPago> GenerarPlanSistema(
            CarteraPrestamoRow row, TipoCuota tipoCuota, Guid prestamoId, Guid tenantId,
            Dictionary<string, EstadoCuota> estadoCuota, int metodoInteres, int? tipoTasa,
            List<int>? diasExcluidos, string usuario)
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
                tipoTasa: tipoTasa,
                diasExcluidos: diasExcluidos);

            foreach (var cuota in plan)
                cuota.CreatedBy = usuario;

            return plan;
        }

        #endregion

        #region Helpers

        private string UsuarioActual() => string.IsNullOrEmpty(_currentUser.UserId) ? "import" : _currentUser.UserId;

        private static bool EsEstadoTerminal(string estadoNombre) => estadoNombre switch
        {
            "Pagado" or "Cancelado" or "Castigado" or "Refinanciado" => true,
            _ => false,
        };

        private static string EstadoGestionPara(string estadoPrestamo) => estadoPrestamo switch
        {
            "Mora" => "EnMora",
            "Refinanciado" => "Refinanciado",
            "Castigado" => "Castigado",
            "Cancelado" => "Cancelado",
            _ => "AlDía",
        };

        private static Guid EstadoCuotaPagada(Dictionary<string, EstadoCuota> cat)
            => CatalogoPorNombre(cat, "Pagada")?.Id ?? Guid.Empty;

        private static Guid EstadoCuotaPendiente(Dictionary<string, EstadoCuota> cat)
            => CatalogoPorNombre(cat, "Pendiente")?.Id ?? Guid.Empty;

        private static Guid EstadoCuotaParcial(Dictionary<string, EstadoCuota> cat)
            => CatalogoPorNombre(cat, "Parcial")?.Id ?? Guid.Empty;

        private static CarteraPrestamoRow ParsePrestamo(int numeroFila, List<string?> fila, Dictionary<string, int> columnas)
        {
            var fechaValida = TryParseFecha(Texto(fila, columnas, "fecha desembolso", "fecha de desembolso"), out var fecha);
            var saldoValido = TryParseDecimal(Texto(fila, columnas, "saldo pendiente", "saldo"), out var saldo);

            return new CarteraPrestamoRow
            {
                Fila = numeroFila,
                NombreCompleto = (Texto(fila, columnas, "cliente (nombre completo)", "cliente", "nombre completo", "nombre cliente") ?? "").Trim(),
                NumeroDocumento = (Texto(fila, columnas, "numero de documento", "no documento", "numero documento", "documento", "cedula", "identificacion") ?? "").Trim(),
                TipoDocumento = ValorODefecto(fila, columnas, "Cédula", "tipo documento"),
                TipoPersona = ValorODefecto(fila, columnas, "Natural", "tipo persona"),
                Telefono = Texto(fila, columnas, "telefono"),
                Email = Texto(fila, columnas, "email", "correo", "correo electronico"),
                Direccion = Texto(fila, columnas, "direccion"),
                CodigoPrestamo = (Texto(fila, columnas, "codigo prestamo", "codigo de prestamo", "codigo") ?? "").Trim(),
                FechaDesembolso = fechaValida ? fecha : DateTime.UtcNow.Date,
                FechaDesembolsoInformada = fechaValida,
                MontoPrestado = ParseDecimal(Texto(fila, columnas, "monto prestado", "monto", "capital"), 0),
                TasaInteres = ParseDecimal(Texto(fila, columnas, "interes %", "interes", "tasa interes"), 0),
                NumeroPagos = (int)Math.Round(ParseDecimal(Texto(fila, columnas, "n pagos", "no pagos", "numero pagos", "num pagos", "plazo", "cuotas"), 0)),
                ValorCuota = ParseDecimal(Texto(fila, columnas, "valor cuota", "cuota"), 0),
                Frecuencia = ValorODefecto(fila, columnas, "Diario", "frecuencia", "periodicidad"),
                Moneda = ValorODefecto(fila, columnas, "NIO", "moneda"),
                TipoPrestamo = ValorODefecto(fila, columnas, "Personal", "tipo prestamo"),
                SaldoPendiente = saldoValido ? saldo : 0,
                SaldoPendienteInformado = saldoValido,
                Estado = ValorODefecto(fila, columnas, "Activo", "estado"),
                CodigoGestor = Texto(fila, columnas, "codigo gestor", "codigo de gestor", "gestor", "nombre gestor", "usuario gestor", "email gestor"),
            };
        }

        private static string ValorODefecto(List<string?> fila, Dictionary<string, int> columnas, string defecto, params string[] candidatos)
        {
            var valor = Texto(fila, columnas, candidatos);
            return string.IsNullOrWhiteSpace(valor) ? defecto : valor.Trim();
        }

        private static string? Nulo(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

        private static string? Valor(List<string?> fila, int index) =>
            index >= 0 && index < fila.Count ? fila[index] : null;

        private static string? Texto(List<string?> fila, Dictionary<string, int> columnas, params string[] candidatos)
        {
            var indice = Indice(columnas, candidatos);
            return Valor(fila, indice);
        }

        private static int Indice(Dictionary<string, int> columnas, params string[] candidatos)
        {
            foreach (var candidato in candidatos)
            {
                var key = NormalizarCabecera(candidato);
                if (columnas.TryGetValue(key, out var indice))
                    return indice;
            }
            return -1;
        }

        private static int RequerirColumna(Dictionary<string, int> columnas, List<string> faltantes, string nombreVisible, params string[] candidatos)
        {
            var indice = Indice(columnas, candidatos);
            if (indice < 0)
                faltantes.Add(nombreVisible);
            return indice;
        }

        private static decimal ParseDecimal(string? v, decimal def)
            => TryParseDecimal(v, out var d) ? d : def;

        private static bool TryParseDecimal(string? v, out decimal valor)
        {
            valor = 0;
            if (string.IsNullOrWhiteSpace(v)) return false;

            var texto = v.Trim().Replace("\"", "").Replace(" ", "");
            texto = texto.Replace("C$", "").Replace("$", "").Replace("NIO", "").Replace("USD", "");
            if (texto.EndsWith("%")) texto = texto[..^1];

            // Si trae ambos separadores, la coma es de miles.
            if (texto.Contains(',') && texto.Contains('.'))
                texto = texto.Replace(",", "");
            else if (texto.Contains(',') && !texto.Contains('.'))
                texto = texto.Replace(',', '.');
            else if (texto.Count(c => c == '.') > 1)
                texto = texto.Replace(".", "");

            return decimal.TryParse(texto, NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out valor);
        }

        private static bool TryParseFecha(string? v, out DateTime fecha)
        {
            fecha = default;
            if (string.IsNullOrWhiteSpace(v)) return false;

            var texto = v.Trim();

            // Fecha serial de Excel (double).
            if (double.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out var serial) && serial > 20000)
            {
                try
                {
                    fecha = DateTime.SpecifyKind(DateTime.FromOADate(serial), DateTimeKind.Utc);
                    return true;
                }
                catch
                {
                    return false;
                }
            }

            // dd-MMM-yyyy (ej: 27-ago-2026), dd-MM-yyyy, ISO o formatos locales.
            var cult = new CultureInfo("es-ES");
            if (DateTime.TryParseExact(texto, new[] { "dd-MMM-yyyy", "dd-MM-yyyy", "yyyy-MM-dd", "dd/MM/yyyy", "M/d/yyyy" },
                cult, DateTimeStyles.None, out var exacta))
            {
                fecha = DateTime.SpecifyKind(exacta, DateTimeKind.Utc);
                return true;
            }

            if (DateTime.TryParse(texto, cult, DateTimeStyles.None, out var libre))
            {
                fecha = DateTime.SpecifyKind(libre, DateTimeKind.Utc);
                return true;
            }

            return false;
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
            var buscada = Normalizar(nombre);
            var key = hojas.Keys.FirstOrDefault(k => Normalizar(k) == buscada);
            return key != null ? hojas[key] : null;
        }

        /// <summary>
        /// Devuelve las filas de dato (número de fila real de Excel incluido) a partir de la
        /// fila que contenga la cabecera indicada, omitiendo filas totalmente vacías.
        /// </summary>
        private static IEnumerable<(int Numero, List<string?> Valores)> FilasDesdeCabecera(List<List<string?>> tabla, string cabecera)
        {
            var inicio = 0;
            var buscada = NormalizarCabecera(cabecera);
            for (var i = 0; i < tabla.Count; i++)
            {
                if (tabla[i].Any(c => NormalizarCabecera(c) == buscada))
                {
                    inicio = i + 1;
                    break;
                }
            }

            for (var i = inicio; i < tabla.Count; i++)
            {
                var fila = tabla[i];
                if (fila.All(c => string.IsNullOrWhiteSpace(c))) continue;
                yield return (i + 1, fila);
            }
        }

        private static Dictionary<string, int> MapaColumnas(List<List<string?>> tabla, string cabecera)
        {
            var mapa = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var buscada = NormalizarCabecera(cabecera);

            var indiceCabecera = -1;
            for (var i = 0; i < tabla.Count; i++)
            {
                if (tabla[i].Any(c => NormalizarCabecera(c) == buscada))
                {
                    indiceCabecera = i;
                    break;
                }
            }

            if (indiceCabecera < 0) return mapa;

            var fila = tabla[indiceCabecera];
            for (var i = 0; i < fila.Count; i++)
            {
                var key = NormalizarCabecera(fila[i]);
                if (key.Length > 0 && !mapa.ContainsKey(key))
                    mapa[key] = i;
            }

            return mapa;
        }

        private async Task<Dictionary<string, T>> ResolverCatalogoNombre<T>(CancellationToken ct) where T : CatalogoBase
        {
            var items = await _context.Set<T>().AsNoTracking().ToListAsync(ct);
            var dict = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
            foreach (var it in items)
                dict[Normalizar(it.Nombre)] = it;
            return dict;
        }

        private static T? CatalogoPorNombre<T>(Dictionary<string, T> dict, string nombre) where T : CatalogoBase =>
            dict.TryGetValue(Normalizar(nombre), out var v) ? v : null;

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

        private static string ClaveCliente(Guid tipoDocumentoId, string numeroDocumento)
            => $"{tipoDocumentoId}|{numeroDocumento.Trim().ToUpperInvariant()}";

        private static string ClaveDuplicado(Guid clienteId, decimal monto, DateTime fecha)
            => $"{clienteId}|{Math.Round(monto, 2).ToString(CultureInfo.InvariantCulture)}|{fecha:yyyy-MM-dd}";

        /// <summary>Compara nombres ignorando mayúsculas, acentos y espacios repetidos.</summary>
        private static bool NombreCoincide(string? a, string? b)
            => !string.IsNullOrWhiteSpace(a)
               && !string.IsNullOrWhiteSpace(b)
               && Normalizar(a) == Normalizar(b);

        private static string Normalizar(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return string.Empty;

            var descompuesto = valor.Trim().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(descompuesto.Length);
            foreach (var ch in descompuesto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToLowerInvariant(ch));
            }

            var texto = Regex.Replace(sb.ToString().Normalize(NormalizationForm.FormC), @"\s+", " ");
            return texto.Trim();
        }

        private static string NormalizarCabecera(string? valor)
        {
            var texto = Normalizar(valor);
            return texto
                .Replace("°", "")
                .Replace("º", "")
                .Replace("  ", " ")
                .Trim();
        }

        private async Task<Consecutivo?> ObtenerConsecutivoReciboAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            const string clave = "Consecutivo.Recibo";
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

        /// <summary>Resultado del parseo del archivo, completamente en memoria.</summary>
        private sealed class CargaPreparada
        {
            public CarteraImportResultDto Resultado { get; } = new();
            public List<PrestamoRowPreparado> Filas { get; } = new();
            public string? ErrorBloqueante { get; set; }
        }

        /// <summary>Fila de préstamo validada, lista para materializar en un único SaveChanges.</summary>
        private sealed class PrestamoRowPreparado
        {
            public Prestamo Prestamo { get; init; } = null!;
            public GestionCobranza Gestion { get; init; } = null!;
            public List<PlanPago> Cuotas { get; init; } = new();
            public List<Cliente> ClientesNuevos { get; init; } = new();
            public bool PagosReconstruidos { get; init; }
        }

        #endregion
    }
}
