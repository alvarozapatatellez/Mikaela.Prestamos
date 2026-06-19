using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Mikaela.Prestamos.UI.Shared.Services;
using Mikaela.Prestamos.UI.Web.Client.Services;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddSingleton<IFormFactor, FormFactor>();
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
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
builder.Services.AddScoped<IGestionCobranzaService, GestionCobranzaService>();
builder.Services.AddScoped<IRutaVisitaService, RutaVisitaService>();
builder.Services.AddScoped<ICatalogoService, CatalogoService>();
builder.Services.AddScoped<IConsecutivoService, ConsecutivoService>();
builder.Services.AddScoped<ISeedService, SeedService>();
builder.Services.AddScoped<IAdminUserService, AdminUserService>();
builder.Services.AddScoped<IAdminRoleService, AdminRoleService>();
builder.Services.AddScoped<IAdminPermissionService, AdminPermissionService>();
builder.Services.AddScoped<IAdminTenantService, AdminTenantService>();
            builder.Services.AddScoped<IAdminClasificacionService, AdminClasificacionService>();
            builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
builder.Services.AddScoped<CookieAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CookieAuthenticationStateProvider>());
builder.Services.AddAuthorizationCore();
builder.Services.AddMudServices();

await builder.Build().RunAsync();
