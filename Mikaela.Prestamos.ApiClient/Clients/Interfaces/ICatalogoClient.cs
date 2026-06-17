using Mikaela.Prestamos.ApiClient.DTOs;

namespace Mikaela.Prestamos.ApiClient.Clients.Interfaces
{
    public interface ICatalogoClient
    {
        Task<ApiResponse<List<T>>> GetAllAsync<T>(string catalogo, CancellationToken ct = default);
    }
}