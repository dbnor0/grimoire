using Grimoire.Common.Cards;

namespace Grimoire.Common.CollectionCards;

/// <summary>One page of a collection search: like <see cref="CardSearchPage"/>, with the user's entries on each card.</summary>
public class OwnedCardPage
{
    public List<OwnedCard> Items { get; set; } = [];

    /// <summary>Owned cards matching the search (cards, not entries or copies).</summary>
    public CardSearchTotal Total { get; set; } = new CardSearchTotal();

    public CardSearchFacets Facets { get; set; } = new CardSearchFacets();

    /// <summary>Pass as <c>cursor</c> for the next page; null on the last page.</summary>
    public string? NextCursor { get; set; }

    /// <summary>Time Elasticsearch reports spending on the query; 0 when an empty collection skipped it.</summary>
    public long TookMs { get; set; }
}
