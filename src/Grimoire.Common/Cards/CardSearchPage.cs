namespace Grimoire.Common.Cards;

/// <summary>One page of card search results.</summary>
public class CardSearchPage
{
    /// <summary>Cards rebuilt from the search index (no <c>createdAt</c> or <c>contentHash</c>; legalities without NotLegal).</summary>
    public List<Card> Items { get; set; } = [];

    public CardSearchTotal Total { get; set; } = new CardSearchTotal();

    public CardSearchFacets Facets { get; set; } = new CardSearchFacets();

    /// <summary>Pass as <c>cursor</c> for the next page; null on the last page.</summary>
    public string? NextCursor { get; set; }

    /// <summary>Time Elasticsearch reports spending on the query.</summary>
    public long TookMs { get; set; }
}
