using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence
{
    public static class DbInitializer
    {
        // Debe coincidir con Merakodesoft.Auth.Controller.Api.Data.DbInitializer.PlatformOwnerTenantId
        public static readonly Guid PlatformOwnerTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        public static void Initialize(PrestamosDbContext db)
        {
            try { db.Database.ExecuteSqlRaw("CREATE EXTENSION IF NOT EXISTS postgis"); }
            catch { }

            // Globales del sistema: no tienen TenantId.
            SeedEntidadesConsecutivo(db.EntidadesConsecutivo);
            SeedMonedas(db.Monedas);

            db.SaveChanges();

            // Datos por tenant para el propietario de la plataforma.
            // Para nuevos tenants se invoca SeedTenantDefaults desde TenantMiddleware.
            SeedTenantDefaults(db, PlatformOwnerTenantId);
        }

        public static void SeedTenantDefaults(PrestamosDbContext db, Guid tenantId)
        {
            SeedCatalogsForTenant(db, tenantId);
            SeedConsecutivos(db, tenantId);
            SeedParametrosConsecutivos(db, tenantId);
            SeedReglasRenovacion(db, tenantId);
            db.SaveChanges();
        }

        private static void SeedCatalogsForTenant(PrestamosDbContext db, Guid tenantId)
        {
            SeedCatalog(db.TiposDocumento, tenantId, [
                new() { Nombre = "DNI", Descripcion = "Documento Nacional de Identidad" },
                new() { Nombre = "RUC", Descripcion = "Registro Único de Contribuyentes" },
                new() { Nombre = "Pasaporte", Descripcion = "Pasaporte" },
                new() { Nombre = "Cédula", Descripcion = "Cédula de Identidad" },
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
            ]);

            SeedCatalog(db.EstadosPrestamo, tenantId, [
                new() { Nombre = "Activo", Descripcion = "Préstamo en curso" },
                new() { Nombre = "Pagado", Descripcion = "Préstamo cancelado" },
                new() { Nombre = "Mora", Descripcion = "Préstamo con cuotas vencidas" },
                new() { Nombre = "Castigado", Descripcion = "Préstamo incobrable" },
                new() { Nombre = "Refinanciado", Descripcion = "Préstamo refinanciado por renovación" },
            ]);

            SeedCatalog(db.EstadosCuota, tenantId, [
                new() { Nombre = "Pendiente", Descripcion = "Cuota por vencer" },
                new() { Nombre = "Pagada", Descripcion = "Cuota cancelada" },
                new() { Nombre = "Vencida", Descripcion = "Cuota con fecha vencida" },
                new() { Nombre = "Parcial", Descripcion = "Cuota con pago parcial" },
            ]);

            SeedCatalog(db.MetodosPago, tenantId, [
                new() { Nombre = "Ventanilla", Descripcion = "Pago en ventanilla física" },
                new() { Nombre = "Transferencia", Descripcion = "Transferencia bancaria" },
                new() { Nombre = "Minuta", Descripcion = "Depósito por minuta" },
                new() { Nombre = "Depósito", Descripcion = "Depósito en cuenta" },
            ]);

            SeedCatalog(db.EstadosGestionCobranza, tenantId, [
                new() { Nombre = "AlDía", Descripcion = "Cliente al día en sus pagos" },
                new() { Nombre = "EnMora", Descripcion = "Cliente con cuotas vencidas" },
                new() { Nombre = "Castigado", Descripcion = "Cartera castigada" },
            ]);

            SeedCatalog(db.TiposGestion, tenantId, [
                new() { Nombre = "Llamada", Descripcion = "Gestión telefónica" },
                new() { Nombre = "Visita", Descripcion = "Visita domiciliaria o laboral" },
                new() { Nombre = "Correo", Descripcion = "Correo electrónico" },
                new() { Nombre = "SMS", Descripcion = "Mensaje de texto" },
                new() { Nombre = "WhatsApp", Descripcion = "Mensaje por WhatsApp" },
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
                new() { Nombre = "Diario", Descripcion = "Cuota diaria" },
                new() { Nombre = "Semanal", Descripcion = "Cuota semanal" },
                new() { Nombre = "Quincenal", Descripcion = "Cuota quincenal" },
                new() { Nombre = "Mensual", Descripcion = "Cuota mensual" },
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
            };

            foreach (var e in defaults)
            {
                if (!dbSet.Any(x => x.Codigo == e.Codigo))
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
                new ParametroGeneral { TenantId = tenantId, Clave = "Consecutivo.Cliente", Valor = "CLIENTE", Descripcion = "Código del consecutivo para clientes", Modulo = "Consecutivos", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Consecutivo.SolicitudCredito", Valor = "SOLICITUDCREDITO", Descripcion = "Código del consecutivo para solicitudes de crédito", Modulo = "Consecutivos", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Consecutivo.Contrato", Valor = "CONTRATO", Descripcion = "Código del consecutivo para contratos", Modulo = "Consecutivos", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Consecutivo.Prestamo", Valor = "PRESTAMO", Descripcion = "Código del consecutivo para préstamos", Modulo = "Consecutivos", CreatedBy = "seed" },
            };

            foreach (var p in parametros)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == p.Clave))
                    db.ParametrosGenerales.Add(p);
            }
        }

        private static void SeedReglasRenovacion(PrestamosDbContext db, Guid tenantId)
        {
            // Reglas globales (fallback) para renovaciones. Se aplicarán a menos que exista una regla por clasificación.
            var reglas = new[]
            {
                new ParametroGeneral { TenantId = tenantId, Clave = "Renovacion.PermitirEnMora", Valor = "false", Descripcion = "Permitir solicitar renovación estando en mora", Modulo = "Renovacion", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Renovacion.DiasMoraMaximo", Valor = "0", Descripcion = "Días máximos de mora permitidos para renovar", Modulo = "Renovacion", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Renovacion.PorcentajeMinimoPagado", Valor = "0.50", Descripcion = "Porcentaje mínimo del préstamo anterior que debe estar pagado", Modulo = "Renovacion", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Renovacion.MontoDebeCubrirSaldo", Valor = "true", Descripcion = "El monto de la renovación debe cubrir el saldo pendiente", Modulo = "Renovacion", CreatedBy = "seed" },
                new ParametroGeneral { TenantId = tenantId, Clave = "Renovacion.FactorMaximoMonto", Valor = "1.5", Descripcion = "Factor máximo del saldo pendiente para el monto de renovación", Modulo = "Renovacion", CreatedBy = "seed" },
            };

            foreach (var r in reglas)
            {
                if (!db.ParametrosGenerales.IgnoreQueryFilters().Any(x => x.TenantId == tenantId && x.Clave == r.Clave))
                    db.ParametrosGenerales.Add(r);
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
            if (!dbSet.Any(m => m.Codigo == "NIO"))
            {
                dbSet.Add(new Moneda
                {
                    Codigo = "NIO",
                    Nombre = "Córdoba Nicaragüense",
                    Simbolo = "C$",
                    EsBase = true,
                });
            }

            if (!dbSet.Any(m => m.Codigo == "USD"))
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
    }
}
