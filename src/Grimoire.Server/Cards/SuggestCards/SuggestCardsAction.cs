using System.ComponentModel.DataAnnotations;
using Grimoire.Common.Cards;
using Grimoire.Server.Search.Cards;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Cards.SuggestCards;

public class SuggestCardsAction : ISuggestCardsAction
{
    private const int MaxPrefixLength = 100;
    private const int DefaultLimit = 10;
    private const int MaxLimit = 20;

    private readonly ICardSearch _cardSearch;
    private readonly ILogger<SuggestCardsAction> _logger;

    public SuggestCardsAction(ICardSearch cardSearch, ILogger<SuggestCardsAction> logger)
    {
        _cardSearch = cardSearch;
        _logger = logger;
    }

    public async Task<CardSuggestions> ExecuteAsync(string? prefix, int? limit, CancellationToken ct)
    {
        string trimmed = string.IsNullOrWhiteSpace(prefix)
            ? throw Invalid("prefix", "prefix is required.")
            : prefix.Trim();
        if (trimmed.Length > MaxPrefixLength)
            throw Invalid("prefix", $"prefix must be at most {MaxPrefixLength} characters.");

        int size = limit ?? DefaultLimit;
        if (size is < 1 or > MaxLimit)
            throw Invalid("limit", $"limit must be between 1 and {MaxLimit}.");

        _logger.LogDebug("CALL SuggestCardsAction -> ICardSearch.SuggestAsync prefix={Prefix} limit={Limit}", trimmed, size);
        CardSuggestions suggestions = await _cardSearch.SuggestAsync(trimmed, size, ct);
        _logger.LogDebug("CALL SuggestCardsAction <- ICardSearch.SuggestAsync items={Items}", suggestions.Items.Count);

        return suggestions;
    }

    private static ValidationException Invalid(string member, string message) =>
        new(new ValidationResult(message, [member]), null, null);
}
