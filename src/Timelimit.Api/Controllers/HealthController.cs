using Microsoft.AspNetCore.Mvc;
using Timelimit.Domain.Shared.Constants;

namespace Timelimit.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController(IHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "Healthy",
            application = AppConstants.ApplicationName,
            environment = environment.EnvironmentName,
            timestampUtc = DateTimeOffset.UtcNow
        });
    }
}
