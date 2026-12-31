using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence
{
    public static class DbInitializer
    {
        // Debe coincidir con Merakodesoft.Auth.Controller.Api.Data.DbInitializer.PlatformOwnerTenantId
        public static readonly Guid PlatformOwnerTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        public static void Initialize(PrestamosDbContext db)
        {
            InitializeGlobalCatalogs(db);

            // Datos por tenant para el propietario de la plataforma.
            // Para nuevos tenants se invoca SeedTenantDefaults desde TenantMiddleware.
            SeedTenantDefaults(db, PlatformOwnerTenantId);
        }

        /// <summary>
        /// Solo los catalogos globales (sin TenantId). Es lo que necesita una BD dedicada
        /// de tenant: los catalogos del tenant llegan copiados desde la base compartida.
        /// No sembrar aqui los datos del platform owner: no pertenecen a esa base.
        /// </summary>
        public static void InitializeGlobalCatalogs(PrestamosDbContext db)
        {
            try { db.Database.ExecuteSqlRaw("CREATE EXTENSION IF NOT EXISTS postgis"); }
            catch { }

            // Globales del sistema: no tienen TenantId.
            SeedEntidadesConsecutivo(db.EntidadesConsecutivo);
            SeedMonedas(db.Monedas);

            db.SaveChanges();
        }

        public static void SeedTenantDefaults(PrestamosDbContext db, Guid tenantId)
        {
            SeedCatalogsForTenant(db, tenantId);
            SeedActividadesVisita(db, tenantId);
            SeedConsecutivos(db, tenantId);
            SeedParametrosConsecutivos(db, tenantId);
            SeedParametrosSolicitud(db, tenantId);
            SeedReglasRenovacion(db, tenantId);
            SeedReglasMora(db, tenantId);
            SeedReglasSolicitud(db, tenantId);
            SeedParametrosRutaCobro(db, tenantId);
            SeedParametrosCartera(db, tenantId);
            SeedParametrosReciboTicket(db, tenantId);
            SeedParametrosContrato(db, tenantId);
            SeedParametrosEmpresa(db, tenantId);
            SeedParametrosReportes(db, tenantId);
            SeedParametrosReglaNegocio(db, tenantId);
            SeedParametrosSistema(db, tenantId);
            SeedContratoTemplate(db, tenantId);
            MarkSystemParameters(db, tenantId);
            db.SaveChanges();
        }

        private static void SeedActividadesVisita(PrestamosDbContext db, Guid tenantId)
        {
            var existentes = db.TiposGestion.IgnoreQueryFilters()
                .Where(t => t.TenantId == tenantId)
                .ToList();

            // SeedCatalogsForTenant ya agregó tipos pendientes de persistir; sin esto
            // se duplicarían nombres dentro del mismo SaveChanges (ix_tipos_gestion_tenant_id_nombre).
            foreach (var local in db.TiposGestion.Local.Where(t => t.TenantId == tenantId))
            {
                if (existentes.All(t => t.Nombre != local.Nombre))
                    existentes.Add(local);
            }

            void Asegurar(string nombre, string descripcion, bool activaParaVisita, TipoAccionGestion? tipoAccion = null)
            {
                var item = existentes.FirstOrDefault(t => t.Nombre == nombre);
                if (item is null)
                {
                    db.TiposGestion.Add(new TipoGestion
                    {
                        TenantId = tenantId,
                        Nombre = nombre,
                        Descripcion = descripcion,
                        ActivaParaVisita = activaParaVisita,
                        TipoAccion = tipoAccion ?? TipoAccionGestion.Ninguna,
                    });
                }
                else
                {
                    if (item.ActivaParaVisita != activaParaVisita)
                        item.ActivaParaVisita = activaParaVisita;
                    if (tipoAccion.HasValue && item.TipoAccion != tipoAccion.Value)
                        item.TipoAccion = tipoAccion.Value;
                    item.UpdatedAt = DateTime.UtcNow;
                }
            }

            Asegurar("Visita", "Visita domiciliaria o laboral", true);
            Asegurar("Desembolso", "Entrega del desembolso al cliente", true, TipoAccionGestion.Desembolso);
            Asegurar("Verificación de Garantía", "Verificación del bien en garantía", true);
            Asegurar("Solicitud de Crédito", "Captación de nueva solicitud de crédito", true, TipoAccionGestion.SolicitudCredito);
            Asegurar("Georreferencia", "Actualización de la ubicación del cliente", true);

            // Tipos usados por la trazabilidad del gestor en la app móvil (fuera de visitas).
            Asegurar("Captación de Cliente", "Captación de un nuevo cliente prospecto", false);
            Asegurar("Registro de Pago", "Registro de un pago del cliente", false);
            Asegurar("Cierre Diario", "Cuadre y cierre de la jornada del gestor", false);

            Asegurar("Llamada", "Gestión telefónica", false);
            Asegurar("Correo", "Correo electrónico", false);
            Asegurar("SMS", "Mensaje de texto", false);
            Asegurar("WhatsApp", "Mensaje por WhatsApp", false);
        }

        private static void SeedCatalogsForTenant(PrestamosDbContext db, Guid tenantId)
        {
            SeedCatalog(db.TiposDocumento, tenantId, [
                new() { Nombre = "Cédula", Descripcion = "Cédula de Identidad" },
                new() { Nombre = "RUC", Descripcion = "Registro Único de Contribuyentes" },
                new() { Nombre = "Pasaporte", Descripcion = "Pasaporte" },
            ]);

            SeedCatalog(db.TiposPersona, tenantId, [
                new() { Nombre = "Natural", Descripcion = "Persona Natural" },
                new() { Nombre = "Jurídica", Descripcion = "Persona Jurídica o Empresa" },
            ]);

            SeedCatalog(db.EstadosSolicitud, tenantId, [
                new() { Nombre = "Borrador", Descripcion = "Solicitud en edición" },
                new() { Nombre = "EnRevisión", Descripcion = "En revisión por el comité" },
                new() { Nombre = "Aprobado", Descripcion = "Solicitud aprobada" },
                new() { Nombre = "Rechazado", Descripcion = "Solicitud rechazada" },
                new() { Nombre = "Cancelado", Descripcion = "Solicitud cancelada por el cliente" },
                new() { Nombre = "Vencida", Descripcion = "Solicitud vencida por no ser atendida a tiempo" },
            ]);

            SeedCatalog(db.EstadosPrestamo, tenantId, [
                new() { Nombre = "Activo", Descripcion = "Préstamo en curso" },
                new() { Nombre = "Pagado", Descripcion = "Préstamo cancelado" },
                new() { Nombre = "Mora", Descripcion = "Préstamo con cuotas vencidas" },
                new() { Nombre = "Castigado", Descripcion = "Préstamo incobrable" },
                new() { Nombre = "Refinanciado", Descripcion = "Préstamo refinanciado por renovación" },
                new() { Nombre = "Cancelado", Descripcion = "Préstamo cancelado antes del desembolso" },
            ]);

            SeedCatalog(db.EstadosCuota, tenantId, [
                new() { Nombre = "Pendiente", Descripcion = "Cuota por vencer" },
                new() { Nombre = "Pagada", Descripcion = "Cuota cancelada" },
                new() { Nombre = "Vencida", Descripcion = "Cuota con fecha vencida" },
                new() { Nombre = "Parcial", Descripcion = "Cuota con pago parcial" },
            ]);

            SeedCatalog(db.MetodosPago, tenantId, [
                new() { Nombre = "Efectivo", Descripcion = "Pago en efectivo" },
                new() { Nombre = "Ventanilla", Descripcion = "Pago en ventanilla física" },
                new() { Nombre = "Transferencia", Descripcion = "Transferencia bancaria" },
                new() { Nombre = "Minuta", Descripcion = "Depósito por minuta" },
                new() { Nombre = "Depósito", Descripcion = "Depósito en cuenta" },
                new() { Nombre = "Refinanciamiento", Descripcion = "Liquidación automática del préstamo anterior al desembolsar una renovación" },
            ]);

            SeedCatalog(db.EstadosGestionCobranza, tenantId, [
                new() { Nombre = "PendienteDesembolso", Descripcion = "Solicitud aprobada, gestor debe entregar el desembolso" },
                new() { Nombre = "AlDía", Descripcion = "Desembolso entregado, cliente al día en sus pagos" },
                new() { Nombre = "EnMora", Descripcion = "Cliente con cuotas vencidas" },
                new() { Nombre = "Refinanciado", Descripcion = "Préstamo refinanciado, la deuda se trasladó a un nuevo préstamo" },
                new() { Nombre = "Cancelado", Descripcion = "Gestión cancelada antes del desembolso" },
                new() { Nombre = "Castigado", Descripcion = "Cartera castigada" },
            ]);

            SeedCatalog(db.EstadosGestionCliente, tenantId, [
                new() { Nombre = "Pendiente", Descripcion = "Gestión programada, sin ejecutar" },
                new() { Nombre = "EnCurso", Descripcion = "Gestión en ejecución" },
                new() { Nombre = "Atendida", Descripcion = "Gestión ejecutada" },
                new() { Nombre = "Cancelada", Descripcion = "Gestión cancelada" },
            ]);

            SeedCatalog(db.TiposGestion, tenantId, [
                new() { Nombre = "Llamada", Descripcion = "Gestión telefónica" },
                new() { Nombre = "Visita", Descripcion = "Visita domiciliaria o laboral" },
                new() { Nombre = "Correo", Descripcion = "Correo electrónico" },
                new() { Nombre = "SMS", Descripcion = "Mensaje de texto" },
                new() { Nombre = "WhatsApp", Descripcion = "Mensaje por WhatsApp" },
                new() { Nombre = "Desembolso", Descripcion = "Entrega del desembolso al cliente" },
            ]);

            SeedCatalog(db.EstadosAgenda, tenantId, [
                new() { Nombre = "Pendiente", Descripcion = "Visita programada" },
                new() { Nombre = "EnCurso", Descripcion = "Visita en curso" },
                new() { Nombre = "Realizada", Descripcion = "Visita ejecutada" },
                new() { Nombre = "Cancelada", Descripcion = "Visita cancelada" },
            ]);

            SeedCatalog(db.TiposAcceso, tenantId, [
                new() { Nombre = "InicioSesión", Descripcion = "Inicio de sesión exitoso" },
                new() { Nombre = "CierreSesión", Descripcion = "Cierre de sesión" },
                new() { Nombre = "AccesoDenegado", Descripcion = "Intento de acceso denegado" },
            ]);

            SeedCatalog(db.TiposVisita, tenantId, [
                new() { Nombre = "PrimeraVisita", Descripcion = "Primera visita de cobranza" },
                new() { Nombre = "Seguimiento", Descripcion = "Visita de seguimiento" },
                new() { Nombre = "Cobro", Descripcion = "Visita para cobro" },
                new() { Nombre = "Notificación", Descripcion = "Notificación de vencimiento" },
                new() { Nombre = "Verificación", Descripcion = "Verificación de domicilio" },
            ]);

            SeedCatalog(db.EstadosRuta, tenantId, [
                new() { Nombre = "Programada", Descripcion = "Ruta planificada" },
                new() { Nombre = "EnCurso", Descripcion = "Ruta en ejecución" },
                new() { Nombre = "Completada", Descripcion = "Ruta finalizada" },
                new() { Nombre = "Cancelada", Descripcion = "Ruta cancelada" },
            ]);

            SeedCatalog(db.TiposCuota, tenantId, [
                new() { Nombre = "Diario", Descripcion = "Cuota diaria", DiasPeriodo = 1, PeriodosPorAnio = 365 },
                new() { Nombre = "Semanal", Descripcion = "Cuota semanal", DiasPeriodo = 7, PeriodosPorAnio = 52 },
                new() { Nombre = "Quincenal", Descripcion = "Cuota quincenal", DiasPeriodo = 15, PeriodosPorAnio = 26 },
                new() { Nombre = "Mensual", Descripcion = "Cuota mensual", DiasPeriodo = 30, PeriodosPorAnio = 12 },
                new() { Nombre = "Manual", Descripcion = "Intervalo personalizado en días", DiasPeriodo = 30, PeriodosPorAnio = 12 },
                new() { Nombre = "Días Específicos", Descripcion = "Días específicos del mes", DiasPeriodo = 30, PeriodosPorAnio = 12 },
            ]);

            SeedCatalog(db.ClasificacionesCliente, tenantId, [
                new() { Nombre = "Natural", Descripcion = "Persona natural" },
                new() { Nombre = "Empresa", Descripcion = "Persona jurídica o empresa" },
                new() { Nombre = "VIP", Descripcion = "Cliente VIP" },
            ]);

            SeedCatalog(db.TiposPrestamo, tenantId, [
                new() { Nombre = "Personal", Descripcion = "Préstamo personal", TasaDefecto = 2.5m, PlazoMaximoMeses = 60 },
                new() { Nombre = "Hipotecario", Descripcion = "Préstamo hipotecario", TasaDefecto = 1.5m, PlazoMaximoMeses = 360 },
                new() { Nombre = "Automotriz", Descripcion = "Préstamo para vehículos", TasaDefecto = 2.0m, PlazoMaximoMeses = 84 },
                new() { Nombre = "Comercial", Descripcion = "Préstamo comercial", TasaDefecto = 3.0m, PlazoMaximoMeses = 120 },
                new() { Nombre = "ConsumoRápido", Descripcion = "Préstamo de consumo rápido", TasaDefecto = 4.0m, PlazoMaximoMeses = 12 },
            ]);
        }

        private static void SeedEntidadesConsecutivo(DbSet<EntidadConsecutivo> dbSet)
        {
            var defaults = new[]
            {
                new EntidadConsecutivo { Codigo = "Cliente", Nombre = "Clientes", Descripcion = "Consecutivo para códigos de cliente", Orden = 1 },
                new EntidadConsecutivo { Codigo = "SolicitudCredito", Nombre = "Solicitudes de Crédito", Descripcion = "Consecutivo para solicitudes de crédito", Orden = 2 },
                new EntidadConsecutivo { Codigo = "Contrato", Nombre = "Contratos", Descripcion = "Consecutivo para contratos", Orden = 3 },
                new EntidadConsecutivo { Codigo = "Prestamo", Nombre = "Préstamos", Descripcion = "Consecutivo para préstamos", Orden = 4 },
                new EntidadConsecutivo { Codigo = "Recibo", Nombre = "Recibos de Pago", Descripcion = "Consecutivo para recibos de pago", Orden = 5 },
            };

            foreach (var e in defaults)
            {
                if (!dbSet.IgnoreQueryFilters().Any(x => x.Codigo == e.Codigo))
                    dbSet.Add(e);
            }
        }

        private static void SeedConsecutivos(PrestamosDbContext db, Guid tenantId)
        {
            var defaults = new[]
            {
                new Consecutivo { TenantId = tenantId, Codigo = "CLIENTE", Entidad = "Cliente", Prefijo = "CL", Longitud = 6, ValorActual = 0, CreatedBy = "seed" },
                new Consecutivo { TenantId = tenantId, Codigo = "SOLICITUDCREDITO", Entidad = "SolicitudCredito", Prefijo = "SOL", Longitud = 6, ValorActual = 0, CreatedBy = "seed" },
                new Consecutivo { TenantId = tenantId, Codigo = "CONTRATO", Entidad = "Contrato", Prefijo = "CONT", Longitud = 6, ValorActual = 0, CreatedBy = "seed" },
                new Consecutivo { TenantId = tenantId, Codigo = "PRESTAMO", Entidad = "Prestamo", Prefijo = "PRES", Longitud = 6, ValorActual = 0, CreatedBy = "seed" },
                new Consecutivo { TenantId = tenantId, Codigo = "RECIBO", Entidad = "Recibo", Prefijo = "R", Longitud = 6, ValorActual = 0, CreatedBy = "seed" },
            };

            foreach (var c in defaults)
            {
                if (!db.Consecutivos.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Codigo == c.Codigo))
                    db.Consecutivos.Add(c);
            }
        }

        private static void SeedParametrosConsecutivos(PrestamosDbContext db, Guid tenantId)
        {
            var parametros = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "Consecutivo.Cliente", Valor = "CLIENTE", Descripcion = "Código del consecutivo para clientes", Modulo = "Consecutivos", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Consecutivo.SolicitudCredito", Valor = "SOLICITUDCREDITO", Descripcion = "Código del consecutivo para solicitudes de crédito", Modulo = "Consecutivos", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Consecutivo.Contrato", Valor = "CONTRATO", Descripcion = "Código del consecutivo para contratos", Modulo = "Consecutivos", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Consecutivo.Prestamo", Valor = "PRESTAMO", Descripcion = "Código del consecutivo para préstamos", Modulo = "Consecutivos", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Consecutivo.Recibo", Valor = "RECIBO", Descripcion = "Código del consecutivo para recibos de pago", Modulo = "Consecutivos", EsSistema = true, CreatedBy = "seed" },
            };

            foreach (var p in parametros)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == p.Clave))
                    db.ParametrosGenerales.Add(p);
            }
        }

        private static void SeedParametrosSolicitud(PrestamosDbContext db, Guid tenantId)
        {
            var parametros = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "Solicitud.MontoMaximo", Valor = "50000", Descripcion = "Monto máximo de solicitud para nuevos clientes", Modulo = "Solicitud", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Solicitud.MontoMinimo", Valor = "100", Descripcion = "Monto mínimo de solicitud", Modulo = "Solicitud", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Solicitud.DiasVencimiento", Valor = "7", Descripcion = "Días antes de vencer la solicitud si no se atiende (default global)", Modulo = "Solicitud", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Solicitud.GarantiaObligatoria", Valor = "true", Descripcion = "Indica si es obligatorio registrar al menos una garantía en la solicitud de crédito (true/false)", Modulo = "Solicitud", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Solicitud.GarantiasMinimas", Valor = "1", Descripcion = "Cantidad mínima de garantías que debe registrar el gestor para guardar la solicitud", Modulo = "Solicitud", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Solicitud.CedulaObligatoria", Valor = "true", Descripcion = "Indica si es obligatorio adjuntar fotos de la cédula (frontal y posterior) en la solicitud de crédito (true/false)", Modulo = "Solicitud", CreatedBy = "seed" },
            };

            foreach (var p in parametros)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == p.Clave))
                    db.ParametrosGenerales.Add(p);
            }
        }

        private static void SeedParametrosSistema(PrestamosDbContext db, Guid tenantId)
        {
            var parametros = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "Sistema.ZonaHoraria", Valor = "America/Managua", Descripcion = "Zona horaria (IANA) del negocio para métricas de dashboard como 'Pagos del Mes'", Modulo = "Sistema", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Sistema.GpsObligatorio", Valor = "false", Descripcion = "Si es true, la app móvil (APK) exige la ubicación GPS del solicitante al crear la solicitud (se puede digitar a mano si el GPS no da posición). La web nunca la exige", Modulo = "Sistema", CreatedBy = "seed" },
            };

            foreach (var p in parametros)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == p.Clave))
                    db.ParametrosGenerales.Add(p);
            }

            // Migración de valor sembrado: el negocio es de Nicaragua, la zona por defecto
            // era Costa Rica y se corrige solo si nadie la cambió a mano.
            var zonaExistente = db.ParametrosGenerales.IgnoreQueryFilters()
                .FirstOrDefault(x => x.TenantId == tenantId && x.Clave == "Sistema.ZonaHoraria");
            if (zonaExistente is not null && zonaExistente.Valor == "America/Costa_Rica")
                zonaExistente.Valor = "America/Managua";
        }

        private static void SeedReglasSolicitud(PrestamosDbContext db, Guid tenantId)
        {
            var globalTasas = new ParametroGeneral { TenantId = tenantId, Clave = "Solicitud.TasasDisponibles", Valor = "[\"18.00\",\"21.00\",\"24.00\"]", Descripcion = "Tasas de interés disponibles por defecto (JSON array). Con modelo informal son % total del préstamo; con modelo sistema, % anual o por periodo según Cartera.TipoTasa", Modulo = "Solicitud", CreatedBy = "seed" };
            if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == globalTasas.Clave))
                db.ParametrosGenerales.Add(globalTasas);

            var clasificaciones = ObtenerClasificaciones(db, tenantId);
            foreach (var clasificacion in clasificaciones)
            {
                SeedReglaSiNoExiste(db, tenantId, clasificacion.Id, "Solicitud", "MontoMaximo", "50000", "Monto máximo de solicitud permitido");
                SeedReglaSiNoExiste(db, tenantId, clasificacion.Id, "Solicitud", "MontoMinimo", "100", "Monto mínimo de solicitud permitido");
                SeedReglaSiNoExiste(db, tenantId, clasificacion.Id, "Solicitud", "DiasVencimiento", "7", "Días antes de vencer la solicitud si no se atiende");
                SeedReglaSiNoExiste(db, tenantId, clasificacion.Id, "Solicitud", "TasasDisponibles", "[\"18.00\",\"21.00\",\"24.00\"]", "Tasas de interés anual que el gestor puede seleccionar");
            }
        }

        private static void SeedReglasRenovacion(PrestamosDbContext db, Guid tenantId)
        {
            // Reglas globales (fallback) para renovaciones.
            var reglasGlobales = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "Renovacion.PermitirEnMora", Valor = "false", Descripcion = "Permitir solicitar renovación estando en mora", Modulo = "Renovacion", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Renovacion.DiasMoraMaximo", Valor = "0", Descripcion = "Días máximos de mora permitidos para renovar", Modulo = "Renovacion", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Renovacion.PorcentajeMinimoPagado", Valor = "0.50", Descripcion = "Porcentaje mínimo del préstamo anterior que debe estar pagado", Modulo = "Renovacion", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Renovacion.MontoDebeCubrirSaldo", Valor = "true", Descripcion = "El monto de la renovación debe cubrir el saldo pendiente", Modulo = "Renovacion", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Renovacion.FactorMaximoMonto", Valor = "1.5", Descripcion = "Factor máximo del saldo pendiente para el monto de renovación", Modulo = "Renovacion", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Renovacion.CierreAnterior", Valor = "SinCierre", Descripcion = "Acción sobre el préstamo anterior al desembolsar una renovación: PagoEnDesembolso liquida su saldo con un pago automático; SinCierre deja el saldo como está", Modulo = "Renovacion", CreatedBy = "seed" },
            };

            foreach (var r in reglasGlobales)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == r.Clave))
                    db.ParametrosGenerales.Add(r);
            }

            // Reglas por clasificación de cliente. Tienen prioridad sobre las globales.
            // Por defecto heredan el valor global; el administrador puede personalizarlas por segmento.
            var clasificaciones = ObtenerClasificaciones(db, tenantId);
            foreach (var clasificacion in clasificaciones)
            {
                SeedReglaSiNoExiste(db, tenantId, clasificacion.Id, "Renovacion", "PermitirEnMora", "false", "Permitir solicitar renovación estando en mora");
                SeedReglaSiNoExiste(db, tenantId, clasificacion.Id, "Renovacion", "DiasMoraMaximo", "0", "Días máximos de mora permitidos para renovar");
                SeedReglaSiNoExiste(db, tenantId, clasificacion.Id, "Renovacion", "PorcentajeMinimoPagado", "0.50", "Porcentaje mínimo del préstamo anterior que debe estar pagado");
                SeedReglaSiNoExiste(db, tenantId, clasificacion.Id, "Renovacion", "MontoDebeCubrirSaldo", "true", "El monto de la renovación debe cubrir el saldo pendiente");
                SeedReglaSiNoExiste(db, tenantId, clasificacion.Id, "Renovacion", "FactorMaximoMonto", "1.5", "Factor máximo del saldo pendiente para el monto de renovación");
                SeedReglaSiNoExiste(db, tenantId, clasificacion.Id, "Renovacion", "CierreAnterior", "SinCierre", "Acción sobre el préstamo anterior al desembolsar una renovación: PagoEnDesembolso o SinCierre");
            }
        }

        private static void SeedReglasMora(PrestamosDbContext db, Guid tenantId)
        {
            // Reglas globales (fallback) para mora.
            var reglasGlobales = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "Prestamo.TasaMoraDefault", Valor = "2.0", Descripcion = "Tasa moratoria mensual por defecto (%)", Modulo = "Prestamo", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Prestamo.DiasGraciaMora", Valor = "3", Descripcion = "Días de gracia antes de marcar cuota vencida como mora", Modulo = "Prestamo", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Mora.IntervaloMinutos", Valor = "5", Descripcion = "Intervalo en minutos para la verificación de mora y generación de notificaciones", Modulo = "Mora", CreatedBy = "seed" },
            };

            foreach (var r in reglasGlobales)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == r.Clave))
                    db.ParametrosGenerales.Add(r);
            }

            // Reglas por clasificación de cliente. Tienen prioridad sobre las globales.
            var clasificaciones = ObtenerClasificaciones(db, tenantId);
            foreach (var clasificacion in clasificaciones)
            {
                SeedReglaSiNoExiste(db, tenantId, clasificacion.Id, "Prestamo", "TasaMoraDefault", "2.0", "Tasa moratoria mensual por defecto (%)");
                SeedReglaSiNoExiste(db, tenantId, clasificacion.Id, "Prestamo", "DiasGraciaMora", "3", "Días de gracia antes de marcar cuota vencida como mora");
            }
        }

        private static void SeedParametrosRutaCobro(PrestamosDbContext db, Guid tenantId)
        {
            var parametros = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "RutaCobro.RadioGeocercaMts", Valor = "100", Descripcion = "Radio de geocerca por defecto (metros) para validar visitas de cobro", Modulo = "RutaCobro", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "RutaCobro.TiempoMinimoVisitaMinutos", Valor = "3", Descripcion = "Duración mínima (minutos) para considerar una visita efectiva", Modulo = "RutaCobro", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "RutaCobro.ResultadosVisita", Valor = "[\"Atendido\",\"No atendido\",\"Pago acordado\",\"Dirección errónea\"]", Descripcion = "Resultados posibles al completar una visita de cobro (JSON array)", Modulo = "RutaCobro", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "RutaCobro.HoraGeneracion", Valor = "01:00", Descripcion = "Hora diaria (madrugada) en que se generan automáticamente las rutas de cobro para el mismo día", Modulo = "RutaCobro", CreatedBy = "seed" },
            };

            foreach (var p in parametros)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == p.Clave))
                    db.ParametrosGenerales.Add(p);
            }

            // Migración del valor por defecto anterior: las rutas ya no se generan para el día siguiente,
            // sino para el mismo día en la madrugada (01:00).
            var horaExistente = db.ParametrosGenerales.IgnoreQueryFilters()
                .FirstOrDefault(x => x.TenantId == tenantId && x.Clave == "RutaCobro.HoraGeneracion");
            if (horaExistente is not null && horaExistente.Valor == "22:00")
                horaExistente.Valor = "01:00";
        }

        private static void SeedParametrosCartera(PrestamosDbContext db, Guid tenantId)
        {
            var parametros = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "Cartera.ModeloAmortizacion", Valor = "informal", Descripcion = "Modelo de cálculo de préstamos: informal (interés fijo sobre el monto total; equivale a Flat fijo con tasa flat) o sistema (plan por método y tipo de tasa)", Modulo = "Cartera", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Cartera.MetodoInteres", Valor = "4", Descripcion = "Método de interés (modelo sistema): 1=Francés, 2=Alemán, 3=Americano, 4=Flat fijo (interés sobre monto total), 5=Solo Interés. Con modelo informal se usa 4 sin importar este valor", Modulo = "Cartera", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Cartera.TipoTasa", Valor = "2", Descripcion = "Tipo de tasa (modelo sistema): 1=Anual (se divide por periodos), 2=Flat (% total del préstamo), 3=Periódica (% por periodo). Con modelo informal se usa 2 sin importar este valor", Modulo = "Cartera", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Cartera.DiasNoCobro", Valor = "[]", Descripcion = "Días de la semana que no se cobra al generar el plan de pago (JSON de números: 0=Domingo, 1=Lunes, ..., 6=Sábado; ej: [0,6] excluye domingo y sábado; también se acepta 7 como domingo). Vacío no excluye ningún día. Un préstamo con su propio valor configurado usa el suyo y no este", Modulo = "Cartera", CreatedBy = "seed" },
            };

            foreach (var p in parametros)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == p.Clave))
                    db.ParametrosGenerales.Add(p);
            }

            // Migración de valores sembrados: el modelo de negocio es el del prestamista
            // informal (flat fijo + tasa flat). Solo se corrigen los valores antiguos del
            // seed, nunca un valor que el administrador haya cambiado a mano. A la vez se
            // refrescan las descripciones de los parámetros sembrados, porque el seed no
            // vuelve a correr sobre filas existentes.
            var carteraExistentes = db.ParametrosGenerales.IgnoreQueryFilters()
                .Where(x => x.TenantId == tenantId && x.CreatedBy == "seed" && (
                    x.Clave == "Cartera.ModeloAmortizacion" || x.Clave == "Cartera.MetodoInteres" || x.Clave == "Cartera.TipoTasa" || x.Clave == "Cartera.DiasNoCobro"))
                .ToList();

            foreach (var existente in carteraExistentes)
            {
                var sembrado = parametros.First(p => p.Clave == existente.Clave);
                existente.Descripcion = sembrado.Descripcion;

                if (existente.Clave == "Cartera.MetodoInteres" && existente.Valor == "1")
                    existente.Valor = "4";
                if (existente.Clave == "Cartera.TipoTasa" && existente.Valor == "1")
                    existente.Valor = "2";
            }
        }

        private static void SeedParametrosReportes(PrestamosDbContext db, Guid tenantId)
        {
            var parametros = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "Reporte.VencimientoRangoDias", Valor = "7,15,30,90", Descripcion = "Rangos (en días) del reporte de vencimiento de cartera por clientes separados por coma. Ej: 7,15,30,90 genera Al día, 1-7, 8-15, 16-30, 31-90 y +90", Modulo = "Reportes", CreatedBy = "seed" },
            };

            foreach (var p in parametros)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == p.Clave))
                    db.ParametrosGenerales.Add(p);
            }
        }

        private static void SeedParametrosReciboTicket(PrestamosDbContext db, Guid tenantId)
        {
            var parametros = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "ReciboTicket.EmpresaNombre", Valor = "Alinstante", Descripcion = "Nombre de la empresa en el encabezado del ticket de recibo. Preferido: Empresa.Nombre (identidad general de la empresa)", Modulo = "ReciboTicket", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReciboTicket.EmpresaTelefono", Valor = "8255-4318", Descripcion = "Teléfono de la empresa que se imprime en el encabezado del ticket de recibo de pago", Modulo = "ReciboTicket", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReciboTicket.ConceptoAbono", Valor = "Abono de crédito", Descripcion = "Concepto por defecto en el ticket cuando el pago es un abono", Modulo = "ReciboTicket", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReciboTicket.ConceptoCancelacion", Valor = "Cancelación total", Descripcion = "Concepto en el ticket cuando el pago cancela el saldo completo del préstamo", Modulo = "ReciboTicket", CreatedBy = "seed" },
            };

            foreach (var p in parametros)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == p.Clave))
                    db.ParametrosGenerales.Add(p);
            }
        }

        /// <summary>Identidad de la empresa: datos generales no ligados a un módulo.</summary>
        private static void SeedParametrosEmpresa(PrestamosDbContext db, Guid tenantId)
        {
            var parametros = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "Empresa.Nombre", Valor = "Alinstante", Descripcion = "Nombre de la empresa (identidad del negocio): se usa en documentos como recibos y contratos. Preferido sobre ReciboTicket.EmpresaNombre", Modulo = "Empresa", CreatedBy = "seed" },
            };

            foreach (var p in parametros)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == p.Clave))
                    db.ParametrosGenerales.Add(p);
            }
        }

        private static void SeedParametrosContrato(PrestamosDbContext db, Guid tenantId)
        {
            // Valores que antes estaban quemados en ContratoInfoHelper: cada empresa los
            // ajusta en Parámetros Generales, módulo Contrato.
            var parametros = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "Contrato.EmpresaSlogan", Valor = "Soluciones Financieras", Descripcion = "Slogan de la empresa en el contrato", Modulo = "Contrato", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Contrato.AcreedorRepresentante", Valor = "Representante Legal AL INSTANTE", Descripcion = "Nombre del representante legal del acreedor en el contrato", Modulo = "Contrato", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Contrato.AcreedorCedula", Valor = "000-000000-0000X", Descripcion = "Cédula del representante legal del acreedor en el contrato", Modulo = "Contrato", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Contrato.AcreedorDomicilio", Valor = "Chinandega, Nicaragua", Descripcion = "Domicilio del acreedor en el contrato", Modulo = "Contrato", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Contrato.ClienteEstadoCivilDefault", Valor = "Soltero", Descripcion = "Estado civil por defecto del cliente en el contrato cuando la solicitud no lo indica", Modulo = "Contrato", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Contrato.ClienteProfesionDefault", Valor = "Comerciante", Descripcion = "Profesión u oficio por defecto del cliente en el contrato cuando la solicitud no la indica", Modulo = "Contrato", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Contrato.Ciudad", Valor = "Chinandega", Descripcion = "Ciudad del contrato (lugar de firma)", Modulo = "Contrato", CreatedBy = "seed" },
            };

            foreach (var p in parametros)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == p.Clave))
                    db.ParametrosGenerales.Add(p);
            }
        }

        private static void SeedParametrosReglaNegocio(PrestamosDbContext db, Guid tenantId)
        {
            // Categorías disponibles para reglas de negocio.
            var parametros = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Categorias", Valor = "[\"Solicitud\",\"Renovacion\",\"Prestamo\"]", Descripcion = "Categorías válidas para reglas de negocio por clasificación", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },

                // Claves por categoría.
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Claves.Solicitud", Valor = "[\"MontoMaximo\",\"MontoMinimo\",\"DiasVencimiento\",\"TasasDisponibles\"]", Descripcion = "Claves válidas para categoría Solicitud", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Claves.Renovacion", Valor = "[\"PorcentajeMinimoPagado\",\"PermitirEnMora\",\"DiasMoraMaximo\",\"MontoDebeCubrirSaldo\",\"FactorMaximoMonto\",\"CierreAnterior\"]", Descripcion = "Claves válidas para categoría Renovación", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Claves.Prestamo", Valor = "[\"TasaMoraDefault\",\"DiasGraciaMora\"]", Descripcion = "Claves válidas para categoría Préstamo", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },

                // Descripciones de cada clave (para mostrar help text en UI).
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Descripciones.MontoMaximo", Valor = "Monto máximo de solicitud permitido", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Descripciones.MontoMinimo", Valor = "Monto mínimo de solicitud permitido", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Descripciones.DiasVencimiento", Valor = "Días antes de vencer la solicitud si no se atiende", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Descripciones.TasasDisponibles", Valor = "Tasas de interés anual que el gestor puede seleccionar (JSON array)", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Descripciones.PorcentajeMinimoPagado", Valor = "Porcentaje mínimo del préstamo anterior que debe estar pagado", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Descripciones.PermitirEnMora", Valor = "Permitir solicitar renovación estando en mora (true/false)", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Descripciones.DiasMoraMaximo", Valor = "Días máximos de mora permitidos para renovar", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Descripciones.MontoDebeCubrirSaldo", Valor = "El monto de la renovación debe cubrir el saldo pendiente (true/false)", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Descripciones.FactorMaximoMonto", Valor = "Factor máximo del saldo pendiente para el monto de renovación", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Descripciones.CierreAnterior", Valor = "Acción sobre el préstamo anterior al desembolsar una renovación (PagoEnDesembolso liquida el saldo con un pago automático; SinCierre lo deja como está)", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Descripciones.TasaMoraDefault", Valor = "Tasa moratoria mensual por defecto (%)", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "ReglaNegocio.Descripciones.DiasGraciaMora", Valor = "Días de gracia antes de marcar cuota vencida como mora", Modulo = "ReglaNegocio", EsSistema = true, CreatedBy = "seed" },
            };

            foreach (var p in parametros)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == p.Clave))
                    db.ParametrosGenerales.Add(p);
            }
        }

        private static List<ClasificacionCliente> ObtenerClasificaciones(PrestamosDbContext db, Guid tenantId)
        {
            var locales = db.ClasificacionesCliente.Local.Where(c => c.TenantId == tenantId).ToList();
            if (locales.Count != 0) return locales;

            return db.ClasificacionesCliente.IgnoreQueryFilters().Where(c => c.TenantId == tenantId).ToList();
        }

        private static void SeedReglaSiNoExiste(PrestamosDbContext db, Guid tenantId, Guid clasificacionId, string categoria, string clave, string valor, string descripcion)
        {
            if (!db.ReglasNegocioClasificacion.IgnoreQueryFilters().Any(r =>
                r.TenantId == tenantId &&
                r.ClasificacionId == clasificacionId &&
                r.Categoria == categoria &&
                r.Clave == clave))
            {
                db.ReglasNegocioClasificacion.Add(new ReglaNegocioClasificacion
                {
                    TenantId = tenantId,
                    ClasificacionId = clasificacionId,
                    Categoria = categoria,
                    Clave = clave,
                    Valor = valor,
                    Descripcion = descripcion,
                    CreatedBy = "seed",
                });
            }
        }

        private static void SeedCatalog<T>(DbSet<T> dbSet, Guid tenantId, T[] items) where T : CatalogoBase
        {
            foreach (var item in items)
            {
                item.TenantId = tenantId;
                if (!dbSet.IgnoreQueryFilters().Any(e => e.TenantId == tenantId && e.Nombre == item.Nombre))
                {
                    dbSet.Add(item);
                }
            }
        }

        private static void SeedMonedas(DbSet<Moneda> dbSet)
        {
            if (!dbSet.IgnoreQueryFilters().Any(m => m.Codigo == "NIO"))
            {
                dbSet.Add(new Moneda
                {
                    Codigo = "NIO",
                    Nombre = "Córdoba Nicaragüense",
                    Simbolo = "C$",
                    EsBase = true,
                });
            }

            if (!dbSet.IgnoreQueryFilters().Any(m => m.Codigo == "USD"))
            {
                dbSet.Add(new Moneda
                {
                    Codigo = "USD",
                    Nombre = "Dólar Estadounidense",
                    Simbolo = "$",
                    EsBase = false,
                });
            }
        }

        private static readonly string[] SystemPrefixes =
        [
            "Consecutivo.", "ReglaNegocio."
        ];

        private static void SeedContratoTemplate(PrestamosDbContext db, Guid tenantId)
        {
            bool YaTieneTipo(string tipo) => db.ContratoTemplates.IgnoreQueryFilters()
                .Any(x => x.TenantId == tenantId && x.TipoContrato == tipo);

            if (!YaTieneTipo("Personal"))
            {
                db.ContratoTemplates.Add(new ContratoTemplate
                {
                    TenantId = tenantId,
                    Nombre = "Contrato de Préstamo Personal",
                    Descripcion = "Plantilla predeterminada para préstamos personales con garantía mobiliaria",
                    TipoContrato = "Personal",
                    TipoPlantilla = "Contrato",
                    ModuloAplicacion = "Prestamos",
                    ContenidoPlantilla = DefaultContractTemplate.Html,
                    EstaActiva = true,
                    Orden = 1,
                    CreatedBy = "seed"
                });
            }

            if (!YaTieneTipo("Recibo"))
            {
                db.ContratoTemplates.Add(new ContratoTemplate
                {
                    TenantId = tenantId,
                    Nombre = "Recibo de Pago",
                    Descripcion = "Plantilla predeterminada para recibos de pago",
                    TipoContrato = "Recibo",
                    TipoPlantilla = "Recibo",
                    ModuloAplicacion = "Prestamos",
                    ContenidoPlantilla = DefaultReciboTemplate.Html,
                    EstaActiva = true,
                    Orden = 2,
                    CreatedBy = "seed"
                });
            }
        }

        private static void MarkSystemParameters(PrestamosDbContext db, Guid tenantId)
        {
            var allParams = db.ParametrosGenerales.IgnoreQueryFilters()
                .Where(p => p.TenantId == tenantId)
                .ToList();

            foreach (var p in allParams)
            {
                var shouldBeSystem = SystemPrefixes.Any(prefix => p.Clave.StartsWith(prefix));
                if (p.EsSistema != shouldBeSystem)
                    p.EsSistema = shouldBeSystem;
            }
        }
    }
}
