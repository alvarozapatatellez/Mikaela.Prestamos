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

        // Offline-first Fase 9
        public DbSet<RutaLocal> Rutas { get; set; }
        public DbSet<VisitaLocal> Visitas { get; set; }
        public DbSet<PagoLocal> Pagos { get; set; }
        public DbSet<ClienteProspectoLocal> ClientesProspecto { get; set; }
        public DbSet<ActividadGestorLocal> ActividadesGestor { get; set; }
        public DbSet<SolicitudCreditoLocal> SolicitudesCreditoLocal { get; set; }
        public DbSet<CierreDiarioLocal> CierresDiarios { get; set; }
        public DbSet<SyncQueueItem> SyncQueue { get; set; }

        // Offline-first Fase 10: corte del plan de pagos para estados/modal offline
        public DbSet<PrestamoLocal> PrestamosLocal { get; set; }
        public DbSet<CuotaPrestamoLocal> CuotasPrestamoLocal { get; set; }

        private readonly string _dbPath;

        public LocalDbContext()
        {
            _dbPath = Path.Combine(FileSystem.AppDataDirectory, "prestamos_local_fase11.db");
        }

        public LocalDbContext(DbContextOptions<LocalDbContext> options) : base(options)
        {
            _dbPath = Path.Combine(FileSystem.AppDataDirectory, "prestamos_local_fase11.db");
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

            modelBuilder.Entity<RutaLocal>(entity =>
            {
                entity.ToTable("Rutas");
                entity.HasIndex(e => e.ServerRutaId);
                entity.HasIndex(e => e.GestorId);
                entity.HasIndex(e => e.Fecha);
                entity.HasIndex(e => e.EstadoRutaNombre);
                entity.HasIndex(e => e.IsSynced);

                entity.HasMany(r => r.Visitas)
                      .WithOne(v => v.Ruta)
                      .HasForeignKey(v => v.RutaLocalId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<VisitaLocal>(entity =>
            {
                entity.ToTable("Visitas");
                entity.HasIndex(e => e.ServerVisitaId);
                entity.HasIndex(e => e.RutaLocalId);
                entity.HasIndex(e => e.EstadoAgendaNombre);
                entity.HasIndex(e => e.IsSynced);

                entity.HasOne(v => v.Pago)
                      .WithOne(p => p.Visita)
                      .HasForeignKey<PagoLocal>(p => p.VisitaLocalId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<PagoLocal>(entity =>
            {
                entity.ToTable("Pagos");
                entity.HasIndex(e => e.ServerPagoId);
                entity.HasIndex(e => e.IdempotencyKey);
                entity.HasIndex(e => e.IsSynced);
            });

            modelBuilder.Entity<ClienteProspectoLocal>(entity =>
            {
                entity.ToTable("ClientesProspecto");
                entity.HasIndex(e => e.ServerClienteId);
                entity.HasIndex(e => e.IsSynced);
                entity.HasIndex(e => e.Estado);
            });

            modelBuilder.Entity<ActividadGestorLocal>(entity =>
            {
                entity.ToTable("ActividadesGestor");
                entity.HasIndex(e => e.GestorId);
                entity.HasIndex(e => e.FechaGestion);
                entity.HasIndex(e => e.TipoGestionNombre);
                entity.HasIndex(e => e.IsSynced);
            });

            modelBuilder.Entity<SolicitudCreditoLocal>(entity =>
            {
                entity.ToTable("SolicitudesCreditoLocal");
                entity.HasIndex(e => e.ServerSolicitudId);
                entity.HasIndex(e => e.GestorId);
                entity.HasIndex(e => e.Estado);
                entity.HasIndex(e => e.IsSynced);
            });

            modelBuilder.Entity<CierreDiarioLocal>(entity =>
            {
                entity.ToTable("CierresDiarios");
                entity.HasIndex(e => e.ServerCierreId);
                entity.HasIndex(e => new { e.GestorId, e.FechaCierre });
                entity.HasIndex(e => e.IsSynced);
            });

            modelBuilder.Entity<SyncQueueItem>(entity =>
            {
                entity.ToTable("SyncQueue");
                entity.HasIndex(e => e.EntityType);
                entity.HasIndex(e => e.EntityId);
                entity.HasIndex(e => e.Priority);
                entity.HasIndex(e => e.CreatedAt);
            });

            modelBuilder.Entity<PrestamoLocal>(entity =>
            {
                entity.ToTable("PrestamosLocal");
                entity.HasIndex(e => e.ServerPrestamoId).IsUnique();
                entity.HasIndex(e => e.ClienteId);

                entity.HasMany(p => p.Cuotas)
                      .WithOne(c => c.Prestamo)
                      .HasForeignKey(c => c.PrestamoLocalId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<CuotaPrestamoLocal>(entity =>
            {
                entity.ToTable("CuotasPrestamoLocal");
                entity.HasIndex(e => e.PrestamoLocalId);
                entity.HasIndex(e => new { e.PrestamoLocalId, e.NumeroCuota });
            });
        }
    }
}
