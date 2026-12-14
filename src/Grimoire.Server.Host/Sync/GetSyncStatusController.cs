using Grimoire.Common.Sync;
using Grimoire.Server.Sync.GetSyncStatus;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Sync;

[ApiController]
[Route("api/diagnostics/sync")]
[Tags("Diagnostics")]
public class GetSyncStatusController : ControllerBase
{
    private readonly IGetSyncStatusAction _action;
    private readonly ILogger<GetSyncStatusController> _logger;

    public GetSyncStatusController(IGetSyncStatusAction action, ILogger<GetSyncStatusController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>Sync state: paused, pending, oldest pending age, parked, lag p50/p95/max (last 5 min), 20 newest events.</summary>
    [HttpGet]
    [ProducesResponseType<SyncStatus>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        _logger.LogDebug("CALL GetSyncStatusController -> IGetSyncStatusAction.ExecuteAsync");
        SyncStatus status = await _action.ExecuteAsync(ct);
        _logger.LogDebug("CALL GetSyncStatusController <- IGetSyncStatusAction.ExecuteAsync pending={Pending}", status.Pending);

        return Ok(status);
    }
}
