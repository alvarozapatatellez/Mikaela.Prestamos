using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.ApiClient.Clients.Interfaces;
using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.ApiClient.Exceptions;
using Mikaela.Prestamos.ApiClient.Extensions;
using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.ApiClient.Clients.Implementations
{
    public class ParametroClient : IParametroClient
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public ParametroClient(HttpClient http) => _http = http;

        public async Task<ApiResponse<List<ParametroGeneral>>> GetAllAsync(CancellationToken ct = default)
        {
            var response = await _http.GetAsync("api/parametros", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener parámetros");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<ParametroGeneral>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<ParametroGeneral>> GetByClaveAsync(string clave, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/parametros/{clave}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener parámetro");
            return await response.Content.ReadFromJsonAsync<ApiResponse<ParametroGeneral>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<ParametroGeneral>> CreateAsync(ParametroGeneral request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync("api/parametros", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al crear parámetro");
            return await response.Content.ReadFromJsonAsync<ApiResponse<ParametroGeneral>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<ParametroGeneral>> UpdateAsync(string clave, ParametroGeneral request, CancellationToken ct = default)
        {
            var response = await _http.PutAsJsonAsync($"api/parametros/{clave}", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al actualizar parámetro");
            return await response.Content.ReadFromJsonAsync<ApiResponse<ParametroGeneral>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }
    }
}