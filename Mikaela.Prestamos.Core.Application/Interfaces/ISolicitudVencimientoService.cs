namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface ISolicitudVencimientoService
    {
        Task<int> VerificarYVencerSolicitudesAsync(CancellationToken cancellationToken = default);
    }
}
