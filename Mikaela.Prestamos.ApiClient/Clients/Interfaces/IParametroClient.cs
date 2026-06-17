using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.Core.Domain.Entities;

namespace Mikaela.Prestamos.ApiClient.Clients.Interfaces
{
    public interface IParametroClient
    {
        Task<ApiResponse<List<ParametroGeneral>>> GetAllAsync(CancellationToken ct = default);
        Task<ApiResponse<ParametroGeneral>> GetByClaveAsync(string clave, CancellationToken ct = default);
        Task<ApiResponse<ParametroGeneral>> CreateAsync(ParametroGeneral request, CancellationToken ct = default);
        Task<ApiResponse<ParametroGeneral>> UpdateAsync(string clave, ParametroGeneral request, CancellationToken ct = default);
    }
}