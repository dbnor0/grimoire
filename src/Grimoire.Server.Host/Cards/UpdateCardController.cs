using Grimoire.Common.Cards;
using Grimoire.Server.Cards.UpdateCard;
using Grimoire.Server.Host.Http;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Cards;

[ApiController]
[Route("api/cards/{id}")]
[Tags("Cards")]
public class UpdateCardController : ControllerBase
{
    private readonly IUpdateCardAction _action;
    private readonly ILogger<UpdateCardController> _logger;

    public UpdateCardController(IUpdateCardAction action, ILogger<UpdateCardController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>
    /// Full replace of the writable fields (same body as create). The card becomes Manual, so the import
    /// stops overwriting it. Optional If-Match with the ETag from GET; a mismatch returns 412.
    /// </summary>
    [HttpPut]
    [ProducesResponseType<Card>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> Put(string id, [FromBody] Card card, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct)
    {
        string? expectedVersion = EntityTag.ParseIfMatch(ifMatch);

        _logger.LogDebug("CALL UpdateCardController -> IUpdateCardAction.ExecuteAsync cardId={CardId} ifMatch={IfMatch}", id, expectedVersion);
        Card updated = await _action.ExecuteAsync(id, card, expectedVersion, ct);
        _logger.LogDebug("CALL UpdateCardController <- IUpdateCardAction.ExecuteAsync cardId={CardId} version={Version}", id, updated.Version);

        Response.Headers.ETag = EntityTag.Format(updated.Version);
        return Ok(updated);
    }
}
