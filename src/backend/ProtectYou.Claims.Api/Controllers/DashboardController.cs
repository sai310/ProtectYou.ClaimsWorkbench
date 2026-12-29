using Microsoft.AspNetCore.Mvc;
using ProtectYou.Claims.Application.Abstractions;

namespace ProtectYou.Claims.Api.Controllers;

[ApiController]
[Route("api/v1/dashboard")]
public sealed class DashboardController(IDashboardService dashboard) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        Ok(await dashboard.GetDashboardAsync(cancellationToken));
}
