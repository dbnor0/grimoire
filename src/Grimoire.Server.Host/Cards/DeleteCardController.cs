using Grimoire.Server.Cards.DeleteCard;
using Grimoire.Server.Host.Http;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Cards;

[ApiController]
[Route("api/cards/{id}")]
[Tags("Cards")]
public class DeleteCardController : ControllerBase
{
    private readonly IDeleteCardAction _action;
    private readonly ILogger<DeleteCardController> _logger;

    public DeleteCardController(IDeleteCardAction action, ILogger<DeleteCardController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>
    /// Deletes a Manual card and removes it from every collection. Imported (Scryfall) cards return 409.
    /// Optional If-Match; a mismatch returns 412.
    /// </summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> Delete(string id, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken ct)
    {
        string? expectedVersion = EntityTag.ParseIfMatch(ifMatch);

        _logger.LogDebug("CALL DeleteCardController -> IDeleteCardAction.ExecuteAsync cardId={CardId} ifMatch={IfMatch}", id, expectedVersion);
        await _action.ExecuteAsync(id, expectedVersion, ct);
        _logger.LogDebug("CALL DeleteCardController <- IDeleteCardAction.ExecuteAsync cardId={CardId}", id);

        return NoContent();
    }
}
