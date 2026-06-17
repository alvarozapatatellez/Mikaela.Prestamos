using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence
{
    public class PrestamosDbContext : DbContext
    {
        private readonly Guid? _currentTenantId;
        public DbSet<TipoDocumento> TiposDocumento => Set<TipoDocumento>();
        public DbSet<TipoPersona> TiposPersona => Set<TipoPersona>();
        public DbSet<EstadoSolicitud> EstadosSolicitud => Set<EstadoSolicitud>();
        public DbSet<EstadoPrestamo> EstadosPrestamo => Set<EstadoPrestamo>();
        public DbSet<EstadoCuota> EstadosCuota => Set<EstadoCuota>();
        public DbSet<MetodoPago> MetodosPago => Set<MetodoPago>();
        public DbSet<EstadoGestionCobranza> EstadosGestionCobranza => Set<EstadoGestionCobranza>();
        public DbSet<TipoGestion> TiposGestion => Set<TipoGestion>();
        public DbSet<EstadoAgenda> EstadosAgenda => Set<EstadoAgenda>();
        public DbSet<TipoAcceso> TiposAcceso => Set<TipoAcceso>();
        public DbSet<TipoVisita> TiposVisita => Set<TipoVisita>();
        public DbSet<EstadoRuta> EstadosRuta => Set<EstadoRuta>();

        public DbSet<ClasificacionCliente> ClasificacionesCliente => Set<ClasificacionCliente>();
        public DbSet<TipoPrestamo> TiposPrestamo => Set<TipoPrestamo>();
        public DbSet<CondicionFiscal> CondicionesFiscales => Set<CondicionFiscal>();
        public DbSet<ParametroGeneral> ParametrosGenerales => Set<ParametroGeneral>();
        public DbSet<Cliente> Clientes => Set<Cliente>();
        public DbSet<SolicitudPrestamo> SolicitudesPrestamo => Set<SolicitudPrestamo>();
        public DbSet<Prestamo> Prestamos => Set<Prestamo>();
        public DbSet<PlanPago> PlanesPago => Set<PlanPago>();
        public DbSet<Pago> Pagos => Set<Pago>();
        public DbSet<Contrato> Contratos => Set<Contrato>();
        public DbSet<FirmaDigital> FirmasDigitales => Set<FirmaDigital>();
        public DbSet<GestorCobranza> GestoresCobranza => Set<GestorCobranza>();
        public DbSet<RutaVisita> RutasVisita => Set<RutaVisita>();
        public DbSet<GestionCobranza> GestionesCobranza => Set<GestionCobranza>();
        public DbSet<RegistroGestion> RegistrosGestion => Set<RegistroGestion>();
        public DbSet<AgendaGestion> AgendasGestion => Set<AgendaGestion>();
        public DbSet<BitacoraCambio> BitacoraCambios => Set<BitacoraCambio>();
        public DbSet<RegistroAcceso> RegistrosAcceso => Set<RegistroAcceso>();
        public DbSet<Moneda> Monedas => Set<Moneda>();
        public DbSet<TipoCambio> TiposCambio => Set<TipoCambio>();

        public PrestamosDbContext(DbContextOptions<PrestamosDbContext> options, ITenantContext tenantContext) : base(options)
        {
            _currentTenantId = tenantContext.TenantId;
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.HasDefaultSchema("prestamos");

            ApplyCatalogConfig<TipoDocumento>(modelBuilder, "TiposDocumento");
            ApplyCatalogConfig<TipoPersona>(modelBuilder, "TiposPersona");
            ApplyCatalogConfig<EstadoSolicitud>(modelBuilder, "EstadosSolicitud");
            ApplyCatalogConfig<EstadoPrestamo>(modelBuilder, "EstadosPrestamo");
            ApplyCatalogConfig<EstadoCuota>(modelBuilder, "EstadosCuota");
            ApplyCatalogConfig<MetodoPago>(modelBuilder, "MetodosPago");
            ApplyCatalogConfig<EstadoGestionCobranza>(modelBuilder, "EstadosGestionCobranza");
            ApplyCatalogConfig<TipoGestion>(modelBuilder, "TiposGestion");
            ApplyCatalogConfig<EstadoAgenda>(modelBuilder, "EstadosAgenda");
            ApplyCatalogConfig<TipoAcceso>(modelBuilder, "TiposAcceso");
            ApplyCatalogConfig<TipoVisita>(modelBuilder, "TiposVisita");
            ApplyCatalogConfig<EstadoRuta>(modelBuilder, "EstadosRuta");

            modelBuilder.Entity<TipoPrestamo>(entity =>
            {
                entity.ToTable("TiposPrestamo");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).HasMaxLength(100).IsRequired();
                entity.HasIndex(e => e.Nombre).IsUnique();
                entity.Property(e => e.TasaDefecto).HasPrecision(5, 2);
            });
            modelBuilder.Entity<ClasificacionCliente>(entity =>
            {
                entity.ToTable("ClasificacionesCliente");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).HasMaxLength(100).IsRequired();
                entity.HasIndex(e => e.Nombre).IsUnique();
            });

            modelBuilder.Entity<CondicionFiscal>(entity =>
            {
                entity.ToTable("CondicionesFiscales");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).HasMaxLength(100).IsRequired();
                entity.Property(e => e.TasaPorcentaje).HasPrecision(5, 2);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_CondicionesFiscales_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<ParametroGeneral>(entity =>
            {
                entity.ToTable("ParametrosGenerales");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Clave).HasMaxLength(100).IsRequired();
                entity.HasIndex(e => e.Clave).IsUnique();

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_ParametrosGenerales_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<Cliente>(entity =>
            {
                entity.ToTable("Clientes");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NombreCompleto).HasMaxLength(200).IsRequired();
                entity.Property(e => e.NumeroDocumento).HasMaxLength(20).IsRequired();
                entity.Property(e => e.Email).HasMaxLength(200);
                entity.Property(e => e.Telefono).HasMaxLength(20);
                entity.Property(e => e.Direccion).HasMaxLength(500);
                entity.Property(e => e.Ubicacion).HasColumnType("geometry (point, 4326)");
                entity.HasIndex(e => new { e.TipoDocumentoId, e.NumeroDocumento }).IsUnique();

                entity.HasOne(e => e.TipoDocumento).WithMany().HasForeignKey(e => e.TipoDocumentoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.TipoPersona).WithMany().HasForeignKey(e => e.TipoPersonaId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Clasificacion).WithMany().HasForeignKey(e => e.ClasificacionId).OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_Clientes_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<SolicitudPrestamo>(entity =>
            {
                entity.ToTable("SolicitudesPrestamo");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MontoSolicitado).HasPrecision(18, 2);
                entity.Property(e => e.TasaInteres).HasPrecision(5, 2);
                entity.Property(e => e.Ubicacion).HasColumnType("geometry (point, 4326)");

                entity.HasOne(e => e.Cliente).WithMany(c => c.Solicitudes).HasForeignKey(e => e.ClienteId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.TipoPrestamo).WithMany().HasForeignKey(e => e.TipoPrestamoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Estado).WithMany().HasForeignKey(e => e.EstadoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Moneda).WithMany().HasForeignKey(e => e.MonedaId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_SolicitudesPrestamo_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<Prestamo>(entity =>
            {
                entity.ToTable("Prestamos");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MontoAprobado).HasPrecision(18, 2);
                entity.Property(e => e.TasaInteres).HasPrecision(5, 2);
                entity.Property(e => e.SaldoPendiente).HasPrecision(18, 2);
                entity.Property(e => e.SaldoCapital).HasPrecision(18, 2);

                entity.HasOne(e => e.Solicitud).WithOne(s => s.Prestamo).HasForeignKey<Prestamo>(e => e.SolicitudId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Cliente).WithMany(c => c.Prestamos).HasForeignKey(e => e.ClienteId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.TipoPrestamo).WithMany().HasForeignKey(e => e.TipoPrestamoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Estado).WithMany().HasForeignKey(e => e.EstadoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Moneda).WithMany().HasForeignKey(e => e.MonedaId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_Prestamos_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<PlanPago>(entity =>
            {
                entity.ToTable("PlanesPago");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MontoCuota).HasPrecision(18, 2);
                entity.Property(e => e.Capital).HasPrecision(18, 2);
                entity.Property(e => e.Interes).HasPrecision(18, 2);
                entity.Property(e => e.SaldoRestante).HasPrecision(18, 2);

                entity.HasOne(e => e.Prestamo).WithMany(p => p.PlanPagos).HasForeignKey(e => e.PrestamoId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.EstadoCuota).WithMany().HasForeignKey(e => e.EstadoCuotaId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_PlanesPago_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<Pago>(entity =>
            {
                entity.ToTable("Pagos");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MontoPagado).HasPrecision(18, 2);
                entity.Property(e => e.NumeroTransaccion).HasMaxLength(100);
                entity.Property(e => e.Banco).HasMaxLength(100);

                entity.HasOne(e => e.Prestamo).WithMany(p => p.Pagos).HasForeignKey(e => e.PrestamoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.PlanPago).WithMany().HasForeignKey(e => e.PlanPagoId).OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.MetodoPago).WithMany().HasForeignKey(e => e.MetodoPagoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Moneda).WithMany().HasForeignKey(e => e.MonedaId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_Pagos_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<Contrato>(entity =>
            {
                entity.ToTable("Contratos");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NumeroContrato).HasMaxLength(50).IsRequired();
                entity.HasOne(e => e.Prestamo).WithOne(p => p.Contrato).HasForeignKey<Contrato>(e => e.PrestamoId).OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_Contratos_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<FirmaDigital>(entity =>
            {
                entity.ToTable("FirmasDigitales");
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.Contrato).WithMany(c => c.Firmas).HasForeignKey(e => e.ContratoId).OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_FirmasDigitales_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<GestorCobranza>(entity =>
            {
                entity.ToTable("GestoresCobranza");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.AuthUserId).HasMaxLength(100).IsRequired();
                entity.Property(e => e.NombreCompleto).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Telefono).HasMaxLength(20);
                entity.Property(e => e.Email).HasMaxLength(200);
                entity.HasIndex(e => e.AuthUserId).IsUnique();

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_GestoresCobranza_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<RutaVisita>(entity =>
            {
                entity.ToTable("RutasVisita");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.GestorId).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Nombre).HasMaxLength(200);

                entity.HasOne(e => e.EstadoRuta).WithMany().HasForeignKey(e => e.EstadoRutaId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_RutasVisita_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<GestionCobranza>(entity =>
            {
                entity.ToTable("GestionesCobranza");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.GestorId).HasMaxLength(100);

                entity.HasOne(e => e.Prestamo).WithOne(p => p.GestionCobranza).HasForeignKey<GestionCobranza>(e => e.PrestamoId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Estado).WithMany().HasForeignKey(e => e.EstadoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.GestorCobranza).WithMany(g => g.GestionesAsignadas).HasForeignKey(e => e.GestorCobranzaId).OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_GestionesCobranza_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<RegistroGestion>(entity =>
            {
                entity.ToTable("RegistrosGestion");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.PersonaContacto).HasMaxLength(200);
                entity.Property(e => e.Ubicacion).HasColumnType("geometry (point, 4326)");

                entity.HasOne(e => e.GestionCobranza).WithMany(g => g.Registros).HasForeignKey(e => e.GestionCobranzaId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.TipoGestion).WithMany().HasForeignKey(e => e.TipoGestionId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_RegistrosGestion_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<AgendaGestion>(entity =>
            {
                entity.ToTable("AgendasGestion");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.GestorId).HasMaxLength(100);
                entity.Property(e => e.DireccionVisita).HasMaxLength(500);
                entity.Property(e => e.UbicacionInicio).HasColumnType("geometry (point, 4326)");
                entity.Property(e => e.UbicacionFin).HasColumnType("geometry (point, 4326)");

                entity.HasOne(e => e.GestionCobranza).WithMany(g => g.Agendas).HasForeignKey(e => e.GestionCobranzaId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.RutaVisita).WithMany(r => r.Visitas).HasForeignKey(e => e.RutaVisitaId).OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.TipoVisita).WithMany().HasForeignKey(e => e.TipoVisitaId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.EstadoAgenda).WithMany().HasForeignKey(e => e.EstadoAgendaId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_AgendasGestion_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<BitacoraCambio>(entity =>
            {
                entity.ToTable("BitacoraCambios");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Entidad).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Accion).HasMaxLength(50).IsRequired();
                entity.Property(e => e.UsuarioId).HasMaxLength(100).IsRequired();

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_BitacoraCambios_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<RegistroAcceso>(entity =>
            {
                entity.ToTable("RegistrosAcceso");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.UsuarioId).HasMaxLength(100).IsRequired();
                entity.HasOne(e => e.TipoAcceso).WithMany().HasForeignKey(e => e.TipoAccesoId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_RegistrosAcceso_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });

            modelBuilder.Entity<Moneda>(entity =>
            {
                entity.ToTable("Monedas");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Codigo).HasMaxLength(3).IsRequired();
                entity.Property(e => e.Nombre).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Simbolo).HasMaxLength(5).IsRequired();
                entity.HasIndex(e => e.Codigo).IsUnique();
            });

            modelBuilder.Entity<TipoCambio>(entity =>
            {
                entity.ToTable("TiposCambio");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Tasa).HasPrecision(18, 6);

                entity.HasOne(e => e.MonedaOrigen).WithMany().HasForeignKey(e => e.MonedaOrigenId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.MonedaDestino).WithMany().HasForeignKey(e => e.MonedaDestinoId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId).HasDatabaseName("IX_TiposCambio_TenantId");
                entity.HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId.Value);
            });
        }

        private static void ApplyCatalogConfig<T>(ModelBuilder modelBuilder, string tableName) where T : CatalogoBase
        {
            modelBuilder.Entity<T>(entity =>
            {
                entity.ToTable(tableName);
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).HasMaxLength(100).IsRequired();
                entity.HasIndex(e => e.Nombre).IsUnique();
            });
        }
    }
}
