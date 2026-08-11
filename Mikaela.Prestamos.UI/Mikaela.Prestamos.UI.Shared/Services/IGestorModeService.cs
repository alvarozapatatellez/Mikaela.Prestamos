using Mikaela.Prestamos.UI.Shared.Models.DTOs;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Determina si el usuario autenticado opera como gestor de cobranza
    /// (rol "Gestor" y/o vinculado en la tabla de gestores).
    /// En MAUI el perfil se resuelve desde la BD local (funciona offline).
    /// </summary>
    public interface IGestorModeService
    {
        Task<bool> IsGestorAsync();
        Task<GestorCobranzaDto?> GetGestorAsync();
    }
}
