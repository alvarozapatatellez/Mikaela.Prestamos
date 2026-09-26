using System.Security.Cryptography;
using System.Text;

namespace Mikaela.Prestamos.Api.Middlewares
{
    /// <summary>
    /// Protege las rutas /api/internal* con la clave compartida X-Internal-Key.
    ///
    /// Estas rutas las invoca Auth (por ejemplo para aprovisionar una base dedicada) y
    /// llevan el secreto de la base en el cuerpo o en la URL, asi que no pueden quedar
    /// abiertas a un usuario autenticado cualquiera.
    ///
    /// Si INTERNAL_API_KEY no esta definida, se rechazan todas las llamadas (fail closed).
    /// </summary>
    public class InternalApiKeyMiddleware
    {
        public const string HeaderName = "X-Internal-Key";
        public const string PathPrefix = "/api/internal";

        private readonly RequestDelegate _next;
        private readonly ILogger<InternalApiKeyMiddleware> _logger;
        private readonly string? _expectedKey;

        public InternalApiKeyMiddleware(
            RequestDelegate next,
            ILogger<InternalApiKeyMiddleware> logger,
            IConfiguration configuration)
        {
            _next = next;
            _logger = logger;
            _expectedKey = configuration["INTERNAL_API_KEY"]
                           ?? Environment.GetEnvironmentVariable("INTERNAL_API_KEY");
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (!context.Request.Path.StartsWithSegments(PathPrefix))
            {
                await _next(context);
                return;
            }

            if (string.IsNullOrWhiteSpace(_expectedKey))
            {
                _logger.LogError(
                    "Se recibio una llamada interna a {Path} pero INTERNAL_API_KEY no esta definida; se rechaza",
                    context.Request.Path);
                await RejectAsync(context, "Las llamadas internas no estan habilitadas en este entorno");
                return;
            }

            var providedKey = context.Request.Headers[HeaderName].ToString();
            if (!CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(providedKey),
                    Encoding.UTF8.GetBytes(_expectedKey)))
            {
                _logger.LogWarning("Llamada interna a {Path} con clave invalida desde {Ip}", context.Request.Path, context.Connection.RemoteIpAddress);
                await RejectAsync(context, "Clave interna invalida");
                return;
            }

            await _next(context);
        }

        private static async Task RejectAsync(HttpContext context, string message)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { mensaje = message });
        }
    }
}
