using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.ApiClient.Clients.Interfaces;
using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.ApiClient.Exceptions;
using Mikaela.Prestamos.ApiClient.Extensions;

namespace Mikaela.Prestamos.ApiClient.Clients.Implementations
{
    public class CatalogoClient : ICatalogoClient
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public CatalogoClient(HttpClient http) => _http = http;

        public async Task<ApiResponse<List<T>>> GetAllAsync<T>(string catalogo, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/catalogos/{catalogo}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener catálogo");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<T>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }
    }
}