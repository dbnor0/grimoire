namespace Grimoire.Common.Outbox;

/// <summary>
/// "This card changed": written in the same <c>SaveChanges</c> as the card change, and later
/// delivered to Elasticsearch by the outbox processor. It never carries the document; the processor
/// re-reads the card from MariaDB.
/// </summary>
public class OutboxEvent
{
    /// <summary>Auto-increment; this is the processing order.</summary>
    public long Id { get; set; }

    /// <summary>No foreign key: a delete event must outlive its card.</summary>
    public string CardId { get; set; } = null!;

    public OutboxOperation Operation { get; set; }
    public OutboxStatus Status { get; set; }

    /// <summary>Unix milliseconds.</summary>
    public long OccurredAt { get; set; }

    /// <summary>Unix milliseconds; set when a batch claims the event.</summary>
    public long? PickedAt { get; set; }

    /// <summary>Unix milliseconds. Lag = <c>ProcessedAt − OccurredAt</c>.</summary>
    public long? ProcessedAt { get; set; }

    public int Attempts { get; set; }

    /// <summary>Unix milliseconds; the event is not claimed before this (exponential backoff).</summary>
    public long NextAttemptAt { get; set; }

    public string? LastError { get; set; }
}
