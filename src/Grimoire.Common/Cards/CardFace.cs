namespace Grimoire.Common.Cards;

/// <summary>One face of a multi-face card (split, transform, modal DFC, adventure, ...). Stored for display only.</summary>
public class CardFace
{
    public string Name { get; set; } = null!;
    public string? ManaCost { get; set; }
    public string? TypeLine { get; set; }
    public string? OracleText { get; set; }
    public string? Power { get; set; }
    public string? Toughness { get; set; }
    public string? Loyalty { get; set; }
    public List<string> Colors { get; set; } = [];
    public string? ImageUrl { get; set; }
}
