namespace Grimoire.Common.Cards;

/// <summary>An Oracle card (one per <see cref="OracleId"/>, not per printing). Also the EF model of the <c>cards</c> table.</summary>
public class Card
{
    /// <summary>UUIDv7 string, assigned by Grimoire.</summary>
    public string Id { get; set; } = null!;

    /// <summary>
    /// Scryfall's <c>oracle_id</c>: the rules identity shared by all printings. Unique; the import matches on it.
    /// Null for cards created through the API.
    /// </summary>
    public string? OracleId { get; set; }

    public string? ScryfallId { get; set; }

    /// <summary>Editing a Scryfall card through the API switches it to <see cref="CardSource.Manual"/>.</summary>
    public CardSource Source { get; set; }

    public string Name { get; set; } = null!;
    public string? ManaCost { get; set; }

    /// <summary>Can be fractional on Un-set cards.</summary>
    public decimal ManaValue { get; set; }

    public string TypeLine { get; set; } = null!;
    public string? OracleText { get; set; }

    /// <summary>Raw strings: <c>"*"</c> and <c>"1+*"</c> are valid.</summary>
    public string? Power { get; set; }
    public string? Toughness { get; set; }
    public string? Loyalty { get; set; }

    public List<string> Colors { get; set; } = [];
    public List<string> ColorIdentity { get; set; } = [];
    public List<string> Keywords { get; set; } = [];

    /// <summary>Format name (e.g. <c>modern</c>) → status.</summary>
    public Dictionary<string, Legality> Legalities { get; set; } = [];

    public string Rarity { get; set; } = null!;
    public string SetCode { get; set; } = null!;
    public DateOnly? ReleasedAt { get; set; }
    public decimal? PriceUsd { get; set; }
    public string? ImageUrl { get; set; }
    public int? EdhrecRank { get; set; }
    public List<CardFace> Faces { get; set; } = [];

    /// <summary>SHA-256 of the mapped Scryfall fields; the import skips cards whose hash is unchanged.</summary>
    public string ContentHash { get; set; } = null!;

    /// <summary>Unix milliseconds.</summary>
    public long CreatedAt { get; set; }

    /// <summary>Unix milliseconds. Strictly increasing per card; doubles as the ES external version.</summary>
    public long UpdatedAt { get; set; }

    /// <summary>Opaque concurrency token (a new UUIDv7 on every write). Exposed as the ETag.</summary>
    public string Version { get; set; } = null!;
}
