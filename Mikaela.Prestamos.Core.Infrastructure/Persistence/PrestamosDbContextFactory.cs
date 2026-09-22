using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence
{
    public class PrestamosDbContextFactory : IDesignTimeDbContextFactory<PrestamosDbContext>
    {
        public PrestamosDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<PrestamosDbContext>();
            var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION")
                ?? "Host=localhost;Port=5433;Database=PrestamosDb;Username=postgres;Password=Dev_02060605";

            optionsBuilder.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "prestamos");
                npgsql.UseNetTopologySuite();
            })
            .UseSnakeCaseNamingConvention();

            return new PrestamosDbContext(optionsBuilder.Options, new DesignTimeTenantContext());
        }
    }

    public class DesignTimeTenantContext : ITenantContext
    {
        public Guid? TenantId => null;
        public string? TenantDomain => null;
        public void SetTenantId(Guid tenantId) { }
        public void SetTenantDomain(string tenantDomain) { }
    }
}
