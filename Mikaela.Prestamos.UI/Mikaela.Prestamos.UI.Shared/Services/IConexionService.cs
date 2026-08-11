namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>Indica si el dispositivo tiene conexión a internet.</summary>
    public interface IConexionService
    {
        Task<bool> EstaConectadoAsync();
    }
}
