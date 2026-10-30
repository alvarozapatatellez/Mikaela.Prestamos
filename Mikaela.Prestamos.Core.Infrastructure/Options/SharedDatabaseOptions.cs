namespace Mikaela.Prestamos.Core.Infrastructure.Options
{
    /// <summary>
    /// Connection string de la base compartida donde hoy viven los tenants en trial.
    /// Es el valor por defecto: un tenant solo se mueve a su BD dedicada cuando Auth
    /// la reporta como activa.
    /// </summary>
    public class SharedDatabaseOptions
    {
        public string ConnectionString { get; }

        public SharedDatabaseOptions(string connectionString)
        {
            ConnectionString = connectionString;
        }
    }
}
