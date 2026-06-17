using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.Core.Application.Interfaces;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class TipoCambioApiDto
    {
        public Guid MonedaOrigenId { get; set; }
        public string MonedaOrigenCodigo { get; set; } = string.Empty;
        public Guid MonedaDestinoId { get; set; }
        public string MonedaDestinoCodigo { get; set; } = string.Empty;
        public decimal Tasa { get; set; }
    }

    public class AuthApiTipoCambioResponse<T>
    {
        public T Data { get; set; } = default!;
        public int Code { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class AuthApiTipoCambioProvider : ITipoCambioProvider
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<AuthApiTipoCambioProvider> _logger;

        public AuthApiTipoCambioProvider(HttpClient httpClient, ILogger<AuthApiTipoCambioProvider> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<TipoCambioResult> GetTasaAsync(Guid monedaOrigenId, Guid monedaDestinoId, Guid tenantId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"/api/catalogos/tipos-cambio");
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Auth API respondio con {StatusCode} al consultar tipos de cambio", response.StatusCode);
                    throw new InvalidOperationException("No se pudo obtener tipos de cambio desde Auth API");
                }

                var result = await response.Content.ReadFromJsonAsync<AuthApiTipoCambioResponse<List<TipoCambioApiDto>>>();
                var tasas = result?.Data;

                if (tasas == null || tasas.Count == 0)
                    throw new InvalidOperationException("Auth API no devolvio tipos de cambio");

                var tasaDirecta = tasas.FirstOrDefault(t =>
                    t.MonedaOrigenId == monedaOrigenId && t.MonedaDestinoId == monedaDestinoId);

                if (tasaDirecta != null)
                    return new TipoCambioResult { Tasa = tasaDirecta.Tasa, Fuente = "auth-api" };

                var monedaBase = tasas.FirstOrDefault(t => t.MonedaOrigenCodigo == "USD");
                if (monedaBase != null)
                {
                    var tasaOrigenBase = tasas.FirstOrDefault(t =>
                        t.MonedaOrigenId == monedaOrigenId && t.MonedaDestinoId == monedaBase.MonedaDestinoId);

                    var tasaBaseDestino = tasas.FirstOrDefault(t =>
                        t.MonedaOrigenId == monedaBase.MonedaOrigenId && t.MonedaDestinoId == monedaDestinoId);

                    if (tasaOrigenBase != null && tasaBaseDestino != null)
                        return new TipoCambioResult { Tasa = tasaOrigenBase.Tasa * tasaBaseDestino.Tasa, Fuente = "auth-api-indirecta" };
                }

                throw new InvalidOperationException($"No se encontro tasa de {monedaOrigenId} a {monedaDestinoId} en Auth API");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Error de conexion con Auth API");
                throw new InvalidOperationException("No se pudo conectar con Auth API para obtener tipos de cambio", ex);
            }
        }
    }
}
