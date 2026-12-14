namespace Grimoire.Common.CollectionCards;

/// <summary>
/// A user owning copies of a card: the join between <c>User</c> and <c>Card</c>.
/// One row per (user, card, finish, condition).
/// </summary>
public class CollectionCard
{
    /// <summary>UUIDv7 string.</summary>
    public string Id { get; set; } = null!;

    public string UserId { get; set; } = null!;
    public string CardId { get; set; } = null!;
    public Finish Finish { get; set; }
    public Condition Condition { get; set; }

    /// <summary>1–9999.</summary>
    public int Quantity { get; set; }

    /// <summary>Up to 500 characters.</summary>
    public string? Notes { get; set; }

    /// <summary>Unix milliseconds.</summary>
    public long CreatedAt { get; set; }

    /// <summary>Unix milliseconds.</summary>
    public long UpdatedAt { get; set; }

    /// <summary>Opaque concurrency token (a new UUIDv7 on every write). Exposed as the ETag.</summary>
    public string Version { get; set; } = null!;
}
