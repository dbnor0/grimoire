using Grimoire.Common.Cards;

namespace Grimoire.Server.Search.Cards;

/// <summary>
/// The <c>cards</c> index document. Differs from <see cref="Card"/>: parsed types, flattened legalities,
/// numeric power/toughness, <c>nameSuggest</c>. Serialized camelCase; the mapping is in Templates/grimoire-cards.json.
/// </summary>
public class CardDocument
{
    public string Id { get; set; } = null!;
    public string? OracleId { get; set; }
    public string Source { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string NameSuggest { get; set; } = null!;
    public string? ManaCost { get; set; }
    public double ManaValue { get; set; }
    public string TypeLine { get; set; } = null!;
    public List<string> Supertypes { get; set; } = [];
    public List<string> Types { get; set; } = [];
    public List<string> Subtypes { get; set; } = [];
    public string? OracleText { get; set; }
    public string? Power { get; set; }
    public string? Toughness { get; set; }
    public string? Loyalty { get; set; }
    public double? PowerValue { get; set; }
    public double? ToughnessValue { get; set; }
    public List<string> Colors { get; set; } = [];
    public List<string> ColorIdentity { get; set; } = [];
    public int ColorCount { get; set; }
    public List<string> Keywords { get; set; } = [];
    public List<string> LegalIn { get; set; } = [];
    public List<string> BannedIn { get; set; } = [];
    public List<string> RestrictedIn { get; set; } = [];
    public string Rarity { get; set; } = null!;
    public string SetCode { get; set; } = null!;
    public DateOnly? ReleasedAt { get; set; }
    public decimal? PriceUsd { get; set; }
    public int? EdhrecRank { get; set; }
    public string? ImageUrl { get; set; }
    public List<CardFace> Faces { get; set; } = [];

    /// <summary>Unix ms; also the external version the document is written with.</summary>
    public long UpdatedAt { get; set; }

    /// <summary>The DB concurrency token, for the consistency check.</summary>
    public string Version { get; set; } = null!;

    public DateTimeOffset IndexedAt { get; set; }
}
