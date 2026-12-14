using Grimoire.Common.Cards;
using Grimoire.Server.Cards.SearchCards;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Cards;

[ApiController]
[Route("api/cards/search")]
[Tags("Cards")]
public class SearchCardsController : ControllerBase
{
    private readonly ISearchCardsAction _action;
    private readonly ILogger<SearchCardsController> _logger;

    public SearchCardsController(ISearchCardsAction action, ILogger<SearchCardsController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>
    /// Full-text card search over Elasticsearch (fuzzy names, stemming, accent folding) with filters, facets and
    /// cursor paging. Params: q, colors (<c>R,G</c>), colorMatch (including | exact | atMost), type, mvMin, mvMax,
    /// format, rarity, sort (relevance | name | mv | price), pageSize, cursor.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<CardSearchPage>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get([FromQuery] CardSearchCriteria criteria, CancellationToken ct)
    {
        _logger.LogDebug("CALL SearchCardsController -> ISearchCardsAction.ExecuteAsync q={Q}", criteria.Q);
        CardSearchPage page = await _action.ExecuteAsync(criteria, ct);
        _logger.LogDebug("CALL SearchCardsController <- ISearchCardsAction.ExecuteAsync items={Items} total={Total}", page.Items.Count, page.Total.Value);

        return Ok(page);
    }
}
