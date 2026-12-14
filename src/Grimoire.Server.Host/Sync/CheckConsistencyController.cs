using Grimoire.Common.Sync;
using Grimoire.Server.Sync.CheckConsistency;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Sync;

[ApiController]
[Route("api/diagnostics/consistency")]
[Tags("Diagnostics")]
public class CheckConsistencyController : ControllerBase
{
    private readonly ICheckConsistencyAction _action;
    private readonly ILogger<CheckConsistencyController> _logger;

    public CheckConsistencyController(ICheckConsistencyAction action, ILogger<CheckConsistencyController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>Compares MariaDB and the index by id and version: missing, orphaned and stale cards (up to 50 ids each). Read-only.</summary>
    [HttpGet]
    [ProducesResponseType<ConsistencyReport>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        _logger.LogDebug("CALL CheckConsistencyController -> ICheckConsistencyAction.ExecuteAsync");
        ConsistencyReport report = await _action.ExecuteAsync(ct);
        _logger.LogDebug("CALL CheckConsistencyController <- ICheckConsistencyAction.ExecuteAsync consistent={Consistent}", report.IsConsistent);

        return Ok(report);
    }
}
