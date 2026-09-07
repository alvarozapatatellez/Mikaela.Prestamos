namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Notificador singleton que avisa al shell cuando la sesión expira (respuesta 401).
    /// Coalesce notificaciones: mientras el modal de sesión expirada esté visible se ignoran
    /// los 401 adicionales que puedan llegar (peticiones en paralelo, sync en background, etc.).
    /// </summary>
    public class SesionExpiradaNotifier : ISesionExpiradaNotifier
    {
        private readonly object _lock = new();
        private bool _mostrando;

        public event Func<Task>? SesionExpirada;

        public async Task NotificarAsync()
        {
            lock (_lock)
            {
                if (_mostrando)
                    return;
                _mostrando = true;
            }

            var handler = SesionExpirada;
            if (handler is null)
                return;

            try
            {
                await handler();
            }
            catch
            {
                lock (_lock)
                {
                    _mostrando = false;
                }
            }
        }

        public void Resolver()
        {
            lock (_lock)
            {
                _mostrando = false;
            }
        }
    }
}