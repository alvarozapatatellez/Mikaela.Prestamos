using MudBlazor;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Opciones de diálogo para modales de acción/formulario.
    /// En MAUI (teléfono) se muestran a pantalla completa para aprovechar el ancho y el alto;
    /// en web se conserva un modal normal.
    /// </summary>
    public static class Dialogo
    {
        /// <summary>
        /// Opciones para un modal de acción. En MAUI se abre FullScreen; en web, modal centrado.
        /// </summary>
        public static DialogOptions Accion(bool esMaui,
                                           MaxWidth webMaxWidth = MaxWidth.Medium,
                                           bool webFullWidth = true,
                                           bool closeButton = true)
        {
            if (esMaui)
                return new DialogOptions
                {
                    FullScreen = true,
                    CloseButton = closeButton,
                    CloseOnEscapeKey = closeButton,
                };

            return new DialogOptions
            {
                MaxWidth = webMaxWidth,
                FullWidth = webFullWidth,
                CloseButton = closeButton,
            };
        }
    }
}
