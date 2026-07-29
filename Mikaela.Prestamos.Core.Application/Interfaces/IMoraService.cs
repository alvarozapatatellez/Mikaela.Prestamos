namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface IMoraService
    {
        Task<int> VerificarMoraAsync(CancellationToken cancellationToken = default);
    }
}
