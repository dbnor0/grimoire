using Grimoire.Common.CollectionCards;
using Grimoire.Server.CollectionCards.GetCollection;
using Grimoire.Server.Host.Http;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.CollectionCards;

[ApiController]
[Route("api/users/{userId}/collection")]
[Tags("CollectionCards")]
public class GetCollectionController : ControllerBase
{
    private readonly IGetCollectionAction _action;
    private readonly ILogger<GetCollectionController> _logger;

    public GetCollectionController(IGetCollectionAction action, ILogger<GetCollectionController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>
    /// The user's collection in creation order, keyset-paginated: pass <c>nextCursor</c> back as <c>cursor</c>.
    /// The ETag (and <c>version</c>) is the whole collection's version, on every page.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<CollectionCardPage>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(string userId, [FromQuery] int? pageSize, [FromQuery] string? cursor, CancellationToken ct)
    {
        _logger.LogDebug("CALL GetCollectionController -> IGetCollectionAction.ExecuteAsync userId={UserId} pageSize={PageSize} cursor={Cursor}", userId, pageSize, cursor);
        CollectionCardPage page = await _action.ExecuteAsync(userId, pageSize, cursor, ct);
        _logger.LogDebug("CALL GetCollectionController <- IGetCollectionAction.ExecuteAsync items={Items}", page.Items.Count);

        Response.Headers.ETag = EntityTag.Format(page.Version);
        return Ok(page);
    }
}
