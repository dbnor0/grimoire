using Grimoire.Common.Cards;
using Grimoire.Common.CollectionCards;
using Grimoire.Common.Users;
using Grimoire.Server.Cards;
using Grimoire.Server.Database.CollectionCards;
using Grimoire.Server.Database.Users;
using Grimoire.Server.Search.Cards;
using Grimoire.Server.Users;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.CollectionCards.SearchCollection;

public class SearchCollectionAction : ISearchCollectionAction
{
    private readonly IUserRepository _userRepository;
    private readonly ICollectionCardRepository _collectionCardRepository;
    private readonly ICardSearch _cardSearch;
    private readonly ILogger<SearchCollectionAction> _logger;

    public SearchCollectionAction(
        IUserRepository userRepository,
        ICollectionCardRepository collectionCardRepository,
        ICardSearch cardSearch,
        ILogger<SearchCollectionAction> logger)
    {
        _userRepository = userRepository;
        _collectionCardRepository = collectionCardRepository;
        _cardSearch = cardSearch;
        _logger = logger;
    }

    public async Task<OwnedCardPage> ExecuteAsync(string userId, CardSearchCriteria criteria, CancellationToken ct)
    {
        CardSearchCriteria normalized = CardSearchCriteriaValidator.Validate(criteria);

        _logger.LogDebug("CALL SearchCollectionAction -> IUserRepository.GetByIdAsync userId={UserId}", userId);
        User? user = await _userRepository.GetByIdAsync(userId, ct);
        _logger.LogDebug("CALL SearchCollectionAction <- IUserRepository.GetByIdAsync found={Found}", user is not null);
        if (user is null)
            throw new UserNotFoundException(userId);

        _logger.LogDebug("CALL SearchCollectionAction -> ICollectionCardRepository.GetCardIdsAsync userId={UserId}", userId);
        List<string> ownedCardIds = await _collectionCardRepository.GetCardIdsAsync(userId, ct);
        _logger.LogDebug("CALL SearchCollectionAction <- ICollectionCardRepository.GetCardIdsAsync cards={Cards}", ownedCardIds.Count);

        // Nothing owned: nothing can match, and an empty terms filter would match nothing anyway. Skip ES.
        if (ownedCardIds.Count == 0)
            return new OwnedCardPage();

        // The user restriction is set here, after validation, and only here: no collection search runs without it.
        normalized.CardIds = ownedCardIds;

        _logger.LogDebug("CALL SearchCollectionAction -> ICardSearch.SearchAsync q={Q} owned={Owned}", normalized.Q, ownedCardIds.Count);
        CardSearchPage page = await _cardSearch.SearchAsync(normalized, ct);
        _logger.LogDebug("CALL SearchCollectionAction <- ICardSearch.SearchAsync items={Items} total={Total}", page.Items.Count, page.Total.Value);

        // Entry fields (finish, condition, quantity, notes) live only in MariaDB: fetch them for this page's cards.
        List<string> pageCardIds = page.Items.Select(c => c.Id).ToList();
        _logger.LogDebug("CALL SearchCollectionAction -> ICollectionCardRepository.ListByCardIdsAsync cards={Cards}", pageCardIds.Count);
        List<CollectionCard> entries = pageCardIds.Count == 0 ? [] : await _collectionCardRepository.ListByCardIdsAsync(userId, pageCardIds, ct);
        _logger.LogDebug("CALL SearchCollectionAction <- ICollectionCardRepository.ListByCardIdsAsync entries={Entries}", entries.Count);

        ILookup<string, CollectionCard> entriesByCard = entries.ToLookup(e => e.CardId);
        return new OwnedCardPage
        {
            // A card removed from the collection between the two reads keeps an empty entry list.
            Items = page.Items.Select(card => new OwnedCard { Card = card, Entries = entriesByCard[card.Id].ToList() }).ToList(),
            Total = page.Total,
            Facets = page.Facets,
            NextCursor = page.NextCursor,
            TookMs = page.TookMs,
        };
    }
}
