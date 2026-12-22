using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Mikaela.Prestamos.Core.Domain.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Options;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Repository;
using Mikaela.Prestamos.Core.Infrastructure.Services;

namespace Mikaela.Prestamos.Core.Infrastructure.DependencyInjection
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            string connectionString)
        {
            services.AddScoped<ITenantContext, TenantContext>();

            // La base compartida es el valor por defecto de todos los tenants.
            services.AddSingleton(new SharedDatabaseOptions(connectionString));

            // Cache de conexiones dedicadas, compartida entre requests: la llena el resolver
            // (async, en TenantMiddleware) y la lee la fabrica del DbContext.
            services.AddSingleton<TenantConnectionCache>();

            // Migrador de bases dedicadas: TenantMiddleware lo invoca una vez por tenant y
            // por proceso para aplicar migraciones pendientes tras cada despliegue.
            services.AddSingleton<ITenantDatabaseMigrator, TenantDatabaseMigrator>();

            services.AddDbContext<PrestamosDbContext>((sp, options) =>
            {
                // Esta fabrica corre cada vez que se construye el DbContext del scope, es decir
                // despues de que TenantMiddleware haya fijado el tenant y resuelto su conexion.
                var connection = connectionString;
                var tenantId = sp.GetRequiredService<ITenantContext>().TenantId;

                if (tenantId.HasValue &&
                    sp.GetRequiredService<TenantConnectionCache>().TryGet(tenantId.Value, out var dedicated) &&
                    !string.IsNullOrWhiteSpace(dedicated))
                {
                    connection = dedicated;
                }

                options.UseNpgsql(connection, npgsql =>
                {
                    npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "prestamos");
                    npgsql.UseNetTopologySuite();
                })
                .UseSnakeCaseNamingConvention();
            });

            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));
            services.AddScoped<IClienteRepository, ClienteRepository>();
            services.AddScoped<ISolicitudPrestamoRepository, SolicitudPrestamoRepository>();
            services.AddScoped<ISolicitudCreditoRepository, SolicitudCreditoRepository>();
            services.AddScoped<IConsecutivoRepository, ConsecutivoRepository>();
            services.AddScoped<IReglaNegocioClasificacionRepository, ReglaNegocioClasificacionRepository>();
            services.AddScoped<IPrestamoRepository, PrestamoRepository>();
            services.AddScoped<ICatalogoLookup, CatalogoLookup>();
            services.AddScoped<IPagoRepository, PagoRepository>();
            services.AddScoped<IGestorCobranzaRepository, GestorCobranzaRepository>();
            services.AddScoped<IRutaVisitaRepository, RutaVisitaRepository>();
            services.AddScoped<IGestionCobranzaRepository, GestionCobranzaRepository>();
            services.AddScoped<IGestionClienteRepository, GestionClienteRepository>();
            services.AddScoped<IRegistroGestionRepository, RegistroGestionRepository>();
            services.AddScoped<ICierreDiarioRepository, CierreDiarioRepository>();
            services.AddScoped<IUserSupervisionAssignmentRepository, UserSupervisionAssignmentRepository>();
            services.AddScoped<ISupervisorRepository, SupervisorRepository>();
            services.AddScoped<IContratoTemplateRepository, ContratoTemplateRepository>();

            return services;
        }

        public static IServiceCollection AddGarageFileStorage(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.Configure<GarageOptions>(configuration.GetSection("Garage"));
            services.AddScoped<IFileStorageService, GarageFileStorageService>();
            return services;
        }
    }
}
