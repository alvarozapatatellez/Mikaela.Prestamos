using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Application.DTOs;
using Mikaela.Prestamos.Core.Application.Helpers;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using NetTopologySuite.Geometries;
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

        private const string NombreRutaMatutina = "Ruta cobro matutina";
        private const string NombreRutaVespertina = "Ruta cobro vespertina";

        public static void Seed(PrestamosDbContext db)
        {
            // Asegura catálogos, consecutivos, parámetros y plantillas del tenant demo.
            DbInitializer.SeedTenantDefaults(db, DemoTenantId);

            // Idempotente: asigna ubicación/geocerca a clientes demo que aún no la tengan.
            SeedUbicacionesCliente(db, DemoTenantId);

            if (db.Clientes.IgnoreQueryFilters().Any(c => c.TenantId == DemoTenantId))
            {
                // Base ya sembrada (arranque posterior): solo rellena rutas/visitas si faltan.
                SeedVisitasDemo(db, DemoTenantId);
                return;
            }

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

            // Cliente para el préstamo en desembolso pendiente (SOL000004). Se usa un cliente
            // distinto para no duplicar préstamos sobre el mismo cliente (regla de negocio).
            var clienteCarlos = CrearCliente(db, tenantId, "Carlos Mendoza Espinoza", "2810108950005S",
                "carlosmendozaespinoza@gmail.com", "88231456", "Villa Libertad, contiguo a la iglesia",
                cedula.Id, personaNatural.Id, clasificacionNatural.Id, gestorDavid.Id);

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

            // Préstamo 4: Carlos - 1000 @5% / 6 cuotas en días específicos 5 y 20, gestor David
            // (desembolso pendiente de entregar).
            var prestamo4 = CrearPrestamo(db, tenantId, "PRES000004", clienteCarlos, tipoPrestamo,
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

            // Gestión de cliente "Desembolso" para el préstamo pendiente de desembolso:
            // el generador unificado la levanta como visita PrimeraVisita el día de entrega.
            CrearGestionCliente(db, tenantId, prestamo4, clienteCarlos, gestorDavid,
                Buscar(db.EstadosGestionCliente, "Pendiente"), Buscar(db.TiposGestion, "Desembolso"),
                "Entrega de desembolso", prioridad: 10);

            // Los consecutivos quedan alineados con la data sembrada.
            ActualizarConsecutivo(db, tenantId, "PRESTAMO", 4);
            ActualizarConsecutivo(db, tenantId, "RECIBO", 6);
            ActualizarConsecutivo(db, tenantId, "CONTRATO", 4);

            db.SaveChanges();

            // Base recién sembrada: agrega rutas/visitas demo para la torre de control.
            SeedVisitasDemo(db, DemoTenantId);
        }

        private static void SeedUbicacionesCliente(PrestamosDbContext db, Guid tenantId)
        {
            var clientes = db.Clientes.IgnoreQueryFilters().Where(c => c.TenantId == tenantId).ToList();
            var cambios = false;

            foreach (var cliente in clientes)
            {
                var (lat, lng, radio) = UbicacionDemo(cliente.NombreCompleto);
                if (lat.HasValue && (cliente.Ubicacion is null || cliente.RadioGeocercaMts is null))
                {
                    cliente.Ubicacion ??= lat.ToPoint(lng);
                    cliente.RadioGeocercaMts ??= radio;
                    cambios = true;
                }
            }

            if (cambios)
                db.SaveChanges();
        }

        private static void SeedVisitasDemo(PrestamosDbContext db, Guid tenantId)
        {
            CompletarVisitasDemoObsoletas(db, tenantId);

            if (db.RutasVisita.IgnoreQueryFilters().Any(r => r.TenantId == tenantId &&
                    (r.Nombre == NombreRutaMatutina || r.Nombre == NombreRutaVespertina)))
                return;

            var hoy = DateTime.UtcNow.Date;
            var ayer = hoy.AddDays(-1);
            var ahora = DateTime.UtcNow;

            var estadoAgendaEnCurso = Buscar(db.EstadosAgenda, "EnCurso");
            var estadoAgendaRealizada = Buscar(db.EstadosAgenda, "Realizada");
            var estadoRutaEnCurso = Buscar(db.EstadosRuta, "EnCurso");
            var estadoRutaCompletada = Buscar(db.EstadosRuta, "Completada");
            var tipoVisita = Buscar(db.TiposVisita, "Cobro");

            var clientes = db.Clientes.IgnoreQueryFilters()
                .Where(c => c.TenantId == tenantId && c.Ubicacion != null)
                .ToDictionary(c => c.NombreCompleto);
            var gestionPorPrestamo = db.GestionesCobranza.IgnoreQueryFilters()
                .Where(g => g.TenantId == tenantId)
                .ToDictionary(g => g.PrestamoId);

            var noelia = clientes["Noelia Sandoval Vargas"];
            var luis = clientes["Luis Manuel Zapata Millon"];
            var mario = clientes["Mario Altamirano"];

            var prestamos = db.Prestamos.IgnoreQueryFilters().Where(p => p.TenantId == tenantId).ToList();
            var prestamoNoelia = prestamos.First(p => p.Codigo == "PRES000001");
            var prestamoLuis = prestamos.First(p => p.Codigo == "PRES000002");
            var prestamoMario = prestamos.First(p => p.Codigo == "PRES000003");

            var gestorDavid = AuthUserGuid("drodriguez").ToString();
            var gestorNoe = AuthUserGuid("nperez").ToString();

            // Punto dentro de la geocerca (a ~80 m del cliente).
            var puntoDentro = (Cliente c) => ((double?)(c.Ubicacion!.Y + 0.0006)).ToPoint((double?)(c.Ubicacion!.X - 0.0004));
            // Punto fuera de la geocerca (a ~500 m del cliente).
            var puntoFuera = (Cliente c) => ((double?)(c.Ubicacion!.Y - 0.0030)).ToPoint((double?)(c.Ubicacion!.X + 0.0040));

            // --- Rutas en curso de HOY ---
            var rutaDavidHoy = CrearRuta(db, tenantId, gestorDavid, NombreRutaMatutina, DateOnly.FromDateTime(hoy), estadoRutaEnCurso);
            CrearVisita(db, tenantId, rutaDavidHoy, gestionPorPrestamo[prestamoNoelia.Id], gestorDavid,
                hoy.AddHours(7), ahora.AddMinutes(-90), null, true, 62, null, estadoAgendaEnCurso, tipoVisita,
                puntoDentro(noelia), null);
            CrearVisita(db, tenantId, rutaDavidHoy, gestionPorPrestamo[prestamoLuis.Id], gestorDavid,
                hoy.AddHours(8), ahora.AddMinutes(-45), null, false, 470, null, estadoAgendaEnCurso, tipoVisita,
                puntoFuera(luis), null);

            var rutaNoeHoy = CrearRuta(db, tenantId, gestorNoe, NombreRutaVespertina, DateOnly.FromDateTime(hoy), estadoRutaEnCurso);
            CrearVisita(db, tenantId, rutaNoeHoy, gestionPorPrestamo[prestamoMario.Id], gestorNoe,
                hoy.AddHours(9), ahora.AddMinutes(-30), null, true, 38, null, estadoAgendaEnCurso, tipoVisita,
                puntoDentro(mario), null);

            // --- Rutas completadas de AYER (histórico) ---
            var rutaDavidAyer = CrearRuta(db, tenantId, gestorDavid, NombreRutaMatutina, DateOnly.FromDateTime(ayer), estadoRutaCompletada);
            CrearVisita(db, tenantId, rutaDavidAyer, gestionPorPrestamo[prestamoNoelia.Id], gestorDavid,
                ayer.AddHours(7), ayer.AddHours(7), ayer.AddHours(7).AddMinutes(30), true, 41, "Atendido",
                estadoAgendaRealizada, tipoVisita, puntoDentro(noelia), puntoDentro(noelia));
            CrearVisita(db, tenantId, rutaDavidAyer, gestionPorPrestamo[prestamoLuis.Id], gestorDavid,
                ayer.AddHours(8), ayer.AddHours(8), ayer.AddHours(8).AddMinutes(45), false, 430, "Pago acordado",
                estadoAgendaRealizada, tipoVisita, puntoFuera(luis), puntoFuera(luis));

            var rutaNoeAyer = CrearRuta(db, tenantId, gestorNoe, NombreRutaVespertina, DateOnly.FromDateTime(ayer), estadoRutaCompletada);
            CrearVisita(db, tenantId, rutaNoeAyer, gestionPorPrestamo[prestamoMario.Id], gestorNoe,
                ayer.AddHours(9), ayer.AddHours(9), ayer.AddHours(9).AddMinutes(25), true, 55, "Atendido",
                estadoAgendaRealizada, tipoVisita, puntoDentro(mario), puntoDentro(mario));

            db.SaveChanges();
        }

        /// <summary>
        /// Cierra visitas demo que quedaron en EnCurso y cuya hora de inicio supera
        /// el umbral, y completa sus rutas demo, para que no se acumulen como "en vivo"
        /// ni disparen alertas de visita prolongada en la torre de control en
        /// ejecuciones posteriores.
        /// </summary>
        private static void CompletarVisitasDemoObsoletas(PrestamosDbContext db, Guid tenantId)
        {
            var estadoEnCurso = Buscar(db.EstadosAgenda, "EnCurso");
            var estadoRealizada = Buscar(db.EstadosAgenda, "Realizada");
            var estadoRutaEnCurso = Buscar(db.EstadosRuta, "EnCurso");
            var estadoRutaCompletada = Buscar(db.EstadosRuta, "Completada");
            var umbral = DateTime.UtcNow.AddHours(-6);
            var cambios = false;

            var obsoletas = db.AgendasGestion.IgnoreQueryFilters()
                .Where(a => a.TenantId == tenantId && a.CreatedBy == "seed"
                    && a.EstadoAgendaId == estadoEnCurso.Id
                    && a.FechaInicio != null && a.FechaInicio < umbral)
                .ToList();

            foreach (var visita in obsoletas)
            {
                visita.EstadoAgendaId = estadoRealizada.Id;
                visita.FechaFin = visita.FechaInicio;
                visita.FechaRealizada = visita.FechaInicio;
                visita.Resultado = "Abandonada (demo)";
                visita.UpdatedAt = DateTime.UtcNow;
                visita.UpdatedBy = "seed";
                cambios = true;
            }

            var rutasEnCurso = db.RutasVisita.IgnoreQueryFilters()
                .Where(r => r.TenantId == tenantId && r.CreatedBy == "seed"
                    && r.EstadoRutaId == estadoRutaEnCurso.Id)
                .ToList();
            if (rutasEnCurso.Count > 0)
            {
                var visitasSeed = db.AgendasGestion.IgnoreQueryFilters()
                    .Where(a => a.TenantId == tenantId && a.CreatedBy == "seed")
                    .ToList();
                foreach (var ruta in rutasEnCurso)
                {
                    if (visitasSeed.Any(a => a.RutaVisitaId == ruta.Id && a.EstadoAgendaId == estadoEnCurso.Id))
                        continue;
                    ruta.EstadoRutaId = estadoRutaCompletada.Id;
                    ruta.UpdatedAt = DateTime.UtcNow;
                    ruta.UpdatedBy = "seed";
                    cambios = true;
                }
            }

            if (cambios)
                db.SaveChanges();
        }

        private static RutaVisita CrearRuta(PrestamosDbContext db, Guid tenantId, string gestorId, string nombre,
            DateOnly fecha, EstadoRuta estadoRuta)
        {
            var ruta = new RutaVisita
            {
                TenantId = tenantId,
                GestorId = gestorId,
                Nombre = nombre,
                Fecha = fecha,
                EstadoRutaId = estadoRuta.Id,
                EsRutaCobroAutomatica = true,
                CreatedBy = "seed",
            };
            db.RutasVisita.Add(ruta);
            return ruta;
        }

        private static AgendaGestion CrearVisita(PrestamosDbContext db, Guid tenantId, RutaVisita ruta,
            GestionCobranza gestion, string gestorId, DateTime fechaProgramada, DateTime? inicio, DateTime? fin,
            bool dentroGeocerca, double distanciaMts, string? resultado, EstadoAgenda estadoAgenda,
            TipoVisita tipoVisita, Point? ubicacionInicio, Point? ubicacionFin)
        {
            var visita = new AgendaGestion
            {
                TenantId = tenantId,
                GestionCobranzaId = gestion.Id,
                RutaVisitaId = ruta.Id,
                GestorId = gestorId,
                FechaProgramada = fechaProgramada,
                FechaInicio = inicio,
                FechaFin = fin,
                FechaRealizada = fin,
                TipoVisitaId = tipoVisita.Id,
                EstadoAgendaId = estadoAgenda.Id,
                UbicacionInicio = ubicacionInicio,
                UbicacionFin = ubicacionFin,
                DentroGeocerca = dentroGeocerca,
                DistanciaGeocercaMts = distanciaMts,
                Resultado = resultado,
                CreatedBy = "seed",
            };
            db.AgendasGestion.Add(visita);
            return visita;
        }

        private static (double? Lat, double? Lng, int? Radio) UbicacionDemo(string nombreCompleto) => nombreCompleto switch
        {
            "Noelia Sandoval Vargas" => (12.1396, -86.2444, 120),
            "Luis Manuel Zapata Millon" => (12.1215, -86.2297, 150),
            "Mario Altamirano" => (12.0967, -86.2101, 100),
            "Carlos Mendoza Espinoza" => (12.1321, -86.2025, 100),
            _ => (null, null, null),
        };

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
            var (lat, lng, radio) = UbicacionDemo(nombre);
            cliente.Ubicacion = lat.ToPoint(lng);
            cliente.RadioGeocercaMts = radio;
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

        private static void CrearGestionCliente(PrestamosDbContext db, Guid tenantId, Prestamo prestamo,
            Cliente cliente, GestorCobranza gestor, EstadoGestionCliente estado, TipoGestion tipoGestion,
            string notas, int prioridad)
        {
            db.GestionesCliente.Add(new GestionCliente
            {
                TenantId = tenantId,
                ClienteId = cliente.Id,
                PrestamoId = prestamo.Id,
                TipoGestionId = tipoGestion.Id,
                EstadoId = estado.Id,
                GestorId = gestor.AuthUserId,
                GestorNombre = gestor.NombreCompleto,
                FechaProgramada = prestamo.FechaDesembolso,
                FechaAsignacion = prestamo.FechaDesembolso,
                Direccion = cliente.Direccion,
                Notas = notas,
                Prioridad = prioridad,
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
