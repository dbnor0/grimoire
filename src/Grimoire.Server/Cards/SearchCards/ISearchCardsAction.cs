using Grimoire.Common.Cards;

namespace Grimoire.Server.Cards.SearchCards;

public interface ISearchCardsAction
{
    /// <summary>Validates and normalizes the criteria, then searches the <c>cards</c> index.</summary>
    /// <exception cref="System.ComponentModel.DataAnnotations.ValidationException">A parameter is invalid.</exception>
    Task<CardSearchPage> ExecuteAsync(CardSearchCriteria criteria, CancellationToken ct);
}
