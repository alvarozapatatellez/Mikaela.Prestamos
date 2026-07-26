using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Mikaela.Prestamos.UI.Services
{
    public class MauiAuthMessageHandler : DelegatingHandler
    {
        private const string TokenKey = "access_token";
        private const string RefreshTokenKey = "refresh_token";
        private const string RefreshAttemptedKey = "RefreshAttempted";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Avoid recursive refresh attempts
            if (request.Options.TryGetValue(new HttpRequestOptionsKey<bool>(RefreshAttemptedKey), out var alreadyTried) && alreadyTried)
            {
                await AttachTokenAsync(request);
                return await base.SendAsync(request, cancellationToken);
            }

            var token = await SecureStorage.GetAsync(TokenKey);
            var refreshToken = await SecureStorage.GetAsync(RefreshTokenKey);

            var baseAddress = request.RequestUri?.GetLeftPart(UriPartial.Authority);
            var apiBaseUri = baseAddress is not null ? new Uri(baseAddress) : null;

            // Proactive expiration check
            if (!string.IsNullOrWhiteSpace(token) && IsTokenExpired(token) && !string.IsNullOrWhiteSpace(refreshToken) && apiBaseUri is not null)
            {
                var refreshed = await TryRefreshAsync(apiBaseUri, cancellationToken);
                if (refreshed)
                    token = await SecureStorage.GetAsync(TokenKey);
            }

            await AttachTokenAsync(request, token);
            var response = await base.SendAsync(request, cancellationToken);

            if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                return response;

            // Reactive refresh on 401
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                await ClearTokensAsync();
                return response;
            }

            var refreshedOn401 = apiBaseUri is not null && await TryRefreshAsync(apiBaseUri, cancellationToken);
            if (!refreshedOn401)
            {
                await ClearTokensAsync();
                return response;
            }

            // Clone and retry
            var retryRequest = await CloneRequestAsync(request);
            retryRequest.Options.Set(new HttpRequestOptionsKey<bool>(RefreshAttemptedKey), true);
            await AttachTokenAsync(retryRequest);
            return await base.SendAsync(retryRequest, cancellationToken);
        }

        private static async Task AttachTokenAsync(HttpRequestMessage request, string? token = null)
        {
            token ??= await SecureStorage.GetAsync(TokenKey);
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        private static async Task<bool> TryRefreshAsync(Uri baseAddress, CancellationToken cancellationToken)
        {
            var refreshToken = await SecureStorage.GetAsync(RefreshTokenKey);
            if (string.IsNullOrWhiteSpace(refreshToken))
                return false;

            try
            {
                using var client = new HttpClient
                {
                    BaseAddress = baseAddress,
                    Timeout = TimeSpan.FromSeconds(30)
                };

                var response = await client.PostAsJsonAsync("api/auth/refresh", new { refreshToken }, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return false;

                var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<RefreshTokenResponse>>(cancellationToken: cancellationToken);
                if (wrapper?.Success != true || wrapper.Data == null)
                    return false;

                await SecureStorage.SetAsync(TokenKey, wrapper.Data.AccessToken);
                await SecureStorage.SetAsync(RefreshTokenKey, wrapper.Data.RefreshToken);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static async Task ClearTokensAsync()
        {
            SecureStorage.Remove(TokenKey);
            SecureStorage.Remove(RefreshTokenKey);
            await Task.CompletedTask;
        }

        private static bool IsTokenExpired(string token)
        {
            try
            {
                var parts = token.Split('.');
                if (parts.Length < 2) return true;

                var payload = parts[1];
                var padded = (payload.Length % 4) switch
                {
                    2 => payload + "==",
                    3 => payload + "=",
                    _ => payload
                };
                padded = padded.Replace('-', '+').Replace('_', '/');

                var jsonBytes = Convert.FromBase64String(padded);
                var json = JsonSerializer.Deserialize<JsonElement>(jsonBytes);

                if (json.TryGetProperty("exp", out var expElement) && expElement.TryGetInt64(out var expSeconds))
                {
                    var expiration = DateTimeOffset.FromUnixTimeSeconds(expSeconds);
                    return expiration <= DateTimeOffset.UtcNow.AddMinutes(1); // refresh if expires within 1 minute
                }
            }
            catch { }

            return false;
        }

        private static async Task<HttpRequestMessage> CloneRequestAsync(HttpRequestMessage request)
        {
            var clone = new HttpRequestMessage(request.Method, request.RequestUri);

            foreach (var header in request.Headers)
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);

            if (request.Content != null)
            {
                var content = await request.Content.ReadAsStringAsync();
                clone.Content = new StringContent(content);
                if (request.Content.Headers.ContentType != null)
                    clone.Content.Headers.ContentType = request.Content.Headers.ContentType;
            }

            return clone;
        }

        private class ApiResponse<T>
        {
            public bool Success { get; set; }
            public T? Data { get; set; }
            public string? Error { get; set; }
        }

        private class RefreshTokenResponse
        {
            public string AccessToken { get; set; } = string.Empty;
            public string RefreshToken { get; set; } = string.Empty;
            public DateTime ExpiresAt { get; set; }
        }
    }
}
