using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Mikaela.Prestamos.Core.Domain.Catalogos;
using Mikaela.Prestamos.Core.Domain.Common;
using Mikaela.Prestamos.Core.Domain.Entities;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;

namespace Mikaela.Prestamos.Core.Infrastructure.Persistence
{
    public class PrestamosDbContext : DbContext
    {
        private readonly ITenantContext _tenantContext;

        // Lee el tenant directamente del contexto de tenant en cada consulta.
        // Esto garantiza que se use el valor establecido por TenantMiddleware,
        // incluso si el DbContext se construyó antes de que el middleware lo asignara.
        public Guid CurrentTenantId => _tenantContext.TenantId ?? Guid.Empty;

        public DbSet<TipoDocumento> TiposDocumento => Set<TipoDocumento>();
        public DbSet<TipoPersona> TiposPersona => Set<TipoPersona>();
        public DbSet<EstadoSolicitud> EstadosSolicitud => Set<EstadoSolicitud>();
        public DbSet<EstadoPrestamo> EstadosPrestamo => Set<EstadoPrestamo>();
        public DbSet<EstadoCuota> EstadosCuota => Set<EstadoCuota>();
        public DbSet<MetodoPago> MetodosPago => Set<MetodoPago>();
        public DbSet<EstadoGestionCobranza> EstadosGestionCobranza => Set<EstadoGestionCobranza>();
        public DbSet<EstadoGestionCliente> EstadosGestionCliente => Set<EstadoGestionCliente>();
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
    public DbSet<ClienteDocumento> ClienteDocumentos => Set<ClienteDocumento>();
        public DbSet<SolicitudPrestamo> SolicitudesPrestamo => Set<SolicitudPrestamo>();
        public DbSet<Prestamo> Prestamos => Set<Prestamo>();
        public DbSet<PlanPago> PlanesPago => Set<PlanPago>();
        public DbSet<Pago> Pagos => Set<Pago>();
        public DbSet<PagoCuota> PagosCuotas => Set<PagoCuota>();
        public DbSet<Contrato> Contratos => Set<Contrato>();
        public DbSet<FirmaDigital> FirmasDigitales => Set<FirmaDigital>();
        public DbSet<GestorCobranza> GestoresCobranza => Set<GestorCobranza>();
        public DbSet<Supervisor> Supervisores => Set<Supervisor>();
        public DbSet<RutaVisita> RutasVisita => Set<RutaVisita>();
        public DbSet<GestionCobranza> GestionesCobranza => Set<GestionCobranza>();
        public DbSet<GestionCliente> GestionesCliente => Set<GestionCliente>();
        public DbSet<RegistroGestion> RegistrosGestion => Set<RegistroGestion>();
        public DbSet<AgendaGestion> AgendasGestion => Set<AgendaGestion>();
        public DbSet<BitacoraCambio> BitacoraCambios => Set<BitacoraCambio>();
        public DbSet<RegistroAcceso> RegistrosAcceso => Set<RegistroAcceso>();
        public DbSet<Moneda> Monedas => Set<Moneda>();
        public DbSet<TipoCambio> TiposCambio => Set<TipoCambio>();
        public DbSet<TipoCuota> TiposCuota => Set<TipoCuota>();
        public DbSet<EntidadConsecutivo> EntidadesConsecutivo => Set<EntidadConsecutivo>();
        public DbSet<Consecutivo> Consecutivos => Set<Consecutivo>();
        public DbSet<SolicitudCredito> SolicitudesCredito => Set<SolicitudCredito>();
        public DbSet<SolicitudDocumento> SolicitudesDocumentos => Set<SolicitudDocumento>();
        public DbSet<BienGarantia> BienesGarantia => Set<BienGarantia>();
        public DbSet<ReglaNegocioClasificacion> ReglasNegocioClasificacion => Set<ReglaNegocioClasificacion>();
        public DbSet<UserSupervisionAssignment> UserSupervisionAssignments => Set<UserSupervisionAssignment>();
        public DbSet<ContratoTemplate> ContratoTemplates => Set<ContratoTemplate>();
        public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
        public DbSet<CierreDiario> CierresDiarios => Set<CierreDiario>();

        public PrestamosDbContext(DbContextOptions<PrestamosDbContext> options, ITenantContext tenantContext) : base(options)
        {
            _tenantContext = tenantContext;
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.HasDefaultSchema("prestamos");

            ApplyCatalogConfig<TipoDocumento>(modelBuilder);
            ApplyCatalogConfig<TipoPersona>(modelBuilder);
            ApplyCatalogConfig<EstadoSolicitud>(modelBuilder);
            ApplyCatalogConfig<EstadoPrestamo>(modelBuilder);
            ApplyCatalogConfig<EstadoCuota>(modelBuilder);
            ApplyCatalogConfig<MetodoPago>(modelBuilder);
            ApplyCatalogConfig<EstadoGestionCobranza>(modelBuilder);
            ApplyCatalogConfig<EstadoGestionCliente>(modelBuilder);
            ApplyCatalogConfig<TipoGestion>(modelBuilder);
            ApplyCatalogConfig<EstadoAgenda>(modelBuilder);
            ApplyCatalogConfig<TipoAcceso>(modelBuilder);
            ApplyCatalogConfig<TipoVisita>(modelBuilder);
            ApplyCatalogConfig<EstadoRuta>(modelBuilder);
            ApplyCatalogConfig<TipoCuota>(modelBuilder);
            ApplyCatalogConfig<TipoPrestamo>(modelBuilder);
            ApplyCatalogConfig<ClasificacionCliente>(modelBuilder);

            modelBuilder.Entity<TipoCuota>(entity =>
            {
                entity.Property(e => e.DiasPeriodo).IsRequired();
                entity.Property(e => e.PeriodosPorAnio).IsRequired();
            });

            modelBuilder.Entity<EntidadConsecutivo>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Codigo).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Nombre).HasMaxLength(100).IsRequired();
                entity.HasIndex(e => e.Codigo).IsUnique();
            });

            modelBuilder.Entity<TipoPrestamo>(entity =>
            {
                entity.Property(e => e.TasaDefecto).HasPrecision(5, 2);
            });

            modelBuilder.Entity<CondicionFiscal>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).HasMaxLength(100).IsRequired();
                entity.Property(e => e.TasaPorcentaje).HasPrecision(5, 2);
                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<ParametroGeneral>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Clave).HasMaxLength(100).IsRequired();
                entity.HasIndex(e => new { e.TenantId, e.Clave }).IsUnique();
                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<Cliente>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NombreCompleto).HasMaxLength(200).IsRequired();
                entity.Property(e => e.NumeroDocumento).HasMaxLength(20).IsRequired();
                entity.Property(e => e.Email).HasMaxLength(200);
                entity.Property(e => e.Telefono).HasMaxLength(20);
                entity.Property(e => e.Direccion).HasMaxLength(500);
                entity.Property(e => e.GestorId).HasMaxLength(100);
                entity.Property(e => e.Ubicacion).HasColumnType("geometry (point, 4326)");
                entity.HasIndex(e => new { e.TenantId, e.TipoDocumentoId, e.NumeroDocumento }).IsUnique();
                entity.HasIndex(e => e.GestorId);

                entity.HasOne(e => e.TipoDocumento).WithMany().HasForeignKey(e => e.TipoDocumentoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.TipoPersona).WithMany().HasForeignKey(e => e.TipoPersonaId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Clasificacion).WithMany().HasForeignKey(e => e.ClasificacionId).OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<SolicitudPrestamo>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MontoSolicitado).HasPrecision(18, 2);
                entity.Property(e => e.TasaInteres).HasPrecision(5, 2);
                entity.Property(e => e.GestorId).HasMaxLength(100);
                entity.Property(e => e.Ubicacion).HasColumnType("geometry (point, 4326)");
                entity.HasIndex(e => e.GestorId);

                entity.HasOne(e => e.Cliente).WithMany(c => c.Solicitudes).HasForeignKey(e => e.ClienteId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.TipoPrestamo).WithMany().HasForeignKey(e => e.TipoPrestamoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Estado).WithMany().HasForeignKey(e => e.EstadoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Moneda).WithMany().HasForeignKey(e => e.MonedaId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<PlanPago>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MontoCuota).HasPrecision(18, 2);
                entity.Property(e => e.Capital).HasPrecision(18, 2);
                entity.Property(e => e.Interes).HasPrecision(18, 2);
                entity.Property(e => e.SaldoRestante).HasPrecision(18, 2);

                entity.HasOne(e => e.Prestamo).WithMany(p => p.PlanPagos).HasForeignKey(e => e.PrestamoId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.EstadoCuota).WithMany().HasForeignKey(e => e.EstadoCuotaId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<Pago>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MontoPagado).HasPrecision(18, 2);
                entity.Property(e => e.NumeroTransaccion).HasMaxLength(100);
                entity.Property(e => e.Banco).HasMaxLength(100);
                entity.Property(e => e.NumeroRecibo).HasMaxLength(50);
                entity.Property(e => e.UsuarioAnula).HasMaxLength(100);
                entity.Property(e => e.MotivoAnulacion).HasMaxLength(500);

                entity.HasOne(e => e.Prestamo).WithMany(p => p.Pagos).HasForeignKey(e => e.PrestamoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.PlanPago).WithMany().HasForeignKey(e => e.PlanPagoId).OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.MetodoPago).WithMany().HasForeignKey(e => e.MetodoPagoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Moneda).WithMany().HasForeignKey(e => e.MonedaId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.AgendaGestion).WithMany().HasForeignKey(e => e.AgendaGestionId).OnDelete(DeleteBehavior.SetNull);
                entity.HasMany(e => e.Distribucion).WithOne(d => d.Pago).HasForeignKey(d => d.PagoId).OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.TenantId);
                entity.HasIndex(e => e.AgendaGestionId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<PagoCuota>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MontoAplicado).HasPrecision(18, 2);
                entity.Property(e => e.EstadoAnterior).HasMaxLength(50).IsRequired();
                entity.Property(e => e.EstadoNuevo).HasMaxLength(50).IsRequired();
                entity.Property(e => e.SaldoRestanteAnterior).HasPrecision(18, 2);

                entity.HasOne(e => e.PlanPago).WithMany().HasForeignKey(e => e.PlanPagoId).OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.PagoId);
                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<Contrato>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NumeroContrato).HasMaxLength(50).IsRequired();
                entity.HasOne(e => e.Prestamo).WithOne(p => p.Contrato).HasForeignKey<Contrato>(e => e.PrestamoId).OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<FirmaDigital>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.Contrato).WithMany(c => c.Firmas).HasForeignKey(e => e.ContratoId).OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<GestorCobranza>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.AuthUserId).HasMaxLength(100).IsRequired();
                entity.Property(e => e.NombreCompleto).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Telefono).HasMaxLength(20);
                entity.Property(e => e.Email).HasMaxLength(200);
                entity.HasIndex(e => e.AuthUserId).IsUnique();

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<Supervisor>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.AuthUserId).HasMaxLength(100).IsRequired();
                entity.Property(e => e.NombreCompleto).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Telefono).HasMaxLength(20);
                entity.Property(e => e.Email).HasMaxLength(200);
                entity.HasIndex(e => e.AuthUserId).IsUnique();

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<RutaVisita>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.GestorId).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Nombre).HasMaxLength(200);

                entity.HasOne(e => e.EstadoRuta).WithMany().HasForeignKey(e => e.EstadoRutaId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId);
                entity.HasIndex(e => e.EsRutaCobroAutomatica);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<GestionCobranza>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.GestorId).HasMaxLength(100);

                entity.HasOne(e => e.Prestamo).WithOne(p => p.GestionCobranza).HasForeignKey<GestionCobranza>(e => e.PrestamoId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Estado).WithMany().HasForeignKey(e => e.EstadoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.GestorCobranza).WithMany(g => g.GestionesAsignadas).HasForeignKey(e => e.GestorCobranzaId).OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<GestionCliente>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.GestorId).HasMaxLength(100);
                entity.Property(e => e.Direccion).HasMaxLength(500);
                entity.Property(e => e.Ubicacion).HasColumnType("geometry (point, 4326)");

                entity.HasOne(e => e.Cliente).WithMany(c => c.Gestiones).HasForeignKey(e => e.ClienteId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Prestamo).WithMany().HasForeignKey(e => e.PrestamoId).OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.TipoGestion).WithMany().HasForeignKey(e => e.TipoGestionId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Estado).WithMany().HasForeignKey(e => e.EstadoId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId);
                entity.HasIndex(e => e.ClienteId);
                entity.HasIndex(e => e.FechaProgramada);
                entity.HasIndex(e => e.GestorId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<RegistroGestion>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.PersonaContacto).HasMaxLength(200);
                entity.Property(e => e.Ubicacion).HasColumnType("geometry (point, 4326)");
                entity.Property(e => e.FirmaBase64).HasColumnType("text");
                entity.Property(e => e.EvidenciaFotografica).HasColumnType("text");

                entity.HasOne(e => e.GestionCobranza).WithMany(g => g.Registros).HasForeignKey(e => e.GestionCobranzaId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.GestionCliente).WithMany().HasForeignKey(e => e.GestionClienteId).OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.TipoGestion).WithMany().HasForeignKey(e => e.TipoGestionId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Pago).WithMany().HasForeignKey(e => e.PagoId).OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.TenantId);
                entity.HasIndex(e => e.AgendaGestionId);
                entity.HasIndex(e => e.GestionClienteId);
                entity.HasIndex(e => e.PagoId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<AgendaGestion>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.GestorId).HasMaxLength(100);
                entity.Property(e => e.DireccionVisita).HasMaxLength(500);
                entity.Property(e => e.UbicacionInicio).HasColumnType("geometry (point, 4326)");
                entity.Property(e => e.UbicacionFin).HasColumnType("geometry (point, 4326)");
                entity.Property(e => e.Resultado).HasMaxLength(200);
                entity.Property(e => e.PersonaContacto).HasMaxLength(200);
                entity.Property(e => e.FirmaBase64).HasColumnType("text");
                entity.Property(e => e.EvidenciaFotografica).HasColumnType("text");

                entity.HasOne(e => e.GestionCobranza).WithMany(g => g.Agendas).HasForeignKey(e => e.GestionCobranzaId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.GestionCliente).WithMany().HasForeignKey(e => e.GestionClienteId).OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.RutaVisita).WithMany(r => r.Visitas).HasForeignKey(e => e.RutaVisitaId).OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.TipoVisita).WithMany().HasForeignKey(e => e.TipoVisitaId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.EstadoAgenda).WithMany().HasForeignKey(e => e.EstadoAgendaId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.RegistroGestion).WithMany().HasForeignKey(e => e.RegistroGestionId).OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Pago).WithMany().HasForeignKey(e => e.PagoId).OnDelete(DeleteBehavior.SetNull);
                entity.HasMany(e => e.Registros).WithOne().HasForeignKey(r => r.AgendaGestionId).OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(e => e.TenantId);
                entity.HasIndex(e => e.GestionClienteId);
                entity.HasIndex(e => e.RegistroGestionId).IsUnique();
                entity.HasIndex(e => e.PagoId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<BitacoraCambio>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Entidad).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Accion).HasMaxLength(50).IsRequired();
                entity.Property(e => e.UsuarioId).HasMaxLength(100).IsRequired();

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<RegistroAcceso>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.UsuarioId).HasMaxLength(100).IsRequired();
                entity.HasOne(e => e.TipoAcceso).WithMany().HasForeignKey(e => e.TipoAccesoId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<Moneda>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Codigo).HasMaxLength(3).IsRequired();
                entity.Property(e => e.Nombre).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Simbolo).HasMaxLength(5).IsRequired();
                entity.HasIndex(e => e.Codigo).IsUnique();
            });

            modelBuilder.Entity<TipoCambio>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Tasa).HasPrecision(18, 6);

                entity.HasOne(e => e.MonedaOrigen).WithMany().HasForeignKey(e => e.MonedaOrigenId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.MonedaDestino).WithMany().HasForeignKey(e => e.MonedaDestinoId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<Consecutivo>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Codigo).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Entidad).HasMaxLength(50);
                entity.Property(e => e.Prefijo).HasMaxLength(10);
                entity.Property(e => e.Sufijo).HasMaxLength(10);
                entity.HasIndex(e => new { e.TenantId, e.Codigo }).IsUnique();
                entity.HasIndex(e => new { e.TenantId, e.Entidad }).IsUnique();
                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<Notificacion>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.AuthUserId).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Tipo).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Titulo).HasMaxLength(250).IsRequired();
                entity.Property(e => e.Mensaje).HasMaxLength(1000).IsRequired();
                entity.Property(e => e.EntidadId).HasMaxLength(100);
                entity.HasIndex(e => new { e.TenantId, e.AuthUserId });
                entity.HasIndex(e => new { e.TenantId, e.AuthUserId, e.Tipo, e.EntidadId }).IsUnique();
                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<SolicitudCredito>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.CodigoSolicitud).HasMaxLength(30).IsRequired();
                entity.Property(e => e.TipoOperacion).HasMaxLength(20).IsRequired();
                entity.Property(e => e.NombreSolicitante).HasMaxLength(200).IsRequired(false);
                entity.Property(e => e.NumeroDocumento).HasMaxLength(20);
                entity.Property(e => e.Direccion).HasMaxLength(500);
                entity.Property(e => e.Telefono).HasMaxLength(20);
                entity.Property(e => e.Email).HasMaxLength(200);
                entity.Property(e => e.EstadoCivil).HasMaxLength(20);
                entity.Property(e => e.TiempoResidencia).HasMaxLength(50);
                entity.Property(e => e.NombreConyugue).HasMaxLength(200);
                entity.Property(e => e.TelefonoConyugue).HasMaxLength(20);
                entity.Property(e => e.NombreNegocio).HasMaxLength(200);
                entity.Property(e => e.DireccionNegocio).HasMaxLength(500);
                entity.Property(e => e.TelefonoNegocio).HasMaxLength(20);
                entity.Property(e => e.UbicacionNegocio).HasColumnType("geometry (point, 4326)");
                entity.Property(e => e.MontoSolicitado).HasPrecision(18, 2);
                entity.Property(e => e.Plazo).IsRequired();
                entity.Property(e => e.TasaInteres).HasPrecision(5, 2);
                entity.Property(e => e.GestorId).HasMaxLength(100);
                entity.Property(e => e.MontoAprobado).HasPrecision(18, 2);
                entity.Property(e => e.PlazoAprobado);
                entity.Property(e => e.TasaInteresAprobada).HasPrecision(5, 2);
                entity.Property(e => e.MotivoRechazo).HasMaxLength(500);
                entity.Property(e => e.FirmaBase64).HasColumnType("text");
                entity.HasIndex(e => e.CodigoSolicitud).IsUnique();

                entity.HasOne(e => e.Cliente).WithMany().HasForeignKey(e => e.ClienteId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Prestamo).WithMany().HasForeignKey(e => e.PrestamoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.TipoDocumento).WithMany().HasForeignKey(e => e.TipoDocumentoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.TipoCuota).WithMany().HasForeignKey(e => e.TipoCuotaId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.TipoCuotaAprobado).WithMany().HasForeignKey(e => e.TipoCuotaAprobadoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Moneda).WithMany().HasForeignKey(e => e.MonedaId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.TipoPrestamo).WithMany().HasForeignKey(e => e.TipoPrestamoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Estado).WithMany().HasForeignKey(e => e.EstadoId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<SolicitudDocumento>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Tipo).HasMaxLength(50).IsRequired();
                entity.Property(e => e.NombreArchivo).HasMaxLength(200).IsRequired();
                entity.Property(e => e.ContentType).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Base64Contenido).HasColumnType("text").IsRequired();

                entity.HasOne(e => e.SolicitudCredito).WithMany(s => s.Documentos).HasForeignKey(e => e.SolicitudCreditoId).OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.TenantId);
                entity.HasIndex(e => e.SolicitudCreditoId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<ClienteDocumento>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Tipo).HasMaxLength(50).IsRequired();
                entity.Property(e => e.NombreArchivo).HasMaxLength(200).IsRequired();
                entity.Property(e => e.ContentType).HasMaxLength(100).IsRequired();

                entity.HasOne(e => e.Cliente).WithMany(c => c.Documentos).HasForeignKey(e => e.ClienteId).OnDelete(DeleteBehavior.Cascade);

                // Un documento personal por tipo: la captura mas reciente reemplaza a la anterior.
                entity.HasIndex(e => new { e.TenantId, e.ClienteId, e.Tipo }).IsUnique();
                entity.HasIndex(e => e.ClienteId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<ReglaNegocioClasificacion>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Categoria).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Clave).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Valor).HasMaxLength(500).IsRequired();
                entity.Property(e => e.Descripcion).HasMaxLength(500);
                entity.HasIndex(e => new { e.TenantId, e.ClasificacionId, e.Categoria, e.Clave }).IsUnique();

                entity.HasOne(e => e.Clasificacion).WithMany().HasForeignKey(e => e.ClasificacionId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<Prestamo>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Codigo).HasMaxLength(30).IsRequired();
                entity.HasIndex(e => new { e.TenantId, e.Codigo }).IsUnique();
                entity.Property(e => e.MontoAprobado).HasPrecision(18, 2);
                entity.Property(e => e.TasaInteres).HasPrecision(5, 2);
                entity.Property(e => e.SaldoPendiente).HasPrecision(18, 2);
                entity.Property(e => e.SaldoCapital).HasPrecision(18, 2);
                entity.Property(e => e.GestorId).HasMaxLength(100);
                entity.HasIndex(e => e.GestorId);

                entity.HasOne(e => e.Solicitud).WithOne(s => s.Prestamo).HasForeignKey<Prestamo>(e => e.SolicitudId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.SolicitudCredito).WithOne(s => s.Prestamo).HasForeignKey<Prestamo>(e => e.SolicitudCreditoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.PrestamoAnterior).WithMany().HasForeignKey(e => e.PrestamoAnteriorId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Cliente).WithMany(c => c.Prestamos).HasForeignKey(e => e.ClienteId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.TipoCuota).WithMany().HasForeignKey(e => e.TipoCuotaId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.TipoPrestamo).WithMany().HasForeignKey(e => e.TipoPrestamoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Estado).WithMany().HasForeignKey(e => e.EstadoId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Moneda).WithMany().HasForeignKey(e => e.MonedaId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<UserSupervisionAssignment>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.SupervisorAuthUserId).HasMaxLength(100).IsRequired();
                entity.Property(e => e.SubordinateAuthUserId).HasMaxLength(100).IsRequired();
                entity.HasIndex(e => new { e.SupervisorAuthUserId, e.SubordinateAuthUserId }).IsUnique();
                entity.HasIndex(e => e.SupervisorAuthUserId);
                entity.HasIndex(e => e.SubordinateAuthUserId);

                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<ContratoTemplate>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Descripcion).HasMaxLength(500);
                entity.Property(e => e.TipoContrato).HasMaxLength(100).IsRequired();
                entity.Property(e => e.TipoPlantilla).HasMaxLength(50).IsRequired();
                entity.Property(e => e.ModuloAplicacion).HasMaxLength(50).IsRequired();
                entity.Property(e => e.ContenidoPlantilla).HasColumnType("text").IsRequired();

                entity.HasIndex(e => e.TenantId);
                entity.HasIndex(e => new { e.TenantId, e.TipoContrato, e.Nombre }).IsUnique();
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<CierreDiario>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.GestorId).HasMaxLength(100).IsRequired();
                entity.Property(e => e.FechaCierre).HasColumnType("date").IsRequired();
                entity.Property(e => e.MontoRecaudado).HasPrecision(18, 2);
                entity.Property(e => e.MontoPrestado).HasPrecision(18, 2);
                entity.Property(e => e.Diferencia).HasPrecision(18, 2);
                entity.Property(e => e.Observaciones).HasMaxLength(500);
                entity.Property(e => e.Estado).HasMaxLength(20).IsRequired();

                entity.HasIndex(e => new { e.TenantId, e.GestorId, e.FechaCierre }).IsUnique();
                entity.HasIndex(e => e.TenantId);
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });

            // Se aplica al final, despues de toda la configuracion por entidad, para que
            // ninguna llamada posterior a Property().HasConversion() lo pise.
            AplicarConverterUtcEnFechas(modelBuilder);
        }

        /// <summary>
        /// Npgsql solo escribe DateTime con Kind=Utc en un timestamptz; cualquier otro Kind
        /// revienta con ArgumentException y la fila nunca se guarda. Eso pasa con las fechas
        /// que empuja la app movil: SQLite no guarda zona horaria, asi que al releerlas
        /// vuelven con Kind=Unspecified y se serializan a JSON sin offset.
        ///
        /// Convencion que se aplica al escribir:
        /// - Utc: intacto. Es lo que ya devuelve Postgres al leer, asi que todo lo que hoy
        ///   funciona sigue exactamente igual.
        /// - Unspecified: se marca como UTC sin desplazar. Las fechas descargadas del servidor
        ///   se guardan en la BD offline del movil tal cual (son UTC) y vuelven de SQLite
        ///   como Unspecified, o sea que esta es la convencion que el movil ya viene usando.
        /// - Local: se convierte a UTC. Cubre al cliente web y a cualquier codigo del servidor
        ///   que asigne hora local sin pasar por UtcNow.
        /// </summary>
        private static void AplicarConverterUtcEnFechas(ModelBuilder modelBuilder)
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    // DateOnly mapea a 'date', no a timestamptz: no se toca.
                    if (property.ClrType != typeof(DateTime) && property.ClrType != typeof(DateTime?))
                        continue;

                    // No pisar un converter explicito ya configurado para la propiedad.
                    if (property.GetValueConverter() is not null)
                        continue;

                    property.SetValueConverter(ConverterUtc);
                }
            }
        }

        private static readonly ValueConverter<DateTime, DateTime> ConverterUtc = new(
            v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : DateTime.SpecifyKind(v, DateTimeKind.Utc),
            // Al leer, Npgsql ya devuelve Kind=Utc: no hay nada que arreglar.
            v => v);

        private void ApplyCatalogConfig<T>(ModelBuilder modelBuilder) where T : CatalogoBase
        {
            modelBuilder.Entity<T>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nombre).HasMaxLength(100).IsRequired();
                entity.HasIndex(e => e.TenantId);
                entity.HasIndex(e => new { e.TenantId, e.Nombre }).IsUnique();
                entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            });
        }
    }
}
