using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Lectura de parámetros generales en MAUI priorizando la copia sincronizada offline
    /// (catálogo de parámetros que baja en la sincronización inicial). Order de búsqueda:
    /// memoria -> SQLite (Configs) -> HTTP. Los writes van directo al servicio HTTP.
    /// </summary>
    public class MauiParametroGeneralService : IParametroGeneralService
    {
        private readonly IDataServices _data;
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly ParametroGeneralService _online;
        private readonly IConnectivityMonitor _connectivity;

        public MauiParametroGeneralService(
            IDataServices data,
            IDbContextFactory<LocalDbContext> dbFactory,
            ParametroGeneralService online,
            IConnectivityMonitor connectivity)
        {
            _data = data;
            _dbFactory = dbFactory;
            _online = online;
            _connectivity = connectivity;
        }

        public async Task<ParametroGeneralDto?> GetByClaveAsync(string clave)
        {
            // Online primero: parámetros como Sistema.GpsObligatorio cambian del lado del
            // servidor y la app debe obedecer el valor vigente; con caché local primero un
            // valor viejo (p. ej. false) tapaba el cambio hasta vaciar el caché.
            if (_connectivity.IsOnline)
            {
                try
                {
                    var online = await _online.GetByClaveAsync(clave);
                    if (online is not null)
                        await GuardarEnSqliteAsync(new[] { online });
                    return online;
                }
                catch
                {
                    // Sin respuesta del servidor: se cae al caché local.
                }
            }

            var local = _data.GetParametros().FirstOrDefault(p =>
                string.Equals(p.Clave, clave, StringComparison.OrdinalIgnoreCase));
            if (local is not null)
                return local;

            return await GetFromSqliteAsync(clave);
        }

        public async Task<List<ParametroGeneralDto>> GetAllAsync()
        {
            var local = _data.GetParametros().ToList();
            if (local.Count != 0)
                return local;

            var sqlite = await GetAllFromSqliteAsync();
            if (sqlite.Count != 0)
                return sqlite;

            try
            {
                var online = await _online.GetAllAsync();
                if (online.Count != 0)
                    await GuardarEnSqliteAsync(online);
                return online;
            }
            catch
            {
                return sqlite;
            }
        }

        private async Task<ParametroGeneralDto?> GetFromSqliteAsync(string clave)
        {
            try
            {
                await using var db = await _dbFactory.CreateDbContextAsync();
                var config = await db.Configs
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => string.Equals(c.Key, clave, StringComparison.OrdinalIgnoreCase));
                return config is null ? null : new ParametroGeneralDto
                {
                    Id = Guid.Empty,
                    Clave = config.Key,
                    Valor = config.Value,
                    Descripcion = config.Description
                };
            }
            catch
            {
                return null;
            }
        }

        private async Task<List<ParametroGeneralDto>> GetAllFromSqliteAsync()
        {
            try
            {
                await using var db = await _dbFactory.CreateDbContextAsync();
                var configs = await db.Configs.AsNoTracking().ToListAsync();
                return configs.Select(c => new ParametroGeneralDto
                {
                    Id = Guid.Empty,
                    Clave = c.Key,
                    Valor = c.Value,
                    Descripcion = c.Description
                }).ToList();
            }
            catch
            {
                return new List<ParametroGeneralDto>();
            }
        }

        private async Task GuardarEnSqliteAsync(IEnumerable<ParametroGeneralDto> parametros)
        {
            try
            {
                await using var db = await _dbFactory.CreateDbContextAsync();
                foreach (var p in parametros)
                {
                    if (string.IsNullOrWhiteSpace(p.Clave)) continue;

                    var existing = await db.Configs
                        .FirstOrDefaultAsync(c => c.Key == p.Clave);
                    if (existing is null)
                    {
                        db.Configs.Add(new ConfigLocal
                        {
                            Key = p.Clave,
                            Value = p.Valor,
                            Description = p.Descripcion,
                            UpdatedAt = DateTime.UtcNow
                        });
                    }
                    else
                    {
                        existing.Value = p.Valor;
                        existing.Description = p.Descripcion;
                        existing.UpdatedAt = DateTime.UtcNow;
                    }
                }

                await db.SaveChangesAsync();
            }
            catch
            {
                // El caché local es un extra; si falla, el servicio sigue funcionando con HTTP.
            }
        }

        public Task<ParametroGeneralDto?> CreateAsync(CreateParametroRequest request) =>
            _online.CreateAsync(request);

        public Task<ParametroGeneralDto?> UpdateAsync(string clave, UpdateParametroRequest request) =>
            _online.UpdateAsync(clave, request);
    }
}