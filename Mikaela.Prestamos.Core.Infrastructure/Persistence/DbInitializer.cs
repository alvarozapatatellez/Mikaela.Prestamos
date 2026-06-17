using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence
{
    public static class DbInitializer
    {
        public static void Initialize(PrestamosDbContext db)
        {
            try { db.Database.ExecuteSqlRaw("CREATE EXTENSION IF NOT EXISTS postgis"); }
            catch { }

            SeedCatalog(db.TiposDocumento, [
                new() { Nombre = "DNI", Descripcion = "Documento Nacional de Identidad" },
                new() { Nombre = "RUC", Descripcion = "Registro Único de Contribuyentes" },
                new() { Nombre = "Pasaporte", Descripcion = "Pasaporte" },
                new() { Nombre = "Cédula", Descripcion = "Cédula de Identidad" },
            ]);

            SeedCatalog(db.TiposPersona, [
                new() { Nombre = "Natural", Descripcion = "Persona Natural" },
                new() { Nombre = "Jurídica", Descripcion = "Persona Jurídica o Empresa" },
            ]);

            SeedCatalog(db.EstadosSolicitud, [
                new() { Nombre = "Borrador", Descripcion = "Solicitud en edición" },
                new() { Nombre = "EnRevisión", Descripcion = "En revisión por el comité" },
                new() { Nombre = "Aprobado", Descripcion = "Solicitud aprobada" },
                new() { Nombre = "Rechazado", Descripcion = "Solicitud rechazada" },
                new() { Nombre = "Cancelado", Descripcion = "Solicitud cancelada por el cliente" },
            ]);

            SeedCatalog(db.EstadosPrestamo, [
                new() { Nombre = "Activo", Descripcion = "Préstamo en curso" },
                new() { Nombre = "Pagado", Descripcion = "Préstamo cancelado" },
                new() { Nombre = "Mora", Descripcion = "Préstamo con cuotas vencidas" },
                new() { Nombre = "Castigado", Descripcion = "Préstamo incobrable" },
            ]);

            SeedCatalog(db.EstadosCuota, [
                new() { Nombre = "Pendiente", Descripcion = "Cuota por vencer" },
                new() { Nombre = "Pagada", Descripcion = "Cuota cancelada" },
                new() { Nombre = "Vencida", Descripcion = "Cuota con fecha vencida" },
                new() { Nombre = "Parcial", Descripcion = "Cuota con pago parcial" },
            ]);

            SeedCatalog(db.MetodosPago, [
                new() { Nombre = "Ventanilla", Descripcion = "Pago en ventanilla física" },
                new() { Nombre = "Transferencia", Descripcion = "Transferencia bancaria" },
                new() { Nombre = "Minuta", Descripcion = "Depósito por minuta" },
                new() { Nombre = "Depósito", Descripcion = "Depósito en cuenta" },
            ]);

            SeedCatalog(db.EstadosGestionCobranza, [
                new() { Nombre = "AlDía", Descripcion = "Cliente al día en sus pagos" },
                new() { Nombre = "EnMora", Descripcion = "Cliente con cuotas vencidas" },
                new() { Nombre = "Castigado", Descripcion = "Cartera castigada" },
            ]);

            SeedCatalog(db.TiposGestion, [
                new() { Nombre = "Llamada", Descripcion = "Gestión telefónica" },
                new() { Nombre = "Visita", Descripcion = "Visita domiciliaria o laboral" },
                new() { Nombre = "Correo", Descripcion = "Correo electrónico" },
                new() { Nombre = "SMS", Descripcion = "Mensaje de texto" },
                new() { Nombre = "WhatsApp", Descripcion = "Mensaje por WhatsApp" },
            ]);

            SeedCatalog(db.EstadosAgenda, [
                new() { Nombre = "Pendiente", Descripcion = "Visita programada" },
                new() { Nombre = "EnCurso", Descripcion = "Visita en curso" },
                new() { Nombre = "Realizada", Descripcion = "Visita ejecutada" },
                new() { Nombre = "Cancelada", Descripcion = "Visita cancelada" },
            ]);

            SeedCatalog(db.TiposAcceso, [
                new() { Nombre = "InicioSesión", Descripcion = "Inicio de sesión exitoso" },
                new() { Nombre = "CierreSesión", Descripcion = "Cierre de sesión" },
                new() { Nombre = "AccesoDenegado", Descripcion = "Intento de acceso denegado" },
            ]);

            SeedCatalog(db.TiposVisita, [
                new() { Nombre = "PrimeraVisita", Descripcion = "Primera visita de cobranza" },
                new() { Nombre = "Seguimiento", Descripcion = "Visita de seguimiento" },
                new() { Nombre = "Cobro", Descripcion = "Visita para cobro" },
                new() { Nombre = "Notificación", Descripcion = "Notificación de vencimiento" },
                new() { Nombre = "Verificación", Descripcion = "Verificación de domicilio" },
            ]);

            SeedCatalog(db.EstadosRuta, [
                new() { Nombre = "Programada", Descripcion = "Ruta planificada" },
                new() { Nombre = "EnCurso", Descripcion = "Ruta en ejecución" },
                new() { Nombre = "Completada", Descripcion = "Ruta finalizada" },
                new() { Nombre = "Cancelada", Descripcion = "Ruta cancelada" },
            ]);

            SeedCatalog(db.ClasificacionesCliente, [
                new() { Nombre = "Natural", Descripcion = "Persona natural" },
                new() { Nombre = "Empresa", Descripcion = "Persona jurídica o empresa" },
                new() { Nombre = "VIP", Descripcion = "Cliente VIP" },
            ]);

            SeedCatalog(db.TiposPrestamo, [
                new() { Nombre = "Personal", Descripcion = "Préstamo personal", TasaDefecto = 2.5m, PlazoMaximoMeses = 60 },
                new() { Nombre = "Hipotecario", Descripcion = "Préstamo hipotecario", TasaDefecto = 1.5m, PlazoMaximoMeses = 360 },
                new() { Nombre = "Automotriz", Descripcion = "Préstamo para vehículos", TasaDefecto = 2.0m, PlazoMaximoMeses = 84 },
                new() { Nombre = "Comercial", Descripcion = "Préstamo comercial", TasaDefecto = 3.0m, PlazoMaximoMeses = 120 },
                new() { Nombre = "ConsumoRápido", Descripcion = "Préstamo de consumo rápido", TasaDefecto = 4.0m, PlazoMaximoMeses = 12 },
            ]);

            SeedMonedas(db.Monedas);

            db.SaveChanges();
        }

        private static void SeedCatalog<T>(Microsoft.EntityFrameworkCore.DbSet<T> dbSet, T[] items) where T : CatalogoBase
        {
            foreach (var item in items)
            {
                if (!dbSet.Any(e => e.Nombre == item.Nombre))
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
