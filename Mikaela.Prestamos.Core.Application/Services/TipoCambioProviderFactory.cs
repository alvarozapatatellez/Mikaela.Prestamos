using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mikaela.Prestamos.Core.Application.Interfaces;
using Mikaela.Prestamos.Core.Infrastructure.Persistence;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public interface ITipoCambioProviderFactory
    {
        Task<ITipoCambioProvider> GetProviderAsync(Guid tenantId);
    }

    public class TipoCambioProviderFactory : ITipoCambioProviderFactory
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly PrestamosDbContext _context;

        public TipoCambioProviderFactory(IServiceProvider serviceProvider, PrestamosDbContext context)
        {
            _serviceProvider = serviceProvider;
            _context = context;
        }

        public async Task<ITipoCambioProvider> GetProviderAsync(Guid tenantId)
        {
            var usarGlobal = await _context.ParametrosGenerales
                .Where(p => p.TenantId == tenantId && p.Clave == "UsarTipoCambioGlobal" && p.IsActive)
                .Select(p => p.Valor)
                .FirstOrDefaultAsync();

            if (usarGlobal == "true")
            {
                try
                {
                    var authProvider = _serviceProvider.GetRequiredService<AuthApiTipoCambioProvider>();
                    return authProvider;
                }
                catch
                {
                    var manualProvider = _serviceProvider.GetRequiredService<ManualTipoCambioProvider>();
                    return manualProvider;
                }
            }

            return _serviceProvider.GetRequiredService<ManualTipoCambioProvider>();
        }
    }
}
