using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.Core.Infrastructure.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Services;

namespace Mikaela.Prestamos.Core.Infrastructure.Services
{
    /// <summary>
    /// Consulta a Auth si el tenant ya tiene una BD dedicada activa para el producto
    /// "prestamos" y devuelve su connection string. Si no tiene, o si Auth no responde,
    /// devuelve null y el tenant sigue trabajando en la base compartida.
    ///
    /// La llamada es interna (header X-Internal-Key): por eso NO se expone ningun endpoint
    /// con las credenciales de la BD dedicada hacia el navegador.
    /// </summary>
    public class AuthApiTenantConnectionResolver : ITenantConnectionResolver
    {
        /// <summary>Producto cuyas bases dedicadas gestiona este servicio.</summary>
        public const string ProductCode = "prestamos";

        /// <summary>Tiempo que se recuerda que el tenant NO tiene BD dedicada.</summary>
        private static readonly TimeSpan SinDedicadaTtl = TimeSpan.FromMinutes(5);

        /// <summary>
        /// Si Auth no responde se cachea menos tiempo: asi no se golpea a Auth en cada
        /// request, pero una BD recien aprovisionada se detecta rapido.
        /// </summary>
        private static readonly TimeSpan ErrorTtl = TimeSpan.FromSeconds(30);

        private static readonly TimeSpan ConDedicadaTtl = TimeSpan.FromMinutes(5);

        private readonly HttpClient _httpClient;
        private readonly TenantConnectionCache _cache;
        private readonly ILogger<AuthApiTenantConnectionResolver> _logger;

        public AuthApiTenantConnectionResolver(
            HttpClient httpClient,
            TenantConnectionCache cache,
            ILogger<AuthApiTenantConnectionResolver> logger)
        {
            _httpClient = httpClient;
            _cache = cache;
            _logger = logger;
        }

        public async Task<string?> GetDedicatedConnectionAsync(Guid tenantId, CancellationToken cancellationToken = default)
        {
            if (tenantId == Guid.Empty)
                return null;

            if (_cache.TryGet(tenantId, out var cached))
                return cached;

            try
            {
                var url = $"/api/internal/tenant-databases/connection?tenantId={tenantId}&productCode={ProductCode}";
                using var response = await _httpClient.GetAsync(url, cancellationToken);

                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    _cache.Set(tenantId, null, SinDedicadaTtl);
                    return null;
                }

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Auth API respondio {StatusCode} al buscar la BD dedicada del tenant {TenantId}", response.StatusCode, tenantId);
                    _cache.Set(tenantId, null, ErrorTtl);
                    return null;
                }

                var info = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);

                var connectionString = BuildConnectionString(info);
                if (connectionString is null)
                {
                    _logger.LogWarning("Auth API devolvio una BD dedicada incompleta para el tenant {TenantId}", tenantId);
                    _cache.Set(tenantId, null, ErrorTtl);
                    return null;
                }

                _logger.LogInformation("Tenant {TenantId} usa su BD dedicada {Database}", tenantId, GetString(info, "databaseName"));
                _cache.Set(tenantId, connectionString, ConDedicadaTtl);
                return connectionString;
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
            {
                // Nunca se lanza aqui: un fallo de Auth no debe tumbar las peticiones del tenant,
                // solo se sigue en la base compartida.
                _logger.LogError(ex, "No se pudo consultar a Auth la BD dedicada del tenant {TenantId}; se usara la base compartida", tenantId);
                _cache.Set(tenantId, null, ErrorTtl);
                return null;
            }
        }

        public void Invalidate() => _cache.Invalidate();

        private static string? BuildConnectionString(JsonElement info)
        {
            var database = GetString(info, "databaseName");
            var host = GetString(info, "host");
            var username = GetString(info, "username");
            var password = GetString(info, "password");
            var port = info.TryGetProperty("port", out var p) && p.ValueKind == JsonValueKind.Number ? p.GetInt32() : 5432;

            if (string.IsNullOrWhiteSpace(database) || string.IsNullOrWhiteSpace(host) ||
                string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            {
                return null;
            }

            return $"Host={host};Port={port};Database={database};Username={username};Password={password}";
        }

        private static string? GetString(JsonElement element, string property) =>
            element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
    }
}
