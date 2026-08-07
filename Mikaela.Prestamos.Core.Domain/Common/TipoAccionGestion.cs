namespace Mikaela.Prestamos.Core.Domain.Common
{
    /// <summary>
    /// Acción real que ejecuta una actividad (TipoGestion) cuando el gestor la realiza en una visita.
    /// Ninguna: solo registra la gestión como evidencia.
    /// </summary>
    public enum TipoAccionGestion
    {
        Ninguna = 0,
        Desembolso = 1,
        SolicitudCredito = 2,
    }
}
