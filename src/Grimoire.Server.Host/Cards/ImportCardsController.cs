using Grimoire.Common.Cards;
using Grimoire.Server.Cards.ImportCards;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Cards;

[ApiController]
[Route("api/admin/import/cards")]
[Tags("Admin")]
public class ImportCardsController : ControllerBase
{
    private readonly IImportCardsAction _action;
    private readonly ILogger<ImportCardsController> _logger;

    public ImportCardsController(IImportCardsAction action, ILogger<ImportCardsController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>Starts a background import of the Scryfall file in file storage. Results are logged with the IMPORT prefix.</summary>
    [HttpPost]
    [ProducesResponseType<CardImportRun>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Post([FromQuery] int? limit, CancellationToken ct)
    {
        _logger.LogDebug("CALL ImportCardsController -> IImportCardsAction.ExecuteAsync limit={Limit}", limit);
        CardImportRun run = await _action.ExecuteAsync(limit, ct);
        _logger.LogDebug("CALL ImportCardsController <- IImportCardsAction.ExecuteAsync runId={RunId}", run.RunId);

        return Accepted(run);
    }
}
