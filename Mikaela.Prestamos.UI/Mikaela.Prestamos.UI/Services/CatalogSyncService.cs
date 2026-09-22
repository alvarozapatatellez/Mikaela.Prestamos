using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;
using System.Net;

namespace Mikaela.Prestamos.UI.Services
{
    public class CatalogSyncService : ICatalogSyncService
    {
        private readonly IApiService _api;
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IDataServices _data;
        private readonly IAuthService _auth;
        private readonly ILogger<CatalogSyncService> _logger;
        private static readonly SemaphoreSlim _dbLock = new(1, 1);

        public CatalogSyncService(
            IApiService api,
            IDbContextFactory<LocalDbContext> dbFactory,
            IDataServices data,
            IAuthService auth,
            ILogger<CatalogSyncService> logger)
        {
            _api = api;
            _dbFactory = dbFactory;
            _data = data;
            _auth = auth;
            _logger = logger;
        }

        public async Task<CatalogSyncResult> SyncClientesAsync(CancellationToken ct = default)
        {
            return await SyncCatalogAsync("clientes", "Clientes",
                async () =>
                {
                    var dtos = await _api.GetListAsync<ClienteDto>("clientes");
                    return dtos.Select(d => new ClienteLocal
                    {
                        Id = d.Id,
                        NombreCompleto = d.NombreCompleto,
                        TipoDocumentoId = d.TipoDocumentoId,
                        TipoDocumentoNombre = d.TipoDocumentoNombre,
                        NumeroDocumento = d.NumeroDocumento,
                        TipoPersonaId = d.TipoPersonaId,
                        TipoPersonaNombre = d.TipoPersonaNombre,
                        EsNacional = d.EsNacional,
                        Email = d.Email,
                        Telefono = d.Telefono,
                        Direccion = d.Direccion,
                        Latitud = d.Latitud,
                        Longitud = d.Longitud,
                        GestorId = d.GestorId,
                        GestorNombre = d.GestorNombre,
                        IsActive = d.IsActive,
                        UpdatedAt = DateTime.UtcNow
                    }).Cast<object>().ToList();
                },
                data =>
                {
                    var dtos = data.Cast<ClienteLocal>().Select(c => new ClienteDto
                    {
                        Id = c.Id,
                        NombreCompleto = c.NombreCompleto,
                        Email = c.Email,
                        Telefono = c.Telefono,
                        Direccion = c.Direccion,
                        Latitud = c.Latitud,
                        Longitud = c.Longitud,
                        GestorId = c.GestorId,
                        GestorNombre = c.GestorNombre,
                        IsActive = c.IsActive
                    });
                    _data.SetClientes(dtos);
                },
                ct);
        }

        public async Task<CatalogSyncResult> SyncGestoresAsync(CancellationToken ct = default)
        {
            return await SyncCatalogAsync("gestores-cobranza", "Gestores",
                async () =>
                {
                    List<GestorCobranzaDto> dtos;
                    try
                    {
                        // El controlador del backend es GestoresCobranzaController ([Route("api/[controller]")]).
                        dtos = await _api.GetListAsync<GestorCobranzaDto>("GestoresCobranza");
                    }
                    catch (Exception ex) when (EsErrorDePermiso(ex))
                    {
                        // El rol gestor no suele tener permiso Gestores.Read. Creamos un registro local
                        // con los datos del usuario autenticado para que el modo gestor funcione offline.
                        var user = await _auth.GetCurrentUserAsync();
                        if (user is null)
                            return new List<object>();

                        dtos = new List<GestorCobranzaDto>
                        {
                            new()
                            {
                                Id = user.UserId,
                                AuthUserId = user.UserId.ToString(),
                                NombreCompleto = !string.IsNullOrWhiteSpace(user.FullName) ? user.FullName : user.Email,
                                Email = user.Email,
                                Telefono = null,
                                IsActive = true,
                            }
                        };
                    }

                    return dtos.Select(d => new GestorLocal
                    {
                        Id = d.Id,
                        AuthUserId = d.AuthUserId,
                        NombreCompleto = d.NombreCompleto,
                        Telefono = d.Telefono,
                        Email = d.Email,
                        IsActive = d.IsActive,
                        UpdatedAt = DateTime.UtcNow
                    }).Cast<object>().ToList();
                },
                data =>
                {
                    var dtos = data.Cast<GestorLocal>().Select(g => new GestorCobranzaDto
                    {
                        Id = g.Id,
                        AuthUserId = g.AuthUserId,
                        NombreCompleto = g.NombreCompleto,
                        Telefono = g.Telefono,
                        Email = g.Email,
                        IsActive = g.IsActive
                    });
                    _data.SetGestores(dtos);
                },
                ct);
        }

        public async Task<CatalogSyncResult> SyncParametrosAsync(CancellationToken ct = default)
        {
            return await SyncCatalogAsync("parametros", "Parámetros",
                async () =>
                {
                    var dtos = await _api.GetListAsync<ParametroGeneralDto>("parametros");
                    return dtos.Select(d => new ConfigLocal
                    {
                        Key = d.Clave,
                        Value = d.Valor,
                        Description = d.Descripcion,
                        UpdatedAt = DateTime.UtcNow
                    }).Cast<object>().ToList();
                },
                data =>
                {
                    var dtos = data.Cast<ConfigLocal>().Select(c => new ParametroGeneralDto
                    {
                        Id = Guid.Empty,
                        Clave = c.Key,
                        Valor = c.Value,
                        Descripcion = c.Description
                    });
                    _data.SetParametros(dtos);
                },
                ct);
        }

        public async Task<CatalogSyncResult> SyncTiposCambioAsync(CancellationToken ct = default)
        {
            return await SyncCatalogAsync("tipos-cambio", "Tipos de Cambio",
                async () =>
                {
                    var dtos = await _api.GetListAsync<TipoCambioDto>("tiposcambio");
                    return dtos.Select(d => new ConfigLocal
                    {
                        Key = $"TC_{d.MonedaOrigenCodigo}_{d.MonedaDestinoCodigo}_{d.FechaInicio:yyyyMMdd}",
                        Value = d.Tasa.ToString("F4"),
                        Description = $"Tipo de cambio {d.MonedaOrigenCodigo} → {d.MonedaDestinoCodigo}",
                        UpdatedAt = DateTime.UtcNow
                    }).Cast<object>().ToList();
                },
                data =>
                {
                    // Tipos de cambio se usan bajo demanda, no se cachean en DataServices
                },
                ct);
        }

        public async Task<CatalogSyncResult> SyncPermisosAsync(CancellationToken ct = default)
        {
            var result = new CatalogSyncResult { StepId = "PermisosUsuario", Name = "Permisos de Usuario" };
            try
            {
                var userInfo = await _api.GetAsync<UserInfoResponse>("auth/me");
                var permisos = userInfo?.Permissions ?? new List<string>();

                await _dbLock.WaitAsync(ct);
                try
                {
                    await using var db = await _dbFactory.CreateDbContextAsync(ct);
                    var existing = await db.Permisos.ToListAsync(ct);
                    db.Permisos.RemoveRange(existing);

                    if (permisos.Count != 0)
                    {
                        db.Permisos.AddRange(permisos.Select(p => new PermisoLocal
                        {
                            Id = p,
                            Recurso = p.Split('.').FirstOrDefault() ?? p,
                            Accion = p.Split('.').Skip(1).FirstOrDefault() ?? p,
                            UpdatedAt = DateTime.UtcNow
                        }));
                    }

                    await db.SaveChangesAsync(ct);
                }
                finally
                {
                    _dbLock.Release();
                }

                _data.SetPermisos(permisos);

                result.Success = true;
                result.RecordCount = permisos.Count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing permisos");
                result.Success = false;
                result.ErrorMessage = ex.Message;
            }
            return result;
        }

        private async Task<CatalogSyncResult> SyncCatalogAsync(
            string stepId,
            string name,
            Func<Task<List<object>>> fetchFromApi,
            Action<IEnumerable<object>> loadToMemory,
            CancellationToken ct)
        {
            var result = new CatalogSyncResult { StepId = stepId, Name = name };
            try
            {
                var entities = await fetchFromApi();

                await _dbLock.WaitAsync(ct);
                try
                {
                    await using var db = await _dbFactory.CreateDbContextAsync(ct);
                    await db.Database.EnsureCreatedAsync(ct);
                    await SaveEntitiesAsync(db, entities, ct);
                }
                finally
                {
                    _dbLock.Release();
                }

                loadToMemory(entities);

                result.Success = true;
                result.RecordCount = entities.Count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing catalog {StepId}", stepId);
                result.Success = false;
                result.ErrorMessage = ex.Message;
            }
            return result;
        }

        private static async Task SaveEntitiesAsync(LocalDbContext db, List<object> entities, CancellationToken ct)
        {
            if (entities.Count == 0) return;

            switch (entities[0])
            {
                case ClienteLocal:
                {
                    var list = entities.Cast<ClienteLocal>().ToList();
                    var existingIds = await db.Clientes.Select(c => c.Id).ToListAsync(ct);
                    var toAdd = list.Where(c => !existingIds.Contains(c.Id)).ToList();
                    foreach (var item in list.Where(c => existingIds.Contains(c.Id)))
                        db.Clientes.Entry(item).State = EntityState.Modified;
                    db.Clientes.AddRange(toAdd);
                    break;
                }
                case GestorLocal:
                {
                    var list = entities.Cast<GestorLocal>().ToList();
                    var existingIds = await db.Gestores.Select(g => g.Id).ToListAsync(ct);
                    var toAdd = list.Where(g => !existingIds.Contains(g.Id)).ToList();
                    foreach (var item in list.Where(g => existingIds.Contains(g.Id)))
                        db.Gestores.Entry(item).State = EntityState.Modified;
                    db.Gestores.AddRange(toAdd);
                    break;
                }
                case ConfigLocal:
                {
                    var list = entities.Cast<ConfigLocal>().ToList();
                    var existingKeys = await db.Configs.Select(c => c.Key).ToListAsync(ct);
                    var toAdd = list.Where(c => !existingKeys.Contains(c.Key)).ToList();
                    foreach (var item in list.Where(c => existingKeys.Contains(c.Key)))
                        db.Configs.Entry(item).State = EntityState.Modified;
                    db.Configs.AddRange(toAdd);
                    break;
                }
            }

            await db.SaveChangesAsync(ct);
        }

        /// <summary>
        /// Detecta respuestas 401/403, tanto como ApiStatusException (endpoints de escritura) como
        /// InvalidOperationException (GetListAsync/GetAsync lanzan ese tipo ante respuestas no exitosas).
        /// </summary>
        private static bool EsErrorDePermiso(Exception ex) => ex switch
        {
            ApiStatusException a => a.StatusCode == HttpStatusCode.Forbidden || a.StatusCode == HttpStatusCode.Unauthorized,
            InvalidOperationException i => i.Message.Contains("permiso", StringComparison.OrdinalIgnoreCase)
                || i.Message.Contains("sesión", StringComparison.OrdinalIgnoreCase),
            _ => false
        };

        private class UserInfoResponse
        {
            public List<string> Permissions { get; set; } = new();
        }
    }
}
