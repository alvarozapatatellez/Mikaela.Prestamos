using System.Net;

namespace Mikaela.Prestamos.UI.Shared.Services
{
    /// <summary>
    /// Excepción lanzada por IApiService cuando el servidor responde con un status HTTP no exitoso.
    /// Expone el StatusCode para mapear a mensajes de usuario.
    /// </summary>
    public class ApiStatusException : Exception
    {
        public HttpStatusCode StatusCode { get; }

        public ApiStatusException(HttpStatusCode statusCode, string message, Exception? innerException = null)
            : base(message, innerException)
        {
            StatusCode = statusCode;
        }
    }

    /// <summary>
    /// Variante genérica que además expone el Data (payload) devuelto por el servidor para permitir
    /// reconciliar conflictos (p. ej. un 409 por documento duplicado).
    /// </summary>
    public class ApiStatusException<T> : ApiStatusException
    {
        public T? Data { get; }

        public ApiStatusException(HttpStatusCode statusCode, string message, T? data, Exception? innerException = null)
            : base(statusCode, message, innerException)
        {
            Data = data;
        }
    }
}
