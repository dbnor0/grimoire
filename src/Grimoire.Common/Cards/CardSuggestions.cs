namespace Grimoire.Common.Cards;

/// <summary>Autocomplete results for a prefix, best match first. Bounded by the limit (at most 20), so not paginated.</summary>
public class CardSuggestions
{
    public List<CardSuggestion> Items { get; set; } = [];

    /// <summary>Time Elasticsearch reports spending on the query.</summary>
    public long TookMs { get; set; }
}
