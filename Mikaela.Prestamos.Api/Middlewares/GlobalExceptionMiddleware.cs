using System.Net;
using System.Text.Json;
using Merakodesoft.Auth.ApiClient.Exceptions;

namespace Mikaela.Prestamos.Api.Middlewares
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;
        private readonly IHostEnvironment _env;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger, IHostEnvironment env)
        {
            _next = next;
            _logger = logger;
            _env = env;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Business rule violation");
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                context.Response.ContentType = "application/json";
                var result = JsonSerializer.Serialize(new
                {
                    success = false,
                    error = ex.Message,
                    stackTrace = _env.IsDevelopment() ? ex.StackTrace : null
                });
                await context.Response.WriteAsync(result);
            }
            catch (ApiException ex)
            {
                _logger.LogWarning(ex, "Auth API error: {StatusCode} - {Message}", ex.StatusCode, ex.Message);
                context.Response.StatusCode = ex.StatusCode;
                context.Response.ContentType = "application/json";
                var result = JsonSerializer.Serialize(new
                {
                    success = false,
                    error = ex.Message,
                    stackTrace = _env.IsDevelopment() ? ex.StackTrace : null
                });
                await context.Response.WriteAsync(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized access");
                context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                context.Response.ContentType = "application/json";
                var result = JsonSerializer.Serialize(new { success = false, error = "Acceso denegado" });
                await context.Response.WriteAsync(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception");
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                context.Response.ContentType = "application/json";

                var ambienteDiagnostico = _env.IsDevelopment()
                    || string.Equals(_env.EnvironmentName, "qa", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(_env.EnvironmentName, "staging", StringComparison.OrdinalIgnoreCase);

                var errorMessage = ambienteDiagnostico
                    ? ex.InnerException?.Message ?? ex.Message
                    : "Ocurrió un error interno";
                var result = JsonSerializer.Serialize(new
                {
                    success = false,
                    error = errorMessage,
                    stackTrace = ambienteDiagnostico ? ex.StackTrace : null
                });
                await context.Response.WriteAsync(result);
            }
        }
    }
}
