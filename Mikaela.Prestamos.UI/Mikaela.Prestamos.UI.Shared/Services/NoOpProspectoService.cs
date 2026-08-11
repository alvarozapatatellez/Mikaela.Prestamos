namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>No-op para web: la captación de prospectos solo aplica en el dispositivo del gestor.</summary>
    public class NoOpProspectoService : IProspectoService
    {
        public Task<Guid> GuardarAsync(RegistrarProspectoRequest request)
            => Task.FromResult(Guid.Empty);
    }
}
