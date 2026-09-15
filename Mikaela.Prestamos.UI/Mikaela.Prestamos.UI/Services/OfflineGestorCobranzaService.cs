using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Decorador de IGestorCobranzaService para MAUI. Usa la tabla local Gestores (persistida
    /// por CatalogSyncService) para resolver el nombre del gestor del recibo cuando no hay red.
    /// </summary>
    public class OfflineGestorCobranzaService : IGestorCobranzaService
    {
        private readonly GestorCobranzaService _api;
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IConnectivityMonitor _connectivity;

        public OfflineGestorCobranzaService(
            GestorCobranzaService api,
            IDbContextFactory<LocalDbContext> dbFactory,
            IConnectivityMonitor connectivity)
        {
            _api = api;
            _dbFactory = dbFactory;
            _connectivity = connectivity;
        }

        public async Task<List<GestorCobranzaDto>> GetAllAsync()
        {
            if (_connectivity.IsOnline)
            {
                try
                {
                    var items = await _api.GetAllAsync();
                    await GuardarAsync(items);
                    return items;
                }
                catch
                {
                    // Degrada al caché local: el request puede fallar por permisos o red.
                }
            }

            await using var db = await _dbFactory.CreateDbContextAsync();
            var locales = await db.Gestores.AsNoTracking().ToListAsync();
            return locales.Select(Aplicar).ToList();
        }

        public async Task<GestorCobranzaDto?> GetByIdAsync(Guid id)
        {
            if (_connectivity.IsOnline)
            {
                var dto = await _api.GetByIdAsync(id);
                if (dto is not null)
                    await GuardarAsync(new[] { dto });
                return dto;
            }

            await using var db = await _dbFactory.CreateDbContextAsync();
            var local = await db.Gestores.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id);
            return local is null ? null : Aplicar(local);
        }

        public Task<GestorCobranzaDto?> CreateAsync(CreateGestorCobranzaRequest request)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Crear un gestor requiere conexión en este momento.");
            return _api.CreateAsync(request);
        }

        public Task<GestorCobranzaDto?> CreateWithUserAsync(CreateGestorWithUserRequest request)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Crear un gestor requiere conexión en este momento.");
            return _api.CreateWithUserAsync(request);
        }

        public Task<GestorCobranzaDto?> UpdateAsync(Guid id, UpdateGestorCobranzaRequest request)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Actualizar un gestor requiere conexión en este momento.");
            return _api.UpdateAsync(id, request);
        }

        public Task<bool> DeleteAsync(Guid id)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Eliminar un gestor requiere conexión en este momento.");
            return _api.DeleteAsync(id);
        }

        private async Task GuardarAsync(IEnumerable<GestorCobranzaDto> items)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.AuthUserId)) continue;

                var existing = await db.Gestores.FirstOrDefaultAsync(g => g.AuthUserId == item.AuthUserId);
                if (existing is null)
                {
                    existing = new GestorLocal { Id = Guid.NewGuid(), AuthUserId = item.AuthUserId };
                    db.Gestores.Add(existing);
                }

                existing.NombreCompleto = item.NombreCompleto;
                existing.Telefono = item.Telefono;
                existing.Email = item.Email;
                existing.IsActive = item.IsActive;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync();
        }

        private static GestorCobranzaDto Aplicar(GestorLocal g) => new()
        {
            Id = Guid.Empty,
            AuthUserId = g.AuthUserId,
            NombreCompleto = g.NombreCompleto,
            Telefono = g.Telefono,
            Email = g.Email,
            IsActive = g.IsActive
        };
    }
}