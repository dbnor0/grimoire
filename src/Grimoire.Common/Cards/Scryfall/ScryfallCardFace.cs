namespace Grimoire.Common.Cards.Scryfall;

public class ScryfallCardFace
{
    public string? OracleId { get; set; }
    public string? Name { get; set; }
    public string? ManaCost { get; set; }
    public string? TypeLine { get; set; }
    public string? OracleText { get; set; }
    public string? Power { get; set; }
    public string? Toughness { get; set; }
    public string? Loyalty { get; set; }
    public List<string>? Colors { get; set; }
    public ScryfallImageUris? ImageUris { get; set; }
}
