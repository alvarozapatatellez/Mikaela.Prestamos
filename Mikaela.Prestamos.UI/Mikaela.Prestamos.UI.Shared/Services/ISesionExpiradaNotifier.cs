namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface ISesionExpiradaNotifier
    {
        event Func<Task>? SesionExpirada;
        Task NotificarAsync();
        void Resolver();
    }
}