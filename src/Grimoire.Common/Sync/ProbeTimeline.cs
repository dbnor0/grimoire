namespace Grimoire.Common.Sync;

/// <summary>
/// How long one write took to become visible, in ms. <see cref="QueuedMs"/> and <see cref="IndexedMs"/> come from the
/// outbox event; the visibility times count from the commit. Null means not reached before the 10 s timeout.
/// </summary>
public class ProbeTimeline
{
    /// <summary>The throwaway Manual card the probe wrote (deleted again afterwards).</summary>
    public string CardId { get; set; } = null!;

    /// <summary>The write: card + outbox event in one <c>SaveChanges</c>.</summary>
    public long CommitMs { get; set; }

    /// <summary>Waiting in the outbox: <c>PickedAt − OccurredAt</c>.</summary>
    public long? QueuedMs { get; set; }

    /// <summary>The processor's batch: <c>ProcessedAt − PickedAt</c>.</summary>
    public long? IndexedMs { get; set; }

    /// <summary>Until a realtime GET by id on the index returns the document.</summary>
    public long? GetVisibleMs { get; set; }

    /// <summary>Until a search finds it: after the index refresh (every 1 s by default).</summary>
    public long? SearchVisibleMs { get; set; }

    public long TotalMs { get; set; }
    public bool TimedOut { get; set; }
}
