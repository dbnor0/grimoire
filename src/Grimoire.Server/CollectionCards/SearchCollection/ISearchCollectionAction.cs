using Grimoire.Common.Cards;
using Grimoire.Common.CollectionCards;

namespace Grimoire.Server.CollectionCards.SearchCollection;

public interface ISearchCollectionAction
{
    /// <summary>
    /// Card search restricted to the cards the user owns: same parameters as card search, each hit carrying the
    /// user's entries for that card. Queries the cards index; there is no collection index.
    /// </summary>
    /// <exception cref="Grimoire.Server.Users.UserNotFoundException">No user has this id.</exception>
    /// <exception cref="System.ComponentModel.DataAnnotations.ValidationException">A parameter is invalid.</exception>
    Task<OwnedCardPage> ExecuteAsync(string userId, CardSearchCriteria criteria, CancellationToken ct);
}
