using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.ApiClient.Clients.Interfaces;
using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.ApiClient.Exceptions;
using Mikaela.Prestamos.ApiClient.Extensions;
using Mikaela.Prestamos.Core.Application.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Implementations
{
    public class ClienteClient : IClienteClient
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

        public ClienteClient(HttpClient http) => _http = http;

        public async Task<ApiResponse<List<ClienteDto>>> GetAllAsync(CancellationToken ct = default)
        {
            var response = await _http.GetAsync("api/clientes", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener clientes");
            return await response.Content.ReadFromJsonAsync<ApiResponse<List<ClienteDto>>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<ClienteDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.GetAsync($"api/clientes/{id}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al obtener cliente");
            return await response.Content.ReadFromJsonAsync<ApiResponse<ClienteDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<ClienteDto>> CreateAsync(CreateClienteRequest request, CancellationToken ct = default)
        {
            var response = await _http.PostAsJsonAsync("api/clientes", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al crear cliente");
            return await response.Content.ReadFromJsonAsync<ApiResponse<ClienteDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse<ClienteDto>> UpdateAsync(Guid id, UpdateClienteRequest request, CancellationToken ct = default)
        {
            var response = await _http.PutAsJsonAsync($"api/clientes/{id}", request, ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al actualizar cliente");
            return await response.Content.ReadFromJsonAsync<ApiResponse<ClienteDto>>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }

        public async Task<ApiResponse> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            var response = await _http.DeleteAsync($"api/clientes/{id}", ct);
            if (!response.IsSuccessStatusCode) throw await response.ToApiExceptionAsync("Error al eliminar cliente");
            return await response.Content.ReadFromJsonAsync<ApiResponse>(_json, ct)
                ?? throw new ApiException("Respuesta inválida");
        }
    }
}