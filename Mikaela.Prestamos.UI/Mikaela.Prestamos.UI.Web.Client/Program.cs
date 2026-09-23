using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Mikaela.Prestamos.UI.Shared.Authorization;
using Mikaela.Prestamos.UI.Shared.Services;
using Mikaela.Prestamos.UI.Web.Client.Handler;
using Mikaela.Prestamos.UI.Web.Client.Services;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// 1. Registrar el Handler como Transient
builder.Services.AddTransient<CookieCredentialsHandler>();

// 2. Configurar el HttpClient del cliente para que pase por el Handler
builder.Services.AddScoped(sp =>
{
    var handler = sp.GetRequiredService<CookieCredentialsHandler>();
    handler.InnerHandler = new HttpClientHandler();

    return new HttpClient(handler)
    {
        BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
    };
});

builder.Services.AddSingleton<IFormFactor, FormFactor>();
builder.Services.AddSingleton<IAppInfoService, WebAppInfoService>();
builder.Services.AddSingleton<IThemeService, WebThemeService>();
builder.Services.AddSingleton<ISesionExpiradaNotifier, SesionExpiradaNotifier>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<IApiService, ApiService>();
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<ISolicitudPrestamoService, SolicitudPrestamoService>();
builder.Services.AddScoped<ISolicitudCreditoService, SolicitudCreditoService>();
builder.Services.AddScoped<IPrestamoService, PrestamoService>();
builder.Services.AddScoped<IPagoService, PagoService>();
builder.Services.AddScoped<ITipoCambioService, TipoCambioService>();
builder.Services.AddScoped<IParametroGeneralService, ParametroGeneralService>();
builder.Services.AddScoped<IGestorCobranzaService, GestorCobranzaService>();
builder.Services.AddScoped<ICarteraImportService, CarteraImportService>();
            builder.Services.AddScoped<ICarteraReportesService, CarteraReportesService>();
builder.Services.AddScoped<IGestionCobranzaService, GestionCobranzaService>();
builder.Services.AddScoped<IGestionClienteService, GestionClienteService>();
builder.Services.AddScoped<IRutaVisitaService, RutaVisitaService>();
builder.Services.AddScoped<IArchivoService, ArchivoService>();
builder.Services.AddScoped<ICatalogoService, CatalogoService>();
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
builder.Services.AddScoped<INotificacionService, NotificacionService>();
builder.Services.AddScoped<ITorreControlService, TorreControlService>();
builder.Services.AddScoped<ITorreControlTokenProvider, TorreControlTokenProvider>();
builder.Services.AddSingleton<IOfflineSyncService, NoOpOfflineSyncService>();
builder.Services.AddScoped<IGestorModeService, GestorModeService>();
builder.Services.AddScoped<IGestorDashboardService, NoOpGestorDashboardService>();
builder.Services.AddScoped<IGestorActividadService, NoOpGestorActividadService>();
builder.Services.AddScoped<IProspectoService, NoOpProspectoService>();
builder.Services.AddScoped<ILocalizacionService, NoOpLocalizacionService>();
builder.Services.AddScoped<ICapturaFotoService, NoOpCapturaFotoService>();
builder.Services.AddScoped<IRegistroGestionService, RegistroGestionService>();
builder.Services.AddScoped<ICierreDiarioService, CierreDiarioService>();
builder.Services.AddScoped<INavegacionService, WebNavegacionService>();
builder.Services.AddScoped<IGpsService, WebGpsService>();
builder.Services.AddSingleton<IImpresionService, NoOpImpresionService>();
builder.Services.AddSingleton<ICompartirArchivoService, NoOpCompartirArchivoService>();
builder.Services.AddScoped<IConexionService, WebConexionService>();
builder.Services.AddScoped<ISolicitudGestorService, WebSolicitudGestorService>();
builder.Services.AddScoped<CookieAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CookieAuthenticationStateProvider>());
builder.Services.AddAuthorizationCore();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, DynamicPermissionAuthorizationPolicyProvider>();
builder.Services.AddMudServices();

await builder.Build().RunAsync();
