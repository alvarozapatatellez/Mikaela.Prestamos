using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data.Entities;

namespace Mikaela.Prestamos.UI.Data
{
    public class LocalDbContext : DbContext
    {
        public DbSet<ClienteLocal> Clientes { get; set; }
        public DbSet<GestorLocal> Gestores { get; set; }
        public DbSet<ConfigLocal> Configs { get; set; }
        public DbSet<PermisoLocal> Permisos { get; set; }

        private readonly string _dbPath;

        public LocalDbContext()
        {
            _dbPath = Path.Combine(FileSystem.AppDataDirectory, "prestamos_local.db");
        }

        public LocalDbContext(DbContextOptions<LocalDbContext> options) : base(options)
        {
            _dbPath = Path.Combine(FileSystem.AppDataDirectory, "prestamos_local.db");
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlite($"Data Source={_dbPath}");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ClienteLocal>(entity =>
            {
                entity.ToTable("Clientes");
                entity.HasIndex(e => e.GestorId);
                entity.HasIndex(e => e.IsActive);
            });

            modelBuilder.Entity<GestorLocal>(entity =>
            {
                entity.ToTable("Gestores");
                entity.HasIndex(e => e.AuthUserId);
            });

            modelBuilder.Entity<ConfigLocal>(entity =>
            {
                entity.ToTable("Configs");
            });

            modelBuilder.Entity<PermisoLocal>(entity =>
            {
                entity.ToTable("Permisos");
                entity.HasIndex(e => e.Recurso);
            });
        }
    }
}
