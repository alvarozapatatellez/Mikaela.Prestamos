namespace Mikaela.Prestamos.Core.Infrastructure.Interfaces
{
    /// <summary>
    /// Resuelve contra qué base de datos trabaja un tenant. Mientras el tenant no tenga una
    /// BD dedicada activa se usa la base compartida; después del corte usa la dedicada.
    /// </summary>
    public interface ITenantConnectionResolver
    {
        /// <summary>
        /// Connection string de la BD dedicada del tenant, o null si todavía no tiene una
        /// (o si Auth no responde). El resultado se cachea para no consultarlo en cada request.
        /// </summary>
        Task<string?> GetDedicatedConnectionAsync(Guid tenantId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Descarta lo cacheado. Se invoca después de un aprovisionamiento o un corte para
        /// que el cambio de base surta efecto de inmediato.
        /// </summary>
        void Invalidate();
    }
}
