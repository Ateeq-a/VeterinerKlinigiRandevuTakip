
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigiRandevuTakip.Controllers.Api
{
    [ApiController]
    [Authorize]
    [Route("api/security")]
    public class ApiSecurityController : ControllerBase
    {
        private readonly IAntiforgery _antiforgery;

        public ApiSecurityController(IAntiforgery antiforgery)
        {
            _antiforgery = antiforgery;
        }

        [HttpGet("csrf-token")]
        public IActionResult GetCsrfToken()
        {
            var tokens = _antiforgery.GetAndStoreTokens(
                HttpContext);

            return Ok(new
            {
                requestToken = tokens.RequestToken
            });
        }
    }
}
