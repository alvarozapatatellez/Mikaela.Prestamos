using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Decorador de IClienteService para MAUI. Con conexión consulta la API y refresca la caché
    /// SQLite (ClienteLocal); sin conexión lee el catálogo local sincronizado.
    /// </summary>
    public class OfflineClienteService : IClienteService
    {
        private readonly ClienteService _api;
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IConnectivityMonitor _connectivity;
        private readonly IAuthService _auth;

        public OfflineClienteService(
            ClienteService api,
            IDbContextFactory<LocalDbContext> dbFactory,
            IConnectivityMonitor connectivity,
            IAuthService auth)
        {
            _api = api;
            _dbFactory = dbFactory;
            _connectivity = connectivity;
            _auth = auth;
        }

        public async Task<List<ClienteDto>> GetAllAsync()
        {
            List<ClienteDto> dtos;

            if (_connectivity.IsOnline)
            {
                dtos = await _api.GetAllAsync();
                await GuardarCacheAsync(dtos);
            }
            else
            {
                await using var db = await _dbFactory.CreateDbContextAsync();
                dtos = await db.Clientes
                    .AsNoTracking()
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.NombreCompleto)
                    .Select(c => new ClienteDto
                    {
                        Id = c.Id,
                        NombreCompleto = c.NombreCompleto,
                        TipoDocumentoId = c.TipoDocumentoId,
                        TipoDocumentoNombre = c.TipoDocumentoNombre,
                        NumeroDocumento = c.NumeroDocumento,
                        TipoPersonaId = c.TipoPersonaId,
                        TipoPersonaNombre = c.TipoPersonaNombre,
                        EsNacional = c.EsNacional,
                        Email = c.Email,
                        Telefono = c.Telefono,
                        Direccion = c.Direccion,
                        Latitud = c.Latitud,
                        Longitud = c.Longitud,
                        GestorId = c.GestorId,
                        GestorNombre = c.GestorNombre,
                        IsActive = c.IsActive,
                    })
                    .ToListAsync();
            }

            var user = await _auth.GetCurrentUserAsync();
            if (user is not null)
            {
                var gestorId = user.UserId.ToString();
                dtos = dtos.Where(c => c.GestorId == gestorId).ToList();
            }

            return dtos;
        }

        public async Task<ClienteDto?> GetByIdAsync(Guid id)
        {
            if (_connectivity.IsOnline)
            {
                var dto = await _api.GetByIdAsync(id);
                if (dto is not null)
                    await GuardarCacheAsync(new List<ClienteDto> { dto });
                return dto;
            }

            await using var db = await _dbFactory.CreateDbContextAsync();
            var local = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
            if (local is null)
                return null;

            return new ClienteDto
            {
                Id = local.Id,
                NombreCompleto = local.NombreCompleto,
                TipoDocumentoId = local.TipoDocumentoId,
                TipoDocumentoNombre = local.TipoDocumentoNombre,
                NumeroDocumento = local.NumeroDocumento,
                TipoPersonaId = local.TipoPersonaId,
                TipoPersonaNombre = local.TipoPersonaNombre,
                EsNacional = local.EsNacional,
                Email = local.Email,
                Telefono = local.Telefono,
                Direccion = local.Direccion,
                Latitud = local.Latitud,
                Longitud = local.Longitud,
                GestorId = local.GestorId,
                GestorNombre = local.GestorNombre,
                IsActive = local.IsActive,
            };
        }

        public Task<ClienteDto?> CreateAsync(CreateClienteRequest request) => _api.CreateAsync(request);
        public Task<ClienteDto?> UpdateAsync(Guid id, UpdateClienteRequest request) => _api.UpdateAsync(id, request);
        public Task<bool> DeleteAsync(Guid id) => _api.DeleteAsync(id);
        public Task<bool> AssignGestorAsync(Guid id, AsignarGestorRequest request) => _api.AssignGestorAsync(id, request);

        public Task<ClienteListPagedDto?> GetAllPagedAsync(string? buscar = null, string? gestorId = null, bool? activos = null, int page = 1, int pageSize = 20)
        {
            // Listado administrativo: siempre con conexión (igual que GetAllAsync de rutas).
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Listar clientes requiere conexión en este momento.");
            return _api.GetAllPagedAsync(buscar, gestorId, activos, page, pageSize);
        }

        public Task<ClienteRecuperacionPagedDto?> GetRecuperacionCarteraAsync(string? buscar = null, string? gestorId = null, bool? conSaldo = null, int page = 1, int pageSize = 20)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("La recuperación de cartera requiere conexión en este momento.");
            return _api.GetRecuperacionCarteraAsync(buscar, gestorId, conSaldo, page, pageSize);
        }

        public Task<bool> ReactivarAsync(Guid id)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Reactivar un cliente requiere conexión en este momento.");
            return _api.ReactivarAsync(id);
        }

        private async Task GuardarCacheAsync(List<ClienteDto> dtos)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var existingIds = await db.Clientes.Select(c => c.Id).ToListAsync();
            var toAdd = dtos.Where(d => !existingIds.Contains(d.Id)).Select(d => new ClienteLocal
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
                UpdatedAt = DateTime.UtcNow,
            }).ToList();

            var existing = await db.Clientes.Where(c => existingIds.Contains(c.Id)).ToListAsync();
            foreach (var dto in dtos)
            {
                var local = existing.FirstOrDefault(c => c.Id == dto.Id);
                if (local is null) continue;
                local.NombreCompleto = dto.NombreCompleto;
                local.TipoDocumentoId = dto.TipoDocumentoId;
                local.TipoDocumentoNombre = dto.TipoDocumentoNombre;
                local.NumeroDocumento = dto.NumeroDocumento;
                local.TipoPersonaId = dto.TipoPersonaId;
                local.TipoPersonaNombre = dto.TipoPersonaNombre;
                local.EsNacional = dto.EsNacional;
                local.Email = dto.Email;
                local.Telefono = dto.Telefono;
                local.Direccion = dto.Direccion;
                local.Latitud = dto.Latitud;
                local.Longitud = dto.Longitud;
                local.GestorId = dto.GestorId;
                local.GestorNombre = dto.GestorNombre;
                local.IsActive = dto.IsActive;
                local.UpdatedAt = DateTime.UtcNow;
            }

            if (toAdd.Count != 0)
                db.Clientes.AddRange(toAdd);

            await db.SaveChangesAsync();
        }
    }
}
