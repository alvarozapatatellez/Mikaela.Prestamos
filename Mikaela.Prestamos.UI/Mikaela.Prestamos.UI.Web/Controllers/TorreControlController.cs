using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mikaela.Prestamos.UI.Web.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/torre-control")]
    public class TorreControlController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public TorreControlController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet("token")]
        public IActionResult Token()
        {
            var accessToken = Request.Cookies["access_token"];
            if (string.IsNullOrEmpty(accessToken))
                return Unauthorized(new { success = false, error = "No hay sesión activa." });

            var apiUrl = _configuration.GetValue<string>("PrestamosApi:Url") ?? "http://localhost:3031";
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
