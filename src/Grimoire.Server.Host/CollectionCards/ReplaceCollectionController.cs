using Grimoire.Common.CollectionCards;
using Grimoire.Server.CollectionCards.ReplaceCollection;
using Grimoire.Server.Host.Http;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.CollectionCards;

[ApiController]
[Route("api/users/{userId}/collection")]
[Tags("CollectionCards")]
public class ReplaceCollectionController : ControllerBase
{
    private readonly IReplaceCollectionAction _action;
    private readonly ILogger<ReplaceCollectionController> _logger;

    public ReplaceCollectionController(IReplaceCollectionAction action, ILogger<ReplaceCollectionController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>
    /// Complete replace: the body is the whole collection, <c>[{ cardId, finish, condition, quantity, notes? }]</c>.
    /// Entries are matched by (cardId, finish, condition); anything not in the body is deleted.
    /// Optional If-Match with the ETag from GET; a mismatch returns 412.
    /// </summary>
    [HttpPut]
    [ProducesResponseType<CollectionChanges>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Put(
        string userId,
        [FromBody] List<CollectionCard>? entries,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken ct)
    {
        string? expectedVersion = EntityTag.ParseIfMatch(ifMatch);

        _logger.LogDebug("CALL ReplaceCollectionController -> IReplaceCollectionAction.ExecuteAsync userId={UserId}", userId);
        CollectionChanges changes = await _action.ExecuteAsync(userId, entries, expectedVersion, ct);
        _logger.LogDebug("CALL ReplaceCollectionController <- IReplaceCollectionAction.ExecuteAsync version={Version}", changes.Version);

        Response.Headers.ETag = EntityTag.Format(changes.Version);
        return Ok(changes);
    }
}
