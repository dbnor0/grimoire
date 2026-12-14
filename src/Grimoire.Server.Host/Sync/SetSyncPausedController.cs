using Grimoire.Server.Sync.SetSyncPaused;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Sync;

[ApiController]
[Route("api/diagnostics/sync/paused")]
[Tags("Diagnostics")]
public class SetSyncPausedController : ControllerBase
{
    private readonly ISetSyncPausedAction _action;
    private readonly ILogger<SetSyncPausedController> _logger;

    public SetSyncPausedController(ISetSyncPausedAction action, ILogger<SetSyncPausedController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>
    /// Body <c>true</c> pauses the outbox processor, <c>false</c> resumes it. Writes keep committing their outbox
    /// events while paused; they wait as Pending. Not persisted: a restart resumes.
    /// </summary>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Put([FromBody] bool paused, CancellationToken ct)
    {
        _logger.LogDebug("CALL SetSyncPausedController -> ISetSyncPausedAction.ExecuteAsync paused={Paused}", paused);
        await _action.ExecuteAsync(paused, ct);
        _logger.LogDebug("CALL SetSyncPausedController <- ISetSyncPausedAction.ExecuteAsync");

        return NoContent();
    }
}
