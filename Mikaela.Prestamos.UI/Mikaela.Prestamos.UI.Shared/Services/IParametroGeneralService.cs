using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IParametroGeneralService
    {
        Task<List<ParametroGeneralDto>> GetAllAsync();
        Task<ParametroGeneralDto?> GetByClaveAsync(string clave);
        Task<ParametroGeneralDto?> CreateAsync(CreateParametroRequest request);
        Task<ParametroGeneralDto?> UpdateAsync(string clave, UpdateParametroRequest request);
    }
}