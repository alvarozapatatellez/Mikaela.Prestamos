using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using System.Security.Cryptography;
using System.Text;

namespace Mikaela.Prestamos.Api.Services
{
    /// <summary>
    /// Siembra datos demo del tenant "Prestamos Mikaela" (solo Development).
    /// Genera los planes de pago con AmortizacionHelper para que siempre sean
    /// consistentes (mismos montos/tasas/gestores que la data demo original,
    /// sin necesidad de scripts de corrección de saldos).
    /// </summary>
    public static class DemoDataSeeder
    {
        // Debe coincidir con Merakodesoft.Auth.Controller.Api/SeedData/seed-tenant.json
        public static readonly Guid DemoTenantId = Guid.Parse("a2425be4-3419-450a-aa82-2056ebe0cab7");

        private static readonly DateTime FechaBase = new(2026, 7, 31, 6, 0, 0, DateTimeKind.Utc);

        public static void Seed(PrestamosDbContext db)
        {
            // Asegura catálogos, consecutivos, parámetros y plantillas del tenant demo.
            DbInitializer.SeedTenantDefaults(db, DemoTenantId);

            if (db.Clientes.IgnoreQueryFilters().Any(c => c.TenantId == DemoTenantId))
                return;

            var tenantId = DemoTenantId;

            var cedula = Buscar(db.TiposDocumento, "Cédula");
            var personaNatural = Buscar(db.TiposPersona, "Natural");
            var clasificacionNatural = Buscar(db.ClasificacionesCliente, "Natural");
            var clasificacionVip = Buscar(db.ClasificacionesCliente, "VIP");
            var tipoPrestamo = Buscar(db.TiposPrestamo, "Personal");
            var tipoCuotaDiario = Buscar(db.TiposCuota, "Diario");
            var tipoCuotaQuincenal = Buscar(db.TiposCuota, "Quincenal");
            var tipoCuotaDiasEspecificos = Buscar(db.TiposCuota, "Días Específicos");
            var estadoCuotaPendiente = Buscar(db.EstadosCuota, "Pendiente");
            var estadoCuotaPagada = Buscar(db.EstadosCuota, "Pagada");
            var estadoPrestamoActivo = Buscar(db.EstadosPrestamo, "Activo");
            var metodoEfectivo = Buscar(db.MetodosPago, "Efectivo");
            var estadoAlDia = Buscar(db.EstadosGestionCobranza, "AlDía");
            var estadoPendienteDesembolso = Buscar(db.EstadosGestionCobranza, "PendienteDesembolso");
            var monedaNio = db.Monedas.First(m => m.Codigo == "NIO");

            var gestorDavidId = AuthUserGuid("drodriguez");
            var gestorNoeId = AuthUserGuid("nperez");
            var usuarioNoemaId = AuthUserGuid("nzapata");

            var gestorDavid = CrearGestor(db, tenantId, gestorDavidId, "David Rodriguez Zapata", "drodriguez@prestamosmikaela.com");
            var gestorNoe = CrearGestor(db, tenantId, gestorNoeId, "Noe Perez", "nperez@prestamosmikaela.com");

            var clienteNoelia = CrearCliente(db, tenantId, "Noelia Sandoval Vargas", "2812307880012S",
                "noeliasandovalvargas@gmail.com", "85674315", "Praderas de nuevo León, CASA F20",
                cedula.Id, personaNatural.Id, clasificacionNatural.Id, gestorDavid.Id);

            var clienteLuis = CrearCliente(db, tenantId, "Luis Manuel Zapata Millon", "2811509540004P",
                "luismanuelzapatamillon@gmail.com", "81322136", "Alfonso Cortes 1ra calle",
                cedula.Id, personaNatural.Id, clasificacionVip.Id, gestorDavid.Id);

            var clienteMario = CrearCliente(db, tenantId, "Mario Altamirano", "2810108930007P",
                "josemario_altamirano@yahoo.com", "76829603", "Costado Norte Cancha de las Palmeras",
                cedula.Id, personaNatural.Id, clasificacionNatural.Id, gestorNoe.Id);

            // Préstamo 1: Noelia - 7000 @18% / 30 cuotas diarias (salta domingos), gestor David.
            var prestamo1 = CrearPrestamo(db, tenantId, "PRES000001", clienteNoelia, tipoPrestamo,
                tipoCuotaDiario, estadoPrestamoActivo, estadoCuotaPendiente, monedaNio,
                monto: 7000m, tasa: 18m, plazo: 30,
                fechaDesembolso: FechaBase,
                diasPorPeriodo: 1, periodosPorAnio: 365, metodoInteres: 4, diasExcluidos: [0],
                gestorId: gestorDavidId.ToString(), gestor: gestorDavid, fechaFirma: FechaBase,
                numeroContrato: "CONT000001");

            // Préstamo 2: Luis - 5000 @18% / 6 cuotas quincenales, gestor David.
            var prestamo2 = CrearPrestamo(db, tenantId, "PRES000002", clienteLuis, tipoPrestamo,
                tipoCuotaQuincenal, estadoPrestamoActivo, estadoCuotaPendiente, monedaNio,
                monto: 5000m, tasa: 18m, plazo: 6,
                fechaDesembolso: FechaBase.AddDays(1),
                diasPorPeriodo: 15, periodosPorAnio: 26, metodoInteres: 4,
                gestorId: gestorDavidId.ToString(), gestor: gestorDavid, fechaFirma: FechaBase.AddDays(1),
                numeroContrato: "CONT000002");

            // Préstamo 3: Mario - 6000 @18% / 30 cuotas diarias (salta domingos), gestor Noe.
            var prestamo3 = CrearPrestamo(db, tenantId, "PRES000003", clienteMario, tipoPrestamo,
                tipoCuotaDiario, estadoPrestamoActivo, estadoCuotaPendiente, monedaNio,
                monto: 6000m, tasa: 18m, plazo: 30,
                fechaDesembolso: FechaBase.AddDays(1),
                diasPorPeriodo: 1, periodosPorAnio: 365, metodoInteres: 4, diasExcluidos: [0],
                gestorId: gestorNoeId.ToString(), gestor: gestorNoe, fechaFirma: FechaBase.AddDays(1),
                numeroContrato: "CONT000003");

            // Préstamo 4: Mario - 1000 @5% / 6 cuotas en días específicos 5 y 20, gestor David.
            var prestamo4 = CrearPrestamo(db, tenantId, "PRES000004", clienteMario, tipoPrestamo,
                tipoCuotaDiasEspecificos, estadoPrestamoActivo, estadoCuotaPendiente, monedaNio,
                monto: 1000m, tasa: 5m, plazo: 6,
                fechaDesembolso: FechaBase.AddDays(1),
                diasPorPeriodo: 30, periodosPorAnio: 12, diasEspecificos: [5, 20],
                gestorId: gestorDavidId.ToString(), gestor: gestorDavid, fechaFirma: FechaBase.AddDays(4),
                numeroContrato: "CONT000004");

            // Pagos demo (reproducen el estado actual de la data original).
            RegistrarPago(db, tenantId, prestamo1, 1, 275.33m, new DateTime(2026, 7, 31, 6, 0, 0, DateTimeKind.Utc),
                gestorDavidId.ToString(), "R000001", estadoCuotaPendiente, estadoCuotaPagada);
            RegistrarPago(db, tenantId, prestamo3, 2, 236.00m, new DateTime(2026, 8, 1, 6, 0, 0, DateTimeKind.Utc),
                usuarioNoemaId.ToString(), "R000002", estadoCuotaPendiente, estadoCuotaPagada);
            RegistrarPago(db, tenantId, prestamo3, 1, 236.00m, new DateTime(2026, 8, 1, 6, 0, 0, DateTimeKind.Utc),
                usuarioNoemaId.ToString(), "R000003", estadoCuotaPendiente, estadoCuotaPagada);
            RegistrarPago(db, tenantId, prestamo1, 2, 275.33m, new DateTime(2026, 8, 4, 0, 0, 0, DateTimeKind.Utc),
                usuarioNoemaId.ToString(), "R000004", estadoCuotaPendiente, estadoCuotaPagada);
            RegistrarPago(db, tenantId, prestamo1, 3, 275.33m, new DateTime(2026, 8, 4, 6, 0, 0, DateTimeKind.Utc),
                usuarioNoemaId.ToString(), "R000005", estadoCuotaPendiente, estadoCuotaPagada);
            RegistrarPago(db, tenantId, prestamo2, 1, 983.33m, new DateTime(2026, 8, 4, 18, 15, 15, DateTimeKind.Utc),
                usuarioNoemaId.ToString(), "R000006", estadoCuotaPendiente, estadoCuotaPagada);

            // Gestiones de cobranza: 3 al día, 1 pendiente de desembolso.
            CrearGestion(db, tenantId, prestamo1, gestorDavid, estadoAlDia, "Creada automáticamente al aprobar solicitud SOL000001");
            CrearGestion(db, tenantId, prestamo2, gestorDavid, estadoAlDia, "Creada automáticamente al aprobar solicitud SOL000002");
            CrearGestion(db, tenantId, prestamo3, gestorNoe, estadoAlDia, "Creada automáticamente al aprobar solicitud SOL000003");
            CrearGestion(db, tenantId, prestamo4, gestorDavid, estadoPendienteDesembolso, "Creada automáticamente al aprobar solicitud SOL000004");

            // Los consecutivos quedan alineados con la data sembrada.
            ActualizarConsecutivo(db, tenantId, "PRESTAMO", 4);
            ActualizarConsecutivo(db, tenantId, "RECIBO", 6);
            ActualizarConsecutivo(db, tenantId, "CONTRATO", 4);

            db.SaveChanges();
        }

        private static GestorCobranza CrearGestor(PrestamosDbContext db, Guid tenantId, Guid authUserId, string nombre, string email)
        {
            var id = authUserId.ToString();
            var existente = db.GestoresCobranza.IgnoreQueryFilters()
                .FirstOrDefault(g => g.TenantId == tenantId && g.AuthUserId == id);
            if (existente != null) return existente;

            var gestor = new GestorCobranza
            {
                TenantId = tenantId,
                AuthUserId = id,
                NombreCompleto = nombre,
                Email = email,
                CreatedBy = "seed",
            };
            db.GestoresCobranza.Add(gestor);
            return gestor;
        }

        private static Cliente CrearCliente(PrestamosDbContext db, Guid tenantId, string nombre, string documento,
            string email, string telefono, string direccion, Guid tipoDocumentoId, Guid tipoPersonaId,
            Guid clasificacionId, Guid gestorId)
        {
            var cliente = new Cliente
            {
                TenantId = tenantId,
                NombreCompleto = nombre,
                NumeroDocumento = documento,
                Email = email,
                Telefono = telefono,
                Direccion = direccion,
                TipoDocumentoId = tipoDocumentoId,
                TipoPersonaId = tipoPersonaId,
                EsNacional = true,
                ClasificacionId = clasificacionId,
                GestorId = gestorId.ToString(),
                CreatedBy = "seed",
            };
            db.Clientes.Add(cliente);
            return cliente;
        }

        private static Prestamo CrearPrestamo(PrestamosDbContext db, Guid tenantId, string codigo, Cliente cliente,
            TipoPrestamo tipoPrestamo, TipoCuota tipoCuota, EstadoPrestamo estado, EstadoCuota estadoPendiente,
            Moneda moneda, decimal monto, decimal tasa, int plazo, DateTime fechaDesembolso,
            int diasPorPeriodo, int periodosPorAnio, int? metodoInteres = null,
            List<int>? diasExcluidos = null, List<int>? diasEspecificos = null,
            string? gestorId = null, GestorCobranza? gestor = null,
            DateTime? fechaFirma = null, string? numeroContrato = null)
        {
            var prestamo = new Prestamo
            {
                TenantId = tenantId,
                Codigo = codigo,
                ClienteId = cliente.Id,
                TipoPrestamoId = tipoPrestamo.Id,
                TipoCuotaId = tipoCuota.Id,
                MontoAprobado = monto,
                TasaInteres = tasa,
                PlazoMeses = plazo,
                FechaDesembolso = fechaDesembolso,
                MonedaId = moneda.Id,
                EstadoId = estado.Id,
                GestorId = gestorId,
                CreatedBy = "seed",
            };
            db.Prestamos.Add(prestamo);

            var planes = AmortizacionHelper.CalcularAmortizacion(
                tenantId, prestamo.Id, monto, tasa, plazo, diasPorPeriodo, periodosPorAnio,
                fechaDesembolso, estadoPendiente.Id, metodoInteres, null, diasExcluidos, diasEspecificos);

            prestamo.FechaVencimiento = planes[^1].FechaVencimiento;
            prestamo.SaldoPendiente = planes.Sum(p => p.MontoCuota);
            prestamo.SaldoCapital = monto;

            foreach (var plan in planes)
            {
                plan.CreatedBy = "seed";
                db.PlanesPago.Add(plan);
            }

            if (gestor != null && numeroContrato != null)
            {
                var firma = fechaFirma ?? fechaDesembolso;
                var modelo = new ContratoModeloDto
                {
                    EmpresaNombre = "Prestamos Mikaela",
                    EmpresaSlogan = "",
                    Acreedor = new AcreedorContratoDto
                    {
                        Representante = "Prestamos Mikaela",
                        Cedula = "",
                        Domicilio = "",
                    },
                    Cliente = new ClienteContratoDto
                    {
                        NombreCompleto = cliente.NombreCompleto,
                        EstadoCivil = "",
                        ProfesionOficio = "",
                        Direccion = cliente.Direccion ?? "",
                        NumeroDocumento = cliente.NumeroDocumento,
                    },
                    Credito = new CreditoContratoDto
                    {
                        MontoCordobas = monto,
                        TasaInteresMensual = Math.Round(tasa / 12m, 2),
                        TasaMoratoria = 2m,
                        MontoCuota = planes[0].MontoCuota,
                        PlazoDiasOSemanas = plazo,
                        FechaInicio = fechaDesembolso,
                        FechaFinalizacion = prestamo.FechaVencimiento,
                        TipoCuota = tipoCuota.Nombre,
                    },
                    Garantia = new GarantiaContratoDto
                    {
                        EsCasaHabitacion = true,
                        SumaTotalEstimada = monto,
                    },
                    Cierre = new CierreContratoDto
                    {
                        Ciudad = "Managua",
                        FechaContrato = firma,
                    },
                };

                db.Contratos.Add(new Contrato
                {
                    TenantId = tenantId,
                    PrestamoId = prestamo.Id,
                    NumeroContrato = numeroContrato,
                    FechaFirma = firma,
                    ContenidoHtml = ContratoHtmlGenerator.Generar(modelo),
                    CreatedBy = "seed",
                });
            }

            return prestamo;
        }

        private static void RegistrarPago(PrestamosDbContext db, Guid tenantId, Prestamo prestamo, int numeroCuota,
            decimal monto, DateTime fechaPago, string usuario, string numeroRecibo,
            EstadoCuota estadoPendiente, EstadoCuota estadoPagada)
        {
            var cuota = db.PlanesPago.Local.First(c => c.PrestamoId == prestamo.Id && c.NumeroCuota == numeroCuota);
            cuota.EstadoCuotaId = estadoPagada.Id;

            var pago = new Pago
            {
                TenantId = tenantId,
                PrestamoId = prestamo.Id,
                PlanPagoId = cuota.Id,
                MontoPagado = monto,
                MonedaId = db.Monedas.First(m => m.Codigo == "NIO").Id,
                FechaPago = fechaPago,
                MetodoPagoId = db.MetodosPago.IgnoreQueryFilters()
                    .First(m => m.TenantId == tenantId && m.Nombre == "Efectivo").Id,
                UsuarioRegistra = usuario,
                NumeroRecibo = numeroRecibo,
                CreatedBy = "seed",
            };
            db.Pagos.Add(pago);

            pago.Distribucion.Add(new PagoCuota
            {
                TenantId = tenantId,
                PagoId = pago.Id,
                PlanPagoId = cuota.Id,
                NumeroCuota = numeroCuota,
                MontoAplicado = monto,
                EstadoAnterior = estadoPendiente.Nombre,
                EstadoNuevo = estadoPagada.Nombre,
                SaldoRestanteAnterior = cuota.SaldoRestante,
                CreatedBy = "seed",
            });
        }

        private static void CrearGestion(PrestamosDbContext db, Guid tenantId, Prestamo prestamo,
            GestorCobranza gestor, EstadoGestionCobranza estado, string notas)
        {
            db.GestionesCobranza.Add(new GestionCobranza
            {
                TenantId = tenantId,
                PrestamoId = prestamo.Id,
                GestorId = gestor.AuthUserId,
                GestorNombre = gestor.NombreCompleto,
                GestorCobranzaId = gestor.Id,
                EstadoId = estado.Id,
                FechaAsignacion = prestamo.FechaDesembolso,
                Notas = notas,
                CreatedBy = "seed",
            });
        }

        private static void ActualizarConsecutivo(PrestamosDbContext db, Guid tenantId, string codigo, int valor)
        {
            var consecutivo = db.Consecutivos.IgnoreQueryFilters()
                .First(c => c.TenantId == tenantId && c.Codigo == codigo);
            consecutivo.ValorActual = valor;
        }

        private static T Buscar<T>(DbSet<T> dbSet, string nombre) where T : CatalogoBase =>
            dbSet.IgnoreQueryFilters().First(e => e.TenantId == DemoTenantId && e.Nombre == nombre);

        // Misma derivación que Merakodesoft.Auth.Controller.Api/JsonSeedService.DeterministicUserId.
        private static Guid AuthUserGuid(string userName)
        {
            var seed = $"merakodesoft.auth.user:{DemoTenantId}:{userName.ToLowerInvariant()}";
            var hash = MD5.HashData(Encoding.UTF8.GetBytes(seed));
            return new Guid(hash);
        }
    }
}
