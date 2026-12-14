using Grimoire.Common.Sync;
using Grimoire.Server.Sync.RepairConsistency;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Sync;

[ApiController]
[Route("api/diagnostics/consistency/repair")]
[Tags("Diagnostics")]
public class RepairConsistencyController : ControllerBase
{
    private readonly IRepairConsistencyAction _action;
    private readonly ILogger<RepairConsistencyController> _logger;

    public RepairConsistencyController(IRepairConsistencyAction action, ILogger<RepairConsistencyController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>Runs the consistency check and queues an outbox event for every differing card (the report shows the state before the repair).</summary>
    [HttpPost]
    [ProducesResponseType<ConsistencyReport>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Post(CancellationToken ct)
    {
        _logger.LogDebug("CALL RepairConsistencyController -> IRepairConsistencyAction.ExecuteAsync");
        ConsistencyReport report = await _action.ExecuteAsync(ct);
        _logger.LogDebug("CALL RepairConsistencyController <- IRepairConsistencyAction.ExecuteAsync queued={Queued}", report.Queued);

        return Ok(report);
    }
}
