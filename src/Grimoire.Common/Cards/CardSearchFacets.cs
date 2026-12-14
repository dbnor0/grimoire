namespace Grimoire.Common.Cards;

/// <summary>Counts over all hits of a search (not just the page).</summary>
public class CardSearchFacets
{
    public List<FacetCount> Colors { get; set; } = [];
    public List<FacetCount> Types { get; set; } = [];
    public List<FacetCount> Rarity { get; set; } = [];
    public List<FacetCount> ManaValue { get; set; } = [];
}
