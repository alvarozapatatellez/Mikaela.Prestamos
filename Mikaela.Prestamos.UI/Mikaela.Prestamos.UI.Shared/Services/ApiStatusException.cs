using System.Net;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Excepción lanzada por IApiService cuando el servidor responde con un status HTTP no exitoso.
    /// Expone el StatusCode y el Data (payload) devuelto por el servidor para permitir
    /// reconciliar conflictos (p. ej. un 409 por documento duplicado).
    /// </summary>
    public class ApiStatusException<T> : Exception
    {
        public HttpStatusCode StatusCode { get; }
        public T? Data { get; }

        public ApiStatusException(HttpStatusCode statusCode, string message, T? data, Exception? innerException = null)
            : base(message, innerException)
        {
            StatusCode = statusCode;
            Data = data;
        }
    }
}
