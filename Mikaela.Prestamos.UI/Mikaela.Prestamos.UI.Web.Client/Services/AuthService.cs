using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.JSInterop;
using Mikaela.Prestamos.UI.Shared.Models;
using Mikaela.Prestamos.UI.Shared.Services;

namespace Mikaela.Prestamos.UI.Web.Client.Services
{
    public class AuthService : IAuthService
    {
        private readonly HttpClient _httpClient;
        private readonly IJSRuntime? _jsRuntime;
        private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

        private const string RememberKey = "prestamos_remember";
        private const string EmailKey = "prestamos_email";

        public AuthService(HttpClient httpClient, IJSRuntime? jsRuntime = null)
        {
            _httpClient = httpClient;
            _jsRuntime = jsRuntime;
        }

        public async Task<LoginResult> LoginAsync(string email, string password, bool rememberMe = false)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/auth/login", new { email, password });
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadFromJsonAsync<LoginResult>(_jsonOptions);
                    return errorContent ?? new LoginResult { Success = false, Error = "Error de autenticación" };
                }
                var result = await response.Content.ReadFromJsonAsync<LoginResult>(_jsonOptions)
                    ?? new LoginResult { Success = false, Error = "Respuesta inválida" };

                if (result.Success)
                {
                    await SaveRememberMeAsync(rememberMe, email);
                }

                return result;
            }
            catch (HttpRequestException)
            {
                return new LoginResult { Success = false, Error = "No se pudo conectar con el servidor" };
            }
        }

        private async Task SaveRememberMeAsync(bool rememberMe, string email)
        {
            if (_jsRuntime is null) return;
            try
            {
                if (rememberMe)
                {
                    await _jsRuntime.InvokeVoidAsync("localStorage.setItem", RememberKey, "true");
                    await _jsRuntime.InvokeVoidAsync("localStorage.setItem", EmailKey, email);
                }
                else
                {
                    await _jsRuntime.InvokeVoidAsync("localStorage.setItem", RememberKey, "false");
                    await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", EmailKey);
                }
            }
            catch { }
        }

        public async Task<bool> GetRememberMeAsync()
        {
            if (_jsRuntime is null) return false;
            try
            {
                var val = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", RememberKey);
                return val == "true";
            }
            catch { return false; }
        }

        public async Task<string?> GetSavedEmailAsync()
        {
            if (_jsRuntime is null) return null;
            try
            {
                var remember = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", RememberKey);
                if (remember == "true")
                    return await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", EmailKey);
            }
            catch { }
            return null;
        }

        public async Task LogoutAsync()
        {
            try
            {
                await _httpClient.PostAsync("api/auth/logout", null);
            }
            catch { }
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
            var user = await GetCurrentUserAsync();
            return user != null;
        }
    }
}
