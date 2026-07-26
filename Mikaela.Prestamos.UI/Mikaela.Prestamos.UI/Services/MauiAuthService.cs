using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Merakodesoft.Auth.Contracts.DTOs;
using Mikaela.Prestamos.UI.Shared.Models;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Services
{
    public class MauiAuthService : IAuthService
    {
        private readonly HttpClient _httpClient;
        private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        private const string RememberKey = "prestamos_remember";
        private const string EmailKey = "prestamos_email";
        private const string TokenKey = "access_token";
        private const string RefreshTokenKey = "refresh_token";

        public MauiAuthService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<LoginResult> LoginAsync(string email, string password, bool rememberMe = false)
        {
            try
            {
                var request = new LoginRequest
                {
                    Email = email,
                    Password = password,
                    ProductCode = "prestamos"
                };

                var response = await _httpClient.PostAsJsonAsync("api/auth/login", request);
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadFromJsonAsync<LoginResult>(_jsonOptions);
                    return errorContent ?? new LoginResult { Success = false, Error = "Error de autenticación" };
                }

                var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>(_jsonOptions);
                if (apiResponse?.Success != true || apiResponse.Data == null)
                {
                    return new LoginResult { Success = false, Error = apiResponse?.Error ?? "Credenciales inválidas" };
                }

                var data = apiResponse.Data;
                await SecureStorage.SetAsync(TokenKey, data.AccessToken);
                await SecureStorage.SetAsync(RefreshTokenKey, data.RefreshToken);
                await SaveRememberMeAsync(rememberMe, email);

                var jwtPermissions = ExtractJwtClaims(data.AccessToken, "permission");
                var jwtRoles = ExtractJwtClaims(data.AccessToken, ClaimTypes.Role);

                return new LoginResult
                {
                    Success = true,
                    User = new UserInfo
                    {
                        UserId = data.User.UserId,
                        TenantId = data.User.TenantId,
                        Email = data.User.Email,
                        FullName = data.User.FullName,
                        TenantName = data.User.TenantName,
                        Roles = jwtRoles,
                        Permissions = jwtPermissions
                    }
                };
            }
            catch (HttpRequestException)
            {
                return new LoginResult { Success = false, Error = "No se pudo conectar con el servidor" };
            }
        }

        public async Task LogoutAsync()
        {
            try
            {
                await _httpClient.PostAsync("api/auth/logout", null);
            }
            catch { }
            finally
            {
                SecureStorage.Remove(TokenKey);
                SecureStorage.Remove(RefreshTokenKey);
            }
        }

        public async Task<UserInfo?> GetCurrentUserAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("api/auth/me");
                if (!response.IsSuccessStatusCode) return null;

                var content = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
                if (content.TryGetProperty("data", out var data))
                    return JsonSerializer.Deserialize<UserInfo>(data.GetRawText(), _jsonOptions);

                return null;
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> IsAuthenticatedAsync()
        {
            var token = await SecureStorage.GetAsync(TokenKey);
            return !string.IsNullOrWhiteSpace(token);
        }

        public Task<bool> GetRememberMeAsync()
        {
            var val = Preferences.Get(RememberKey, "false");
            return Task.FromResult(val == "true");
        }

        public Task<string?> GetSavedEmailAsync()
        {
            var remember = Preferences.Get(RememberKey, "false");
            if (remember != "true")
                return Task.FromResult<string?>(null);

            return Task.FromResult<string?>(Preferences.Get(EmailKey, null));
        }

        private Task SaveRememberMeAsync(bool rememberMe, string email)
        {
            Preferences.Set(RememberKey, rememberMe ? "true" : "false");
            if (rememberMe)
                Preferences.Set(EmailKey, email);
            else
                Preferences.Remove(EmailKey);

            return Task.CompletedTask;
        }

        private static List<string> ExtractJwtClaims(string jwt, string claimType)
        {
            var parts = jwt.Split('.');
            if (parts.Length < 2) return new();

            var payload = parts[1];
            var padded = (payload.Length % 4) switch
            {
                2 => payload + "==",
                3 => payload + "=",
                _ => payload
            };
            padded = padded.Replace('-', '+').Replace('_', '/');

            try
            {
                var jsonBytes = Convert.FromBase64String(padded);
                var json = JsonSerializer.Deserialize<JsonElement>(jsonBytes);

                if (json.TryGetProperty(claimType, out var element))
                {
                    if (element.ValueKind == JsonValueKind.Array)
                        return element.EnumerateArray().Select(e => e.GetString()).Where(s => s is not null).ToList()!;
                    if (element.ValueKind == JsonValueKind.String)
                    {
                        var value = element.GetString();
                        return value is not null ? new List<string> { value } : new();
                    }
                }
            }
            catch { }

            return new();
        }

        private class ApiResponse<T>
        {
            public T? Data { get; set; }
            public bool Success { get; set; }
            public string? Error { get; set; }
        }
    }
}
