using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.JSInterop;
using Mikaela.Prestamos.UI.Shared.Authorization;
using Mikaela.Prestamos.UI.Shared.Services;
using Mikaela.Prestamos.UI.Web.Components;
using Mikaela.Prestamos.UI.Web.Services;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// Lectura de URLs para ambos microservicios con fallback para compatibilidad
var authApiUrl = builder.Configuration["AuthApi:BaseAddress"]
                 ?? builder.Configuration["AuthApi:Url"]
                 ?? "http://localhost:5000";

var prestamosApiUrl = builder.Configuration["PrestamosApi:BaseAddress"]
                     ?? builder.Configuration["PrestamosApi:Url"]
                     ?? "http://localhost:3031";

// 1. Configuración de Forwarded Headers para Traefik / Reverse Proxy HTTPS
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.ForwardLimit = null;
});

builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

builder.Services.AddSingleton<IFormFactor, FormFactor>();
builder.Services.AddSingleton<IThemeService, WebThemeService>();
builder.Services.AddSingleton<IAppInfoService, WebAppInfoService>();

// 2. Configuración de autenticación por Cookie
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/api/auth/logout";
        options.AccessDeniedPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
    });

builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, DynamicPermissionAuthorizationPolicyProvider>();
builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ServerAccessTokenStore>();

// 3. Registrar HttpClient para Microservicio Central de Autenticación
builder.Services.AddHttpClient("AuthApi", client =>
{
    client.BaseAddress = new Uri(authApiUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

// 4. Registrar HttpClient para Microservicio de Préstamos (Negocio)
builder.Services.AddHttpClient("PrestamosApi", client =>
{
    client.BaseAddress = new Uri(prestamosApiUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Cliente local para prerenderizado: apunta al mismo servidor UI para reutilizar AuthController/ProxyController.
var localApiUrl = (Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://+:8080")
    .Split(';', StringSplitOptions.RemoveEmptyEntries)
    .First()
    .Replace("http://+", "http://localhost")
    .Replace("https://+", "https://localhost");

builder.Services.AddHttpClient("LocalApi", client =>
{
    client.BaseAddress = new Uri(localApiUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Services que usan Auth Central
builder.Services.AddScoped<IAuthService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    var client = factory.CreateClient("LocalApi");
    var jsRuntime = sp.GetService<IJSRuntime>();
    return new Mikaela.Prestamos.UI.Shared.Services.AuthService(client, jsRuntime);
});

// Services que usan la API de Negocio (PrestamosApi)
builder.Services.AddScoped<IMenuService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    var client = factory.CreateClient("LocalApi");
    return new Mikaela.Prestamos.UI.Shared.Services.MenuService(client);
});

builder.Services.AddScoped<IApiService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    var client = factory.CreateClient("LocalApi");
    return new Mikaela.Prestamos.UI.Shared.Services.ApiService(client);
});

builder.Services.AddScoped<IClienteService, Mikaela.Prestamos.UI.Shared.Services.ClienteService>();
builder.Services.AddScoped<ISolicitudPrestamoService, Mikaela.Prestamos.UI.Shared.Services.SolicitudPrestamoService>();
builder.Services.AddScoped<ISolicitudCreditoService, Mikaela.Prestamos.UI.Shared.Services.SolicitudCreditoService>();
builder.Services.AddScoped<IPrestamoService, Mikaela.Prestamos.UI.Shared.Services.PrestamoService>();
builder.Services.AddScoped<IPagoService, Mikaela.Prestamos.UI.Shared.Services.PagoService>();
builder.Services.AddScoped<ITipoCambioService, Mikaela.Prestamos.UI.Shared.Services.TipoCambioService>();
builder.Services.AddScoped<IParametroGeneralService, Mikaela.Prestamos.UI.Shared.Services.ParametroGeneralService>();
builder.Services.AddScoped<IGestorCobranzaService, Mikaela.Prestamos.UI.Shared.Services.GestorCobranzaService>();
builder.Services.AddScoped<ICarteraImportService, Mikaela.Prestamos.UI.Shared.Services.CarteraImportService>();
builder.Services.AddScoped<IGestionCobranzaService, Mikaela.Prestamos.UI.Shared.Services.GestionCobranzaService>();
builder.Services.AddScoped<IRutaVisitaService, Mikaela.Prestamos.UI.Shared.Services.RutaVisitaService>();
  builder.Services.AddScoped<IArchivoService, Mikaela.Prestamos.UI.Shared.Services.ArchivoService>();
builder.Services.AddScoped<ICatalogoService, Mikaela.Prestamos.UI.Shared.Services.CatalogoService>();
builder.Services.AddScoped<ISimuladorService, Mikaela.Prestamos.UI.Shared.Services.SimuladorService>();
builder.Services.AddScoped<IConsecutivoService, Mikaela.Prestamos.UI.Shared.Services.ConsecutivoService>();
builder.Services.AddScoped<ISeedService, Mikaela.Prestamos.UI.Shared.Services.SeedService>();
builder.Services.AddScoped<IAdminUserService, Mikaela.Prestamos.UI.Shared.Services.AdminUserService>();
builder.Services.AddScoped<IAdminRoleService, Mikaela.Prestamos.UI.Shared.Services.AdminRoleService>();
builder.Services.AddScoped<IAdminPermissionService, Mikaela.Prestamos.UI.Shared.Services.AdminPermissionService>();
builder.Services.AddScoped<IAdminTenantService, Mikaela.Prestamos.UI.Shared.Services.AdminTenantService>();
builder.Services.AddScoped<IAdminClasificacionService, Mikaela.Prestamos.UI.Shared.Services.AdminClasificacionService>();
builder.Services.AddScoped<IActividadesService, Mikaela.Prestamos.UI.Shared.Services.ActividadesService>();
builder.Services.AddScoped<IAdminReglaNegocioService, Mikaela.Prestamos.UI.Shared.Services.AdminReglaNegocioService>();
builder.Services.AddScoped<IAdminDashboardService, Mikaela.Prestamos.UI.Shared.Services.AdminDashboardService>();
builder.Services.AddScoped<ISupervisorGestorService, Mikaela.Prestamos.UI.Shared.Services.SupervisorGestorService>();
builder.Services.AddScoped<ISupervisorService, Mikaela.Prestamos.UI.Shared.Services.SupervisorService>();
builder.Services.AddScoped<IContratoTemplateService, Mikaela.Prestamos.UI.Shared.Services.ContratoTemplateService>();
builder.Services.AddScoped<INotificacionService, Mikaela.Prestamos.UI.Shared.Services.NotificacionService>();
builder.Services.AddScoped<ITorreControlService, Mikaela.Prestamos.UI.Shared.Services.TorreControlService>();
builder.Services.AddScoped<ITorreControlTokenProvider, CookieTorreControlTokenProvider>();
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
builder.Services.AddHttpContextAccessor();
builder.Services.AddMudServices();

var app = builder.Build();

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Registrar controladores ANTES de componentes Blazor para evitar que el fallback de Razor intercepte rutas de API.
app.MapControllers();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(
        typeof(Mikaela.Prestamos.UI.Shared._Imports).Assembly,
        typeof(Mikaela.Prestamos.UI.Web.Client._Imports).Assembly);

app.Run();