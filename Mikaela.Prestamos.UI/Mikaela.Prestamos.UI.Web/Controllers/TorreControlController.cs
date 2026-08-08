using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mikaela.Prestamos.UI.Web.Services;

namespace Mikaela.Prestamos.UI.Web.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/torre-control")]
    public class TorreControlController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ServerAccessTokenStore _accessTokenStore;

        public TorreControlController(IConfiguration configuration, ServerAccessTokenStore accessTokenStore)
        {
            _configuration = configuration;
            _accessTokenStore = accessTokenStore;
        }

        [HttpGet("token")]
        public IActionResult Token()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var accessToken = string.IsNullOrEmpty(userId) ? null : _accessTokenStore.Get(userId);
            if (string.IsNullOrEmpty(accessToken))
                return Unauthorized(new { success = false, error = "No hay sesión activa." });

            var apiUrl = _configuration.GetValue<string>("ApiUrl")
                        ?? _configuration.GetValue<string>("PrestamosApi:BaseAddress")
                        ?? _configuration.GetValue<string>("PrestamosApi:Url")
                        ?? "http://localhost:3031";
            var hubUrl = $"{apiUrl.TrimEnd('/')}/hubs/visitas";

            return Ok(new
            {
                success = true,
                data = new
                {
                    accessToken = accessToken,
                    hubUrl = hubUrl
                }
            });
        }
    }
}
