using DotNetEnv;
using Merakodesoft.Auth.ApiClient;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Mikaela.Prestamos.Api.Handlers;
using Mikaela.Prestamos.Api.Middlewares;
using Mikaela.Prestamos.Api.Services;
using Mikaela.Prestamos.Core.Application.DependencyInjection;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Application.Services;
using Mikaela.Prestamos.Core.Infrastructure.DependencyInjection;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;
using Mikaela.Prestamos.Api.Swagger;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

Env.Load();

builder.Configuration.AddEnvironmentVariables();

var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET");
var jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER");
var jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE");
var dbConnection = Environment.GetEnvironmentVariable("DB_CONNECTION");

builder.Services.AddInfrastructure(dbConnection!);
builder.Services.AddApplicationServices();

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
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSecret!)),
        NameClaimType = ClaimTypes.NameIdentifier,
        RoleClaimType = ClaimTypes.Role,
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAuthenticated", policy => policy.RequireAuthenticatedUser());

    var permissions = typeof(Mikaela.Prestamos.Api.Authorization.Permissions)
        .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly)
        .Where(f => f.FieldType == typeof(string))
        .Select(f => (string)f.GetValue(null)!);

    foreach (var permission in permissions)
    {
        options.AddPolicy(permission, policy =>
            policy.RequireAuthenticatedUser().RequireClaim("permission", permission));
    }
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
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

var corsOrigins = Environment.GetEnvironmentVariable("CORS_ORIGINS")?.Split(',', StringSplitOptions.RemoveEmptyEntries);
if (corsOrigins?.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowOrigins", policy =>
        {
            policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod();
        });
    });
}

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Mikaela.Prestamos API v1");
    options.DefaultModelsExpandDepth(-1);
    options.EnablePersistAuthorization();
});

if (corsOrigins?.Length > 0)
{
    app.UseCors("AllowOrigins");
}

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseMiddleware<TenantMiddleware>();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PrestamosDbContext>();

    var environment = (Environment.GetEnvironmentVariable("ENVIRONMENT") ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"))?.ToLowerInvariant();
    var dbRecreation = Environment.GetEnvironmentVariable("DB_RECREATION")?.ToLowerInvariant();

    if ((environment == "development" || environment == "qa") && dbRecreation == "true")
    {
        db.Database.EnsureDeleted();
        db.Database.Migrate();
    }
    else
    {
        db.Database.Migrate();
    }

    var runSeed = Environment.GetEnvironmentVariable("RUN_SEED")?.ToLowerInvariant() == "true";
    if (environment == "development" || runSeed)
    {
        DbInitializer.Initialize(db);
    }
}

app.Run();
