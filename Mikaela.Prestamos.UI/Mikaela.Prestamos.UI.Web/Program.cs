using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.JSInterop;
using Mikaela.Prestamos.UI.Shared.Services;
using Mikaela.Prestamos.UI.Web.Components;
using Mikaela.Prestamos.UI.Web.Services;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

var prestamosApiUrl = builder.Configuration.GetValue<string>("PrestamosApi:Url") ?? "http://localhost:3031";

builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

builder.Services.AddSingleton<IFormFactor, FormFactor>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/api/auth/logout";
        options.AccessDeniedPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });

builder.Services.AddAuthorization();

builder.Services.AddControllers();

builder.Services.AddHttpClient("PrestamosApi", client =>
{
    client.BaseAddress = new Uri(prestamosApiUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddScoped<IAuthService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    var client = factory.CreateClient("PrestamosApi");
    var jsRuntime = sp.GetService<IJSRuntime>();
    return new Mikaela.Prestamos.UI.Web.Client.Services.AuthService(client, jsRuntime);
});

builder.Services.AddScoped<IMenuService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    var client = factory.CreateClient("PrestamosApi");
    return new Mikaela.Prestamos.UI.Web.Client.Services.MenuService(client);
});

builder.Services.AddScoped<IApiService>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    var client = factory.CreateClient("PrestamosApi");
    return new Mikaela.Prestamos.UI.Web.Client.Services.ApiService(client);
});

builder.Services.AddScoped<IClienteService, Mikaela.Prestamos.UI.Web.Client.Services.ClienteService>();
builder.Services.AddScoped<ISolicitudPrestamoService, Mikaela.Prestamos.UI.Web.Client.Services.SolicitudPrestamoService>();
builder.Services.AddScoped<ISolicitudCreditoService, Mikaela.Prestamos.UI.Web.Client.Services.SolicitudCreditoService>();
builder.Services.AddScoped<IPrestamoService, Mikaela.Prestamos.UI.Web.Client.Services.PrestamoService>();
builder.Services.AddScoped<IPagoService, Mikaela.Prestamos.UI.Web.Client.Services.PagoService>();
builder.Services.AddScoped<ITipoCambioService, Mikaela.Prestamos.UI.Web.Client.Services.TipoCambioService>();
builder.Services.AddScoped<IParametroGeneralService, Mikaela.Prestamos.UI.Web.Client.Services.ParametroGeneralService>();
builder.Services.AddScoped<IGestorCobranzaService, Mikaela.Prestamos.UI.Web.Client.Services.GestorCobranzaService>();
builder.Services.AddScoped<IGestionCobranzaService, Mikaela.Prestamos.UI.Web.Client.Services.GestionCobranzaService>();
builder.Services.AddScoped<IRutaVisitaService, Mikaela.Prestamos.UI.Web.Client.Services.RutaVisitaService>();
builder.Services.AddScoped<ICatalogoService, Mikaela.Prestamos.UI.Web.Client.Services.CatalogoService>();
builder.Services.AddScoped<IConsecutivoService, Mikaela.Prestamos.UI.Web.Client.Services.ConsecutivoService>();
builder.Services.AddScoped<ISeedService, Mikaela.Prestamos.UI.Web.Client.Services.SeedService>();
builder.Services.AddScoped<IAdminUserService, Mikaela.Prestamos.UI.Web.Client.Services.AdminUserService>();
builder.Services.AddScoped<IAdminRoleService, Mikaela.Prestamos.UI.Web.Client.Services.AdminRoleService>();
builder.Services.AddScoped<IAdminPermissionService, Mikaela.Prestamos.UI.Web.Client.Services.AdminPermissionService>();
builder.Services.AddScoped<IAdminTenantService, Mikaela.Prestamos.UI.Web.Client.Services.AdminTenantService>();
builder.Services.AddScoped<IAdminClasificacionService, Mikaela.Prestamos.UI.Web.Client.Services.AdminClasificacionService>();
builder.Services.AddScoped<IAdminDashboardService, Mikaela.Prestamos.UI.Web.Client.Services.AdminDashboardService>();

builder.Services.AddMudServices();

var app = builder.Build();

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
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(
        typeof(Mikaela.Prestamos.UI.Shared._Imports).Assembly,
        typeof(Mikaela.Prestamos.UI.Web.Client._Imports).Assembly);

app.MapControllers();

app.Run();
