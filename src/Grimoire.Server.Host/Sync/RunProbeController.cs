using Grimoire.Common.Sync;
using Grimoire.Server.Sync.RunProbe;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Sync;

[ApiController]
[Route("api/diagnostics/probe")]
[Tags("Diagnostics")]
public class RunProbeController : ControllerBase
{
    private readonly IRunProbeAction _action;
    private readonly ILogger<RunProbeController> _logger;

    public RunProbeController(IRunProbeAction action, ILogger<RunProbeController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>
    /// Writes a throwaway card and measures until it is visible: commit, outbox queue, indexing, GET by id (realtime)
    /// and search (after refresh). Takes up to ~10 s; the card is deleted afterwards.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<ProbeTimeline>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Post(CancellationToken ct)
    {
        _logger.LogDebug("CALL RunProbeController -> IRunProbeAction.ExecuteAsync");
        ProbeTimeline timeline = await _action.ExecuteAsync(ct);
        _logger.LogDebug("CALL RunProbeController <- IRunProbeAction.ExecuteAsync totalMs={TotalMs}", timeline.TotalMs);

        return Ok(timeline);
    }
}
