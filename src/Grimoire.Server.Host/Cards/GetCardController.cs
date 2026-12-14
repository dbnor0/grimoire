using Grimoire.Common.Cards;
using Grimoire.Server.Cards.GetCard;
using Grimoire.Server.Host.Http;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Cards;

[ApiController]
[Route("api/cards/{id}")]
[Tags("Cards")]
public class GetCardController : ControllerBase
{
    private readonly IGetCardAction _action;
    private readonly ILogger<GetCardController> _logger;

    public GetCardController(IGetCardAction action, ILogger<GetCardController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>Reads from MariaDB, the source of truth, so it reflects a write immediately (search may lag).</summary>
    [HttpGet]
    [ProducesResponseType<Card>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(string id, CancellationToken ct)
    {
        _logger.LogDebug("CALL GetCardController -> IGetCardAction.ExecuteAsync cardId={CardId}", id);
        Card card = await _action.ExecuteAsync(id, ct);
        _logger.LogDebug("CALL GetCardController <- IGetCardAction.ExecuteAsync cardId={CardId}", id);

        Response.Headers.ETag = EntityTag.Format(card.Version);
        return Ok(card);
    }
}
