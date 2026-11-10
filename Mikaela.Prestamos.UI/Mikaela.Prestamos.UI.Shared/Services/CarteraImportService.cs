using System.Collections.Generic;
using System.Threading.Tasks;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ICarteraImportService
    {
        Task<CarteraImportResultDto?> ValidarAsync(byte[] archivo, string fileName);
        Task<CarteraImportResultDto?> ImportarAsync(byte[] archivo, string fileName);
        Task<List<CarteraGestorDisponibleDto>?> ObtenerGestoresAsync();
    }

    public class CarteraImportService : ICarteraImportService
    {
        private readonly IApiService _api;
        public CarteraImportService(IApiService api) => _api = api;

        public Task<CarteraImportResultDto?> ValidarAsync(byte[] archivo, string fileName)
            => _api.UploadFileAsync<CarteraImportResultDto>("cartera/validar", archivo, fileName);
        public Task<CarteraImportResultDto?> ImportarAsync(byte[] archivo, string fileName)
            => _api.UploadFileAsync<CarteraImportResultDto>("cartera/importar", archivo, fileName);

        public async Task<List<CarteraGestorDisponibleDto>?> ObtenerGestoresAsync()
            => await _api.GetAsync<List<CarteraGestorDisponibleDto>>("cartera/gestores");
    }
}
