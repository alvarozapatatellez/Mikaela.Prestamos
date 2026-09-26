namespace Mikaela.Prestamos.Core.Infrastructure.Provisioning
{
    /// <summary>
    /// Pide a Prestamos crear la BD dedicada de un tenant y copiarle sus datos.
    /// Lo envia Auth (que genera la clave y la guarda en tenant_databases) por el
    /// endpoint interno, no un usuario.
    /// </summary>
    public class TenantDatabaseProvisionRequest
    {
        public Guid TenantId { get; set; }
        public Guid TenantDatabaseId { get; set; }

        /// <summary>Producto al que pertenece la BD. Solo se soporta "prestamos".</summary>
        public string ProductCode { get; set; } = "prestamos";

        /// <summary>Nombre de la base destino. Solo letras, digitos y guion bajo.</summary>
        public string DatabaseName { get; set; } = string.Empty;

        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 5432;

        /// <summary>Rol dueno de la base dentro de la base dedicada.</summary>
        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Tope de tiempo para migrar, sembrar y copiar. Lo manda Auth tomandolo del
        /// parametro general tenant_database.provisioning_timeout_minutes.
        /// </summary>
        public int TimeoutMinutes { get; set; } = 30;
    }

    public class TenantDatabaseProvisionResult
    {
        public bool Success { get; set; }

        /// <summary>Mensaje listo para mostrar/registrar cuando la provision falla.</summary>
        public string? Error { get; set; }

        public bool DatabaseCreated { get; set; }
        public bool SchemaMigrated { get; set; }
        public bool CatalogsSeeded { get; set; }

        /// <summary>Tablas con datos del tenant copiados (excluye catalogos globales).</summary>
        public int TablesWithData { get; set; }

        public long TotalRowsCopied { get; set; }

        /// <summary>Detalle por tabla: filas copiadas vs filas que quedaron en la base nueva.</summary>
        public Dictionary<string, TableCopyResult> Tables { get; set; } = new();

        /// <summary>
        /// Cuantas filas tenia el tenant en la base compartida despues de copiar. Si es
        /// mayor que <see cref="TotalRowsCopied"/>, el tenant escribio durante la copia:
        /// no es un error, pero conviene avisarle para que valide.
        /// </summary>
        public long SourceTotalAfterCopy { get; set; }

        public TimeSpan Duration { get; set; }
    }

    public class TableCopyResult
    {
        public string Table { get; set; } = string.Empty;

        /// <summary>Filas leidas de la base compartida y copiadas (conteo exacto de la copia).</summary>
        public long SourceRows { get; set; }

        /// <summary>Filas contadas en la base dedicada, que solo tiene lo que se copio.</summary>
        public long DestinationRows { get; set; }

        /// <summary>Filas que el tenant tenia en la compartida cuando termino la copia.</summary>
        public long SourceRowsAfterCopy { get; set; }

        public bool Verified => SourceRows == DestinationRows;
    }

    /// <summary>Resultado de borrar los datos del trial que quedaron en la base compartida.</summary>
    public class TrialDataPurgeResult
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public long TotalRowsDeleted { get; set; }
        public Dictionary<string, long> Tables { get; set; } = new();
        public TimeSpan Duration { get; set; }
    }
}
