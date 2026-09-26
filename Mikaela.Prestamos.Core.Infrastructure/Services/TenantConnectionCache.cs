using System.Collections.Concurrent;

namespace Mikaela.Prestamos.Core.Infrastructure.Services
{
    /// <summary>
    /// Connection strings de las BD dedicadas ya resueltas, por tenant.
    /// Singleton sin estado de request: lo consulta el resolver (async, en el middleware)
    /// y lo lee la fábrica de <c>PrestamosDbContext</c> (sincrónica, al construir el contexto).
    /// Cachea también la respuesta negativa para no golpear a Auth en cada request.
    /// </summary>
    public class TenantConnectionCache
    {
        private readonly ConcurrentDictionary<Guid, Entry> _entries = new();

        private sealed record Entry(string? ConnectionString, DateTime ExpiresAt);

        public bool TryGet(Guid tenantId, out string? connectionString)
        {
            connectionString = null;

            if (!_entries.TryGetValue(tenantId, out var entry))
                return false;

            if (entry.ExpiresAt <= DateTime.UtcNow)
            {
                _entries.TryRemove(tenantId, out _);
                return false;
            }

            connectionString = entry.ConnectionString;
            return true;
        }

        public void Set(Guid tenantId, string? connectionString, TimeSpan ttl)
        {
            _entries[tenantId] = new Entry(connectionString, DateTime.UtcNow.Add(ttl));
        }

        public void Invalidate()
        {
            _entries.Clear();
        }
    }
}
