using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    /// <response code="200">API is running</response>
    [HttpGet]
    [AllowAnonymous]
    [Produces("text/plain")]
    public ActionResult<string> Get()
    {
        return Ok("ok");
    }
}
