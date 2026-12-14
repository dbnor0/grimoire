using Grimoire.Common.Cards;
using Grimoire.Server.Cards.ReindexCards;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Cards;

[ApiController]
[Route("api/admin/reindex/cards")]
[Tags("Admin")]
public class ReindexCardsController : ControllerBase
{
    private readonly IReindexCardsAction _action;
    private readonly ILogger<ReindexCardsController> _logger;

    public ReindexCardsController(IReindexCardsAction action, ILogger<ReindexCardsController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>
    /// Starts a background rebuild of the cards index from MariaDB with an atomic alias switch and outbox replay.
    /// Results are logged with the REINDEX prefix. 409 while one is running.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<CardReindexRun>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Post(CancellationToken ct)
    {
        _logger.LogDebug("CALL ReindexCardsController -> IReindexCardsAction.ExecuteAsync");
        CardReindexRun run = await _action.ExecuteAsync(ct);
        _logger.LogDebug("CALL ReindexCardsController <- IReindexCardsAction.ExecuteAsync runId={RunId}", run.RunId);

        return Accepted(run);
    }
}
