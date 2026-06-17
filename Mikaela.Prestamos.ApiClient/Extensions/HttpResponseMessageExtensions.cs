using System.Net.Http.Json;
using System.Text.Json;
using Mikaela.Prestamos.ApiClient.DTOs;
using Mikaela.Prestamos.ApiClient.Exceptions;

namespace Mikaela.Prestamos.ApiClient.Extensions
{
    public static class HttpResponseMessageExtensions
    {
        private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        public static async Task<ApiException> ToApiExceptionAsync(this HttpResponseMessage response, string defaultMessage)
        {
            try
            {
                var errorResponse = await response.Content.ReadFromJsonAsync<ApiResponse>(_jsonOptions);
                var message = errorResponse?.Error ?? errorResponse?.Message ?? defaultMessage;
                return new ApiException(message, (int)response.StatusCode);
            }
            catch
            {
                return new ApiException(defaultMessage, (int)response.StatusCode);
            }
        }
    }
}