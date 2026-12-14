using Grimoire.Common.Cards;

namespace Grimoire.Server.Cards.SuggestCards;

public interface ISuggestCardsAction
{
    /// <summary>Card names for autocomplete.</summary>
    /// <param name="limit">1–20; null means 10.</param>
    /// <exception cref="System.ComponentModel.DataAnnotations.ValidationException">The prefix is missing or too long, or the limit is out of range.</exception>
    Task<CardSuggestions> ExecuteAsync(string? prefix, int? limit, CancellationToken ct);
}
