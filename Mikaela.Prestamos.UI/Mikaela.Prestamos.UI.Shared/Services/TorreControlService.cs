using Microsoft.AspNetCore.SignalR.Client;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    public class TorreControlService : ITorreControlService
    {
        private readonly IApiService _api;
        private readonly ITorreControlTokenProvider _tokenProvider;
        private HubConnection? _connection;

        public TorreControlService(IApiService api, ITorreControlTokenProvider tokenProvider)
        {
            _api = api;
            _tokenProvider = tokenProvider;
        }

        public bool IsConnected => _connection?.State == HubConnectionState.Connected;

        public string? EstadoConexion => _connection?.State.ToString();

        public event Func<VisitaActivaDto, Task>? VisitaIniciada;
        public event Func<VisitaFinalizadaDto, Task>? VisitaFinalizada;
        public event Func<AlertaTorreDto, Task>? AlertaGeocerca;
        public event Func<AlertaTorreDto, Task>? AlertaVisitaProlongada;

        public Task<List<VisitaActivaDto>> GetVisitasActivasAsync() => _api.GetListAsync<VisitaActivaDto>("rutasvisita/activas");

        public Task<RecorridoRutaDto?> GetRecorridoAsync(Guid rutaId) => _api.GetAsync<RecorridoRutaDto>($"rutasvisita/{rutaId}/recorrido");

        public async Task<RutasEstadisticasDto> GetEstadisticasAsync()
        {
            return await _api.GetAsync<RutasEstadisticasDto>("rutasvisita/estadisticas") ?? new RutasEstadisticasDto();
        }

        public Task<List<ClienteMapaDto>> GetClientesMapaAsync() => _api.GetListAsync<ClienteMapaDto>("rutasvisita/clientes");

        public Task<List<VisitaMapaDto>> GetVisitasMapaAsync(DateOnly? desde, DateOnly? hasta, string? gestorId)
        {
            var parametros = new List<string>();
            if (desde.HasValue)
                parametros.Add($"desde={desde:yyyy-MM-dd}");
            if (hasta.HasValue)
                parametros.Add($"hasta={hasta:yyyy-MM-dd}");
            if (!string.IsNullOrWhiteSpace(gestorId))
                parametros.Add($"gestorId={Uri.EscapeDataString(gestorId)}");

            var endpoint = "rutasvisita/visitas";
            if (parametros.Count > 0)
                endpoint += "?" + string.Join("&", parametros);
            return _api.GetListAsync<VisitaMapaDto>(endpoint);
        }

        public Task<List<RutaDiaDto>> GetRutasPorDiaAsync(DateOnly fecha, string? gestorId)
        {
            var parametros = new List<string> { $"fecha={fecha:yyyy-MM-dd}" };
            if (!string.IsNullOrWhiteSpace(gestorId))
                parametros.Add($"gestorId={Uri.EscapeDataString(gestorId)}");
            return _api.GetListAsync<RutaDiaDto>($"rutasvisita/rutas-dia?{string.Join("&", parametros)}");
        }

        public async Task ConnectAsync()
        {
            if (_connection is not null)
            {
                if (_connection.State is HubConnectionState.Connected or HubConnectionState.Connecting)
                    return;
                await _connection.DisposeAsync();
                _connection = null;
            }

            var hubUrl = await _tokenProvider.GetHubUrlAsync();
            if (string.IsNullOrWhiteSpace(hubUrl))
                return;

            _connection = new HubConnectionBuilder()
                .WithUrl(hubUrl, options =>
                {
                    options.AccessTokenProvider = _tokenProvider.GetAccessTokenAsync;
                })
                .WithAutomaticReconnect()
                .Build();

            _connection.On<VisitaActivaDto>("VisitaIniciada", visita =>
            {
                if (VisitaIniciada is not null)
                    return VisitaIniciada(visita);
                return Task.CompletedTask;
            });

            _connection.On<VisitaFinalizadaDto>("VisitaFinalizada", visita =>
            {
                if (VisitaFinalizada is not null)
                    return VisitaFinalizada(visita);
                return Task.CompletedTask;
            });

            _connection.On<AlertaTorreDto>("AlertaGeocerca", alerta =>
            {
                if (AlertaGeocerca is not null)
                    return AlertaGeocerca(alerta);
                return Task.CompletedTask;
            });

            _connection.On<AlertaTorreDto>("AlertaVisitaProlongada", alerta =>
            {
                if (AlertaVisitaProlongada is not null)
                    return AlertaVisitaProlongada(alerta);
                return Task.CompletedTask;
            });

            await _connection.StartAsync();
        }

        public async Task DisconnectAsync()
        {
            if (_connection is null)
                return;
            await _connection.DisposeAsync();
            _connection = null;
        }
    }
}
