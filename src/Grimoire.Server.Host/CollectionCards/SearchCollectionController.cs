using Grimoire.Common.Cards;
using Grimoire.Common.CollectionCards;
using Grimoire.Server.CollectionCards.SearchCollection;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.CollectionCards;

[ApiController]
[Route("api/users/{userId}/collection/search")]
[Tags("CollectionCards")]
public class SearchCollectionController : ControllerBase
{
    private readonly ISearchCollectionAction _action;
    private readonly ILogger<SearchCollectionController> _logger;

    public SearchCollectionController(ISearchCollectionAction action, ILogger<SearchCollectionController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>
    /// Card search over the cards the user owns (same parameters as <c>GET /api/cards/search</c>); each hit carries
    /// the user's entries for the card. Unknown user → 404.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<OwnedCardPage>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(string userId, [FromQuery] CardSearchCriteria criteria, CancellationToken ct)
    {
        _logger.LogDebug("CALL SearchCollectionController -> ISearchCollectionAction.ExecuteAsync userId={UserId} q={Q}", userId, criteria.Q);
        OwnedCardPage page = await _action.ExecuteAsync(userId, criteria, ct);
        _logger.LogDebug("CALL SearchCollectionController <- ISearchCollectionAction.ExecuteAsync items={Items} total={Total}", page.Items.Count, page.Total.Value);

        return Ok(page);
    }
}
