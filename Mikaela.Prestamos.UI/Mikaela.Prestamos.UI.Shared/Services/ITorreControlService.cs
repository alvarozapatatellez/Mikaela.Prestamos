using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ITorreControlService
    {
        bool IsConnected { get; }
        string? EstadoConexion { get; }

        event Func<VisitaActivaDto, Task>? VisitaIniciada;
        event Func<VisitaFinalizadaDto, Task>? VisitaFinalizada;
        event Func<AlertaTorreDto, Task>? AlertaGeocerca;
        event Func<AlertaTorreDto, Task>? AlertaVisitaProlongada;

        Task<List<VisitaActivaDto>> GetVisitasActivasAsync();
        Task<RecorridoRutaDto?> GetRecorridoAsync(Guid rutaId);
        Task<RutasEstadisticasDto> GetEstadisticasAsync();
        Task<List<ClienteMapaDto>> GetClientesMapaAsync();
        Task<List<VisitaMapaDto>> GetVisitasMapaAsync(DateOnly? desde, DateOnly? hasta, string? gestorId);
        Task<List<RutaDiaDto>> GetRutasPorDiaAsync(DateOnly fecha, string? gestorId);
        Task ConnectAsync();
        Task DisconnectAsync();
    }
}
