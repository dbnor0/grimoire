using Grimoire.Common.Cards;
using Grimoire.Server.Search.Cards;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Cards.SearchCards;

public class SearchCardsAction : ISearchCardsAction
{
    private readonly ICardSearch _cardSearch;
    private readonly ILogger<SearchCardsAction> _logger;

    public SearchCardsAction(ICardSearch cardSearch, ILogger<SearchCardsAction> logger)
    {
        _cardSearch = cardSearch;
        _logger = logger;
    }

    public async Task<CardSearchPage> ExecuteAsync(CardSearchCriteria criteria, CancellationToken ct)
    {
        CardSearchCriteria normalized = CardSearchCriteriaValidator.Validate(criteria);

        _logger.LogDebug("CALL SearchCardsAction -> ICardSearch.SearchAsync q={Q} sort={Sort} pageSize={PageSize} cursor={HasCursor}",
            normalized.Q, normalized.Sort, normalized.PageSize, normalized.Cursor is not null);
        CardSearchPage page = await _cardSearch.SearchAsync(normalized, ct);
        _logger.LogDebug("CALL SearchCardsAction <- ICardSearch.SearchAsync items={Items} total={Total}", page.Items.Count, page.Total.Value);

        return page;
    }
}
