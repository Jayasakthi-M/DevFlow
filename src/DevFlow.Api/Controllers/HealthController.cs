using DevFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;

namespace DevFlow.Api.Controllers;

/// <summary>
/// Provides service and database connectivity health checks for DevFlow.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class HealthController(DevFlowDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);

        return Ok(new
        {
            service = "DevFlow API",
            status = "Healthy",
            databaseConnected = canConnect,
            timestampUtc = DateTime.UtcNow
        });
    }
}
