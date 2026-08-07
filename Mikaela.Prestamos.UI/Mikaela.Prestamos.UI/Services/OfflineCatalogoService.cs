using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;
using System.Text.Json;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Decorador de ICatalogoService para MAUI. Usa caché SQLite cuando no hay red.
    /// </summary>
    public class OfflineCatalogoService : ICatalogoService
    {
        private readonly CatalogoService _api;
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IConnectivityMonitor _connectivity;

        public OfflineCatalogoService(
            CatalogoService api,
            IDbContextFactory<LocalDbContext> dbFactory,
            IConnectivityMonitor connectivity)
        {
            _api = api;
            _dbFactory = dbFactory;
            _connectivity = connectivity;
        }

        public Task<List<CatalogoItemDto>> GetTiposDocumentoAsync() => GetCatalogoAsync("tipos-documento", _api.GetTiposDocumentoAsync);
        public Task<List<CatalogoItemDto>> GetTiposPersonaAsync() => GetCatalogoAsync("tipos-persona", _api.GetTiposPersonaAsync);
        public Task<List<CatalogoItemDto>> GetEstadosSolicitudAsync() => GetCatalogoAsync("estados-solicitud", _api.GetEstadosSolicitudAsync);
        public Task<List<CatalogoItemDto>> GetEstadosPrestamoAsync() => GetCatalogoAsync("estados-prestamo", _api.GetEstadosPrestamoAsync);
        public Task<List<CatalogoItemDto>> GetEstadosCuotaAsync() => GetCatalogoAsync("estados-cuota", _api.GetEstadosCuotaAsync);
        public Task<List<CatalogoItemDto>> GetMetodosPagoAsync() => GetCatalogoAsync("metodos-pago", _api.GetMetodosPagoAsync);
        public Task<List<CatalogoItemDto>> GetClasificacionesClienteAsync() => GetCatalogoAsync("clasificaciones-cliente", _api.GetClasificacionesClienteAsync);
        public Task<List<CatalogoItemDto>> GetEstadosGestionCobranzaAsync() => GetCatalogoAsync("estados-gestion-cobranza", _api.GetEstadosGestionCobranzaAsync);
        public Task<List<CatalogoItemDto>> GetEstadosGestionClienteAsync() => GetCatalogoAsync("estados-gestion-cliente", _api.GetEstadosGestionClienteAsync);
        public Task<List<CatalogoItemDto>> GetTiposGestionAsync() => GetCatalogoAsync("tipos-gestion", _api.GetTiposGestionAsync);
        public Task<List<CatalogoItemDto>> GetEstadosAgendaAsync() => GetCatalogoAsync("estados-agenda", _api.GetEstadosAgendaAsync);
        public Task<List<CatalogoItemDto>> GetTiposVisitaAsync() => GetCatalogoAsync("tipos-visita", _api.GetTiposVisitaAsync);
        public Task<List<CatalogoItemDto>> GetEstadosRutaAsync() => GetCatalogoAsync("estados-ruta", _api.GetEstadosRutaAsync);
        public Task<List<CatalogoItemDto>> GetMonedasAsync() => GetCatalogoAsync("monedas", _api.GetMonedasAsync);
        public Task<List<CatalogoItemDto>> GetEntidadesConsecutivoAsync() => GetCatalogoAsync("entidades-consecutivo", _api.GetEntidadesConsecutivoAsync);

        public Task<List<TipoPrestamoDto>> GetTiposPrestamoAsync() => GetCatalogoEspecialAsync("tipos-prestamo", _api.GetTiposPrestamoAsync);
        public Task<List<TipoCuotaDto>> GetTiposCuotaAsync() => GetCatalogoEspecialAsync("tipos-cuota", _api.GetTiposCuotaAsync);

        private async Task<List<CatalogoItemDto>> GetCatalogoAsync(string key, Func<Task<List<CatalogoItemDto>>> apiCall)
        {
            if (_connectivity.IsOnline)
            {
                var data = await apiCall();
                await GuardarCatalogoAsync(key, data);
                return data;
            }

            return await CargarCatalogoAsync(key);
        }

        private async Task<List<T>> GetCatalogoEspecialAsync<T>(string key, Func<Task<List<T>>> apiCall)
        {
            if (_connectivity.IsOnline)
            {
                var data = await apiCall();
                await GuardarCatalogoAsync(key, data);
                return data;
            }

            return await CargarCatalogoEspecialAsync<T>(key);
        }

        private async Task GuardarCatalogoAsync<T>(string key, List<T> data)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var json = JsonSerializer.Serialize(data);
            var config = await db.Configs.FirstOrDefaultAsync(c => c.Key == $"CATALOGO_{key}");
            if (config is null)
            {
                db.Configs.Add(new ConfigLocal
                {
                    Key = $"CATALOGO_{key}",
                    Value = json,
                    Description = $"Catálogo cacheado: {key}",
                    UpdatedAt = DateTime.UtcNow
                });
            }
            else
            {
                config.Value = json;
                config.UpdatedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync();
        }

        private async Task<List<CatalogoItemDto>> CargarCatalogoAsync(string key)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var config = await db.Configs.AsNoTracking().FirstOrDefaultAsync(c => c.Key == $"CATALOGO_{key}");
            if (config?.Value is null) return new List<CatalogoItemDto>();
            return JsonSerializer.Deserialize<List<CatalogoItemDto>>(config.Value) ?? new List<CatalogoItemDto>();
        }

        private async Task<List<T>> CargarCatalogoEspecialAsync<T>(string key)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var config = await db.Configs.AsNoTracking().FirstOrDefaultAsync(c => c.Key == $"CATALOGO_{key}");
            if (config?.Value is null) return new List<T>();
            return JsonSerializer.Deserialize<List<T>>(config.Value) ?? new List<T>();
        }
    }
}
