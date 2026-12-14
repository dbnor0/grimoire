namespace Grimoire.Common.Cards.Scryfall;

/// <summary>One line of Scryfall's oracle-cards JSON Lines file. Only the fields the import uses; names are snake_case in the file.</summary>
public class ScryfallCard
{
    public string? Id { get; set; }
    public string? OracleId { get; set; }
    public string? Name { get; set; }
    public string? Layout { get; set; }
    public string? ManaCost { get; set; }
    public decimal? Cmc { get; set; }
    public string? TypeLine { get; set; }
    public string? OracleText { get; set; }
    public string? Power { get; set; }
    public string? Toughness { get; set; }
    public string? Loyalty { get; set; }
    public List<string>? Colors { get; set; }
    public List<string>? ColorIdentity { get; set; }
    public List<string>? Keywords { get; set; }
    public Dictionary<string, string>? Legalities { get; set; }
    public string? Rarity { get; set; }
    public string? Set { get; set; }
    public DateOnly? ReleasedAt { get; set; }
    public ScryfallPrices? Prices { get; set; }
    public ScryfallImageUris? ImageUris { get; set; }
    public int? EdhrecRank { get; set; }
    public List<ScryfallCardFace>? CardFaces { get; set; }
}
