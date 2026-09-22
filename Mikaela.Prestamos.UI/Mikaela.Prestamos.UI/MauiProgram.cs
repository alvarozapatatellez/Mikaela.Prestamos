using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Services;
using Mikaela.Prestamos.UI.Shared.Authorization;
using Mikaela.Prestamos.UI.Shared.Services;
using MudBlazor.Services;
using System.Reflection;

namespace Mikaela.Prestamos.UI
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            // Load embedded configuration (appsettings.json)
            LoadAppSettings(builder);

            // Device-specific services
            builder.Services.AddSingleton<IFormFactor, FormFactor>();
            builder.Services.AddSingleton<IThemeService, MauiThemeService>();
            builder.Services.AddSingleton<IAppInfoService, MauiAppInfoService>();
            builder.Services.AddSingleton<ISesionExpiradaNotifier, SesionExpiradaNotifier>();

            // MAUI usa JWT Bearer contra el API de Prestamos directamente (sin proxy de cookie).
            // La URL la define el branding (Branding\<empresa>\appsettings.Branding.json embebido,
            // cargado al final de LoadAppSettings).
            var configuredApiUrl = builder.Configuration["PrestamosApi:Url"]
                                   ?? "https://test-merakodepresta-api.duckdns.org";
            var apiBaseAddress = ResolveApiBaseAddress(configuredApiUrl);

            builder.Services.AddScoped<MauiAuthMessageHandler>();
            builder.Services.AddScoped(sp =>
            {
                var authHandler = sp.GetRequiredService<MauiAuthMessageHandler>();
                var innerHandler = new HttpClientHandler();
                authHandler.InnerHandler = innerHandler;
                return new HttpClient(authHandler)
                {
                    BaseAddress = new Uri(apiBaseAddress),
                    Timeout = TimeSpan.FromSeconds(30)
                };
            });

            // Application services (shared between Web and MAUI)
            builder.Services.AddScoped<IAuthService, MauiAuthService>();
            builder.Services.AddScoped<IMenuService, MenuService>();
            builder.Services.AddScoped<IApiService, MauiApiService>();
            builder.Services.AddScoped<IArchivoService, ArchivoService>();
            builder.Services.AddScoped<ClienteService>();
            builder.Services.AddScoped<IClienteService, OfflineClienteService>();
            builder.Services.AddScoped<ISolicitudPrestamoService, SolicitudPrestamoService>();
            builder.Services.AddScoped<ISolicitudCreditoService, SolicitudCreditoService>();
            builder.Services.AddScoped<ISolicitudGestorService, MauiSolicitudGestorService>();
            builder.Services.AddScoped<PrestamoService>();
            builder.Services.AddScoped<IPrestamoService, OfflinePrestamoService>();
            builder.Services.AddScoped<PagoService>();
            builder.Services.AddScoped<IPagoService, OfflinePagoService>();
            builder.Services.AddScoped<GestorCobranzaService>();
            builder.Services.AddScoped<IGestorCobranzaService, OfflineGestorCobranzaService>();
            builder.Services.AddScoped<ITipoCambioService, TipoCambioService>();
            builder.Services.AddScoped<ParametroGeneralService>();
            builder.Services.AddScoped<IParametroGeneralService, MauiParametroGeneralService>();
            builder.Services.AddScoped<IGestionCobranzaService, GestionCobranzaService>();
            builder.Services.AddScoped<IGestionClienteService, GestionClienteService>();
            builder.Services.AddScoped<RutaVisitaService>();
            builder.Services.AddScoped<IRutaVisitaService, OfflineRutaVisitaService>();
            builder.Services.AddScoped<CatalogoService>();
            builder.Services.AddScoped<ICatalogoService, OfflineCatalogoService>();
            builder.Services.AddScoped<ISimuladorService, SimuladorService>();
            builder.Services.AddScoped<IConsecutivoService, ConsecutivoService>();
            builder.Services.AddScoped<ISeedService, SeedService>();
            builder.Services.AddScoped<IAdminUserService, AdminUserService>();
            builder.Services.AddScoped<IAdminRoleService, AdminRoleService>();
            builder.Services.AddScoped<IAdminPermissionService, AdminPermissionService>();
            builder.Services.AddScoped<IAdminTenantService, AdminTenantService>();
            builder.Services.AddScoped<IAdminClasificacionService, AdminClasificacionService>();
            builder.Services.AddScoped<IActividadesService, ActividadesService>();
            builder.Services.AddScoped<IAdminReglaNegocioService, AdminReglaNegocioService>();
            builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
            builder.Services.AddScoped<ISupervisorGestorService, SupervisorGestorService>();
            builder.Services.AddScoped<ISupervisorService, SupervisorService>();
            builder.Services.AddScoped<IContratoTemplateService, ContratoTemplateService>();
            builder.Services.AddScoped<ITorreControlService, TorreControlService>();
            builder.Services.AddScoped<ITorreControlTokenProvider, MauiTorreControlTokenProvider>();
            builder.Services.AddScoped<INotificacionService, NotificacionService>();
            builder.Services.AddScoped<ICarteraReportesService, CarteraReportesService>();

            // Authentication & authorization
            builder.Services.AddScoped<CookieAuthenticationStateProvider>();
            builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CookieAuthenticationStateProvider>());
            builder.Services.AddAuthorizationCore();
            builder.Services.AddSingleton<IAuthorizationPolicyProvider, DynamicPermissionAuthorizationPolicyProvider>();

            // SQLite local database
            builder.Services.AddDbContextFactory<LocalDbContext>(options =>
            {
                var dbPath = Path.Combine(FileSystem.AppDataDirectory, "prestamos_local_fase10.db");
                options.UseSqlite($"Data Source={dbPath}");
            });

            // Local cache services
            builder.Services.AddSingleton<IDataServices, DataServices>();
            builder.Services.AddScoped<ICatalogSyncService, CatalogSyncService>();

            // Fase 9 — Offline-first services
            builder.Services.AddSingleton<IConnectivityMonitor, ConnectivityMonitor>();
            builder.Services.AddSingleton<IGeolocationService, MauiGeolocationService>();
            builder.Services.AddSingleton<ILocalizacionService, MauiLocalizacionService>();
            builder.Services.AddSingleton<ICapturaFotoService, MauiCapturaFotoService>();
            builder.Services.AddScoped<ILocalRutaVisitaService, LocalRutaVisitaService>();
            builder.Services.AddScoped<IOperacionSyncService, OperacionSyncService>();
            builder.Services.AddSingleton<IOfflineSyncService, MauiOfflineSyncService>();
            builder.Services.AddHostedService<SyncBackgroundService>();

            // Modo Gestor (dashboard y detección de rol)
            builder.Services.AddScoped<IGestorModeService, MauiGestorModeService>();
            builder.Services.AddScoped<IGestorDashboardService, MauiGestorDashboardService>();

            // Trazabilidad de actividades del gestor (offline-first)
            builder.Services.AddScoped<IGestorActividadService, MauiGestorActividadService>();
            builder.Services.AddScoped<IProspectoService, MauiProspectoService>();
            builder.Services.AddScoped<IRegistroGestionService, RegistroGestionService>();
            builder.Services.AddScoped<ICierreDiarioService, MauiCierreDiarioService>();
            builder.Services.AddScoped<INavegacionService, MauiNavegacionService>();
            builder.Services.AddScoped<IGpsService, MauiGpsService>();
            builder.Services.AddScoped<IConexionService, MauiConexionService>();
            builder.Services.AddSingleton<IImpresionService, MauiImpresionService>();
            builder.Services.AddSingleton<ICompartirArchivoService, MauiCompartirArchivoService>();

            builder.Services.AddMudServices();
            builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            var app = builder.Build();

            // Asegurar que el esquema local esté al día antes de que cualquier página lo use.
            try
            {
                using var scope = app.Services.CreateScope();
                var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<LocalDbContext>>();
                using var db = dbFactory.CreateDbContext();
                db.Database.EnsureCreated();
                Task.Run(() => LocalDbMigrationHelper.ApplyAsync(db)).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                var logger = app.Services.GetService<ILogger<object>>();
                logger?.LogError(ex, "Error aplicando migraciones locales al inicio");
            }

            return app;
        }

        private static void LoadAppSettings(MauiAppBuilder builder)
        {
            var assembly = Assembly.GetExecutingAssembly();
            AddJsonResource(builder, assembly, GetAppSettingsResourceName());
            // El archivo por configuracion marca el ambiente; el de branding
            // (appsettings.Branding.json por empresa) se carga de ultimo para que la URL gane.
            AddJsonResource(builder, assembly, "Mikaela.Prestamos.UI.appsettings.Branding.json");
        }

        private static void AddJsonResource(MauiAppBuilder builder, Assembly assembly, string resourceName)
        {
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream != null)
            {
                builder.Configuration.AddJsonStream(stream);
            }
        }

        private static string GetAppSettingsResourceName()
        {
#if STAGING
            return "Mikaela.Prestamos.UI.appsettings.Staging.json";
#elif PRODUCTION
            return "Mikaela.Prestamos.UI.appsettings.Production.json";
#else
            return "Mikaela.Prestamos.UI.appsettings.json";
#endif
        }

        private static string ResolveApiBaseAddress(string configuredUrl)
        {
            // Android emulator: localhost from the host is 10.0.2.2 inside the emulator
            if (DeviceInfo.Platform == DevicePlatform.Android)
            {
                return configuredUrl.Replace("localhost", "10.0.2.2", StringComparison.OrdinalIgnoreCase)
                                    .Replace("127.0.0.1", "10.0.2.2", StringComparison.OrdinalIgnoreCase);
            }

            // iOS simulator and Windows use localhost directly
            return configuredUrl;
        }
    }
}
