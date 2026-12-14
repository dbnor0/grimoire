using Grimoire.Common.Outbox;

namespace Grimoire.Common.Sync;

/// <summary>The state of the outbox → Elasticsearch sync.</summary>
public class SyncStatus
{
    /// <summary>Paused through the diagnostics API: events pile up as Pending until resumed.</summary>
    public bool Paused { get; set; }

    /// <summary>Events waiting to be delivered (including ones backing off after a failure).</summary>
    public int Pending { get; set; }

    /// <summary>Age of the oldest pending event; null when nothing is pending.</summary>
    public long? OldestPendingAgeMs { get; set; }

    /// <summary>Events that failed too often and are no longer retried.</summary>
    public int Parked { get; set; }

    /// <summary>Lag of events processed in the last 5 minutes.</summary>
    public SyncLag LagMs { get; set; } = new SyncLag();

    /// <summary>The 20 newest events, any status; lag per event is <c>processedAt − occurredAt</c>.</summary>
    public List<OutboxEvent> Recent { get; set; } = [];
}
