using DotNetEnv;
using Merakodesoft.Auth.ApiClient;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Mikaela.Prestamos.Api.Authorization;
using Mikaela.Prestamos.Api.Handlers;
using Mikaela.Prestamos.Api.Hubs;
using Mikaela.Prestamos.Api.Middlewares;
using Mikaela.Prestamos.Api.Services;
using Mikaela.Prestamos.Core.Application.DependencyInjection;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Application.Services;
using Mikaela.Prestamos.Core.Infrastructure.DependencyInjection;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Core.Infrastructure.Services;
using Mikaela.Prestamos.Api.Swagger;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Forwarded Headers para que la API detecte el esquema HTTPS original cuando Traefik termina TLS.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.ForwardLimit = null;
});

Env.Load();

builder.Configuration.AddEnvironmentVariables();

var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET");
var jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER");
var jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE");
var dbConnection = Environment.GetEnvironmentVariable("DB_CONNECTION");

Console.WriteLine($"[JWT] Issuer: {jwtIssuer}");
Console.WriteLine($"[JWT] Audience: {jwtAudience}");
Console.WriteLine($"[JWT] Also accepting: merakodesoft.auth.api");

builder.Services.AddInfrastructure(dbConnection!);
builder.Services.AddApplicationServices();
builder.Services.AddGarageFileStorage(builder.Configuration);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudiences =
        [
            jwtAudience,
            "merakodesoft.auth.api"
        ],
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSecret!)),
        NameClaimType = ClaimTypes.NameIdentifier,
        RoleClaimType = ClaimTypes.Role,
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            // SignalR no puede enviar el header Authorization, así que el token
            // viaja en el query string access_token para las conexiones del hub.
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAuthenticated", policy => policy.RequireAuthenticatedUser());
});
builder.Services.AddSingleton<IAuthorizationPolicyProvider, DynamicPermissionAuthorizationPolicyProvider>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();
builder.Services.AddScoped<IGestorDirectorio, GestorDirectorio>();
builder.Services.AddTransient<ForwardTokenHandler>();

var authApiUrl = Environment.GetEnvironmentVariable("AUTH_API_URL") ?? "http://localhost:3030";
builder.Services.AddHttpClient<IAuthApiClient, AuthApiClient>(client =>
{
    client.BaseAddress = new Uri(authApiUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
}).AddHttpMessageHandler<ForwardTokenHandler>();

builder.Services.AddHttpClient("AuthApi", client =>
{
    client.BaseAddress = new Uri(authApiUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
}).AddHttpMessageHandler<ForwardTokenHandler>();

builder.Services.AddHttpClient<AuthApiTipoCambioProvider>(client =>
{
    client.BaseAddress = new Uri(authApiUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<ForwardTokenHandler>();

builder.Services.AddHttpClient<AuthApiPaisProvider>()
    .ConfigureHttpClient(client =>
    {
        client.BaseAddress = new Uri(authApiUrl);
        client.Timeout = TimeSpan.FromSeconds(10);
    })
    .AddHttpMessageHandler<ForwardTokenHandler>();

builder.Services.AddScoped<IAuthPaisProvider>(sp => sp.GetRequiredService<AuthApiPaisProvider>());

builder.Services.AddHttpClient<AuthApiSubscriptionLimitService>(client =>
{
    client.BaseAddress = new Uri(authApiUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<ForwardTokenHandler>();

builder.Services.AddScoped<ISubscriptionLimitService>(sp => sp.GetRequiredService<AuthApiSubscriptionLimitService>());

// Llamadas internas a Auth (sin token de usuario, con X-Internal-Key): resolver la BD
// dedicada del tenant y ejecutar el aprovisionamiento. El header lo agrega el cliente.
var internalApiKey = Environment.GetEnvironmentVariable("INTERNAL_API_KEY");
builder.Services.AddHttpClient<AuthApiTenantConnectionResolver>(client =>
{
    client.BaseAddress = new Uri(authApiUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
    if (!string.IsNullOrWhiteSpace(internalApiKey))
        client.DefaultRequestHeaders.Add("X-Internal-Key", internalApiKey);
});

builder.Services.AddScoped<ITenantConnectionResolver>(sp => sp.GetRequiredService<AuthApiTenantConnectionResolver>());

// El aprovisionamiento de la BD dedicada lo ejecuta Prestamos (tiene el esquema y los
// datos) cuando Auth se lo pide por la API interna.
builder.Services.AddScoped<ITenantDatabaseProvisioner, TenantDatabaseProvisioner>();

builder.Services.AddHostedService<SolicitudVencimientoBackgroundService>();
builder.Services.AddHostedService<MoraBackgroundService>();
builder.Services.AddHostedService<RutaCobroBackgroundService>();
builder.Services.AddHostedService<VisitaProlongadaBackgroundService>();

builder.Services.AddScoped<IVisitaEventoPublisher, SignalRVisitaEventoPublisher>();
builder.Services.AddSignalR();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Mikaela.Prestamos API", Version = "v1" });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header usando el esquema Bearer. Ingrese: Bearer [token]",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    options.AddSecurityRequirement(_ => new FixedSecurityRequirement("Bearer"));

    options.DocumentFilter<Mikaela.Prestamos.Api.Swagger.SecurityDocumentFilter>();
});

var corsOriginsEnv = Environment.GetEnvironmentVariable("CORS_ORIGINS") ?? string.Empty;
var mauiOrigins = new[] { "https://0.0.0.0/", "https://localhost/", "app://localhost" };
var corsOrigins = corsOriginsEnv
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .Where(s => !string.IsNullOrWhiteSpace(s))
    .Concat(mauiOrigins)
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

var allowCredentials = (Environment.GetEnvironmentVariable("CORS_ALLOW_CREDENTIALS") ?? "false").ToLowerInvariant() == "true";

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazor", policy =>
    {
        if (corsOrigins.Length == 0)
        {
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
        }
        else
        {
            policy.SetIsOriginAllowed(origin =>
            {
                if (string.IsNullOrWhiteSpace(origin)) return false;
                if (corsOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)) return true;
                try
                {
                    var uri = new Uri(origin);
                    if (uri.IsLoopback) return true;
                }
                catch { }
                return false;
            })
            .AllowAnyHeader()
            .AllowAnyMethod();

            if (allowCredentials) policy.AllowCredentials();
        }
    });

    options.AddPolicy("AllowPublic", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseForwardedHeaders();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Mikaela.Prestamos API v1");
    options.DefaultModelsExpandDepth(-1);
    options.EnablePersistAuthorization();
});

app.UseCors("AllowBlazor");

app.UseMiddleware<GlobalExceptionMiddleware>();
// No usar UseHttpsRedirection ni HSTS: Traefik termina TLS y se comunica por HTTP con el contenedor.

// Las rutas internas (/api/internal*) las invoca Auth con X-Internal-Key y sin token de
// usuario. Se validan antes de la autenticacion para que un secret mal configurado no
// las deje abiertas.
app.UseMiddleware<InternalApiKeyMiddleware>();

app.UseAuthentication();
app.UseMiddleware<TenantMiddleware>();
app.UseAuthorization();
app.MapControllers();
app.MapHub<VisitaHub>("/hubs/visitas");

// En producción y staging NO se usa EnsureCreated; las migraciones se aplican desde el pipeline de despliegue (deploy-production.yml / deploy-staging.yml).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PrestamosDbContext>();

    var environment = (Environment.GetEnvironmentVariable("ENVIRONMENT") ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"))?.ToLowerInvariant();

    if (environment == "production" || environment == "staging")
    {
        var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("Program.DBInit");
        logger.LogInformation("{Environment} environment detected. Skipping EnsureCreated; database migrations are applied by the deployment pipeline.", environment);

        // En producción el seed solo corre si RUN_SEED=true (útil para el primer despliegue).
        var runSeed = Environment.GetEnvironmentVariable("RUN_SEED")?.ToLowerInvariant();
        if (runSeed == "true")
        {
            logger.LogInformation("Running seed with RUN_SEED=true (environment={Environment}).", environment);
            try
            {
                DbInitializer.Initialize(db);

                // Datos demo del tenant "Prestamos Mikaela" (solo staging).
                if (environment == "staging")
                {
                    DemoDataSeeder.Seed(db);
                }

                logger.LogInformation("Seed completed successfully.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Seed failed in production.");
            }
        }
    }
    else
    {
        var dbRecreation = Environment.GetEnvironmentVariable("DB_RECREATION")?.ToLowerInvariant();

        if ((environment == "development" || environment == "qa" || environment == "staging") && dbRecreation == "true")
        {
            db.Database.EnsureDeleted();
        }

        db.Database.EnsureCreated();

        var runSeed = Environment.GetEnvironmentVariable("RUN_SEED")?.ToLowerInvariant();
        var shouldSeed = runSeed == "true" || ((environment == "development" || environment == "staging") && runSeed != "false");
        if (shouldSeed)
        {
            DbInitializer.Initialize(db);

            // Datos demo del tenant "Prestamos Mikaela" (solo desarrollo).
            if (environment == "development" || environment == "staging")
            {
                DemoDataSeeder.Seed(db);
            }
        }
    }
}

app.Run();
