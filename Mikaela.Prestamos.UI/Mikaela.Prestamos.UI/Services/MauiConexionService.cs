using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>Conectividad nativa de MAUI.</summary>
    public class MauiConexionService : IConexionService
    {
        public Task<bool> EstaConectadoAsync() =>
            Task.FromResult(Connectivity.Current.NetworkAccess == NetworkAccess.Internet);
    }
}
