using Microsoft.EntityFrameworkCore;
using Mikaela.Prestamos.UI.Data;
using Mikaela.Prestamos.UI.Data.Entities;
using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Decorador de IPagoService para MAUI. Permite leer un pago desde SQLite (PagoLocal) cuando
    /// no hay conexión, de modo que "ver recibo" del día funcione incluso sin internet. Cuando hay
    /// red, consulta la API y refresca el caché local.
    /// </summary>
    public class OfflinePagoService : IPagoService
    {
        private readonly PagoService _api;
        private readonly ILocalRutaVisitaService _local;
        private readonly IDbContextFactory<LocalDbContext> _dbFactory;
        private readonly IConnectivityMonitor _connectivity;

        public OfflinePagoService(
            PagoService api,
            ILocalRutaVisitaService local,
            IDbContextFactory<LocalDbContext> dbFactory,
            IConnectivityMonitor connectivity)
        {
            _api = api;
            _local = local;
            _dbFactory = dbFactory;
            _connectivity = connectivity;
        }

        public async Task<List<PagoDto>> GetByPrestamoAsync(Guid prestamoId)
        {
            if (_connectivity.IsOnline)
            {
                var pagos = await _api.GetByPrestamoAsync(prestamoId);
                foreach (var p in pagos)
                {
                    try { await _local.GuardarPagoDtoAsync(p); }
                    catch { }
                }
                return pagos;
            }

            await using var db = await _dbFactory.CreateDbContextAsync();
            var locales = await db.Pagos
                .AsNoTracking()
                .Where(p => p.PrestamoId == prestamoId)
                .ToListAsync();
            return locales.Select(Aplicar).ToList();
        }

        public async Task<PagoDto?> GetByIdAsync(Guid id)
        {
            if (_connectivity.IsOnline)
            {
                try
                {
                    var dto = await _api.GetByIdAsync(id);
                    if (dto is not null)
                    {
                        try { await _local.GuardarPagoDtoAsync(dto); }
                        catch { }
                        return dto;
                    }
                }
                catch
                {
                    // Si el pago no está en el servidor (aún sin sincronizar) o no hay red real,
                    // se resuelve desde SQLite.
                }
            }

            var local = await _local.GetPagoByIdAsync(id);
            return local is null ? null : Aplicar(local);
        }

        public Task<PagoResultDto?> RegistrarAsync(CreatePagoRequest request)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Registrar un pago requiere conexión en este momento.");
            return _api.RegistrarAsync(request);
        }

        public Task<AnularPagoResultDto?> AnularAsync(Guid pagoId, string motivo)
        {
            if (!_connectivity.IsOnline)
                throw new InvalidOperationException("Anular un pago requiere conexión en este momento.");
            return _api.AnularAsync(pagoId, motivo);
        }

        public async Task<ReciboPagoResultDto?> GetReciboHtmlAsync(Guid pagoId)
        {
            if (!_connectivity.IsOnline)
                return null;
            return await _api.GetReciboHtmlAsync(pagoId);
        }

        private static PagoDto Aplicar(PagoLocal p) => new()
        {
            Id = p.ServerPagoId ?? p.Id,
            PrestamoId = p.PrestamoId,
            MontoPagado = p.MontoPagado,
            MonedaId = p.MonedaId,
            MonedaCodigo = p.MonedaCodigo ?? string.Empty,
            FechaPago = p.FechaPago,
            MetodoPagoId = p.MetodoPagoId,
            MetodoPagoNombre = p.MetodoPagoNombre ?? string.Empty,
            NumeroTransaccion = p.NumeroTransaccion,
            Banco = p.Banco,
            Notas = p.Notas,
            UsuarioRegistra = string.Empty,
            CreatedAt = p.UpdatedAt,
            NumeroRecibo = p.NumeroRecibo ?? string.Empty,
        };
    }
}