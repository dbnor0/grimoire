using Grimoire.Common.Health;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Grimoire.Server.Host.Health;

/// <summary>
/// MariaDB, Elasticsearch and file storage checks. Infrastructure, not a use case, so it reads
/// <see cref="HealthCheckService"/> directly instead of going through an action.
/// </summary>
[ApiController]
[Route("api/health")]
[Tags("Health")]
public class GetHealthController : ControllerBase
{
    private readonly HealthCheckService _healthCheckService;
    private readonly ILogger<GetHealthController> _logger;

    public GetHealthController(HealthCheckService healthCheckService, ILogger<GetHealthController> logger)
    {
        _healthCheckService = healthCheckService;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType<SystemHealth>(StatusCodes.Status200OK)]
    [ProducesResponseType<SystemHealth>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        _logger.LogDebug("CALL GetHealthController -> HealthCheckService.CheckHealthAsync");
        HealthReport report = await _healthCheckService.CheckHealthAsync(ct);
        _logger.LogDebug("CALL GetHealthController <- HealthCheckService.CheckHealthAsync status={Status}", report.Status);

        SystemHealth health = new SystemHealth
        {
            Status = report.Status.ToString(),
            TotalMs = Math.Round(report.TotalDuration.TotalMilliseconds, 1),
            Checks = report.Entries.ToDictionary(
                e => e.Key,
                e => new DependencyHealth
                {
                    Status = e.Value.Status.ToString(),
                    DurationMs = Math.Round(e.Value.Duration.TotalMilliseconds, 1),
                    Description = e.Value.Description,
                    Error = e.Value.Exception?.Message,
                }),
        };

        // Degraded (e.g. ES yellow) still serves traffic: 200. Unhealthy: 503.
        int statusCode = report.Status == HealthStatus.Unhealthy
            ? StatusCodes.Status503ServiceUnavailable
            : StatusCodes.Status200OK;

        return StatusCode(statusCode, health);
    }
}
