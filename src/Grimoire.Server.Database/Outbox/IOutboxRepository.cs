using Grimoire.Common.Outbox;
using Grimoire.Common.Sync;

namespace Grimoire.Server.Database.Outbox;

public interface IOutboxRepository
{
    /// <summary>
    /// Claims up to <paramref name="batchSize"/> pending events that are due (<c>NextAttemptAt &lt;= now</c>), oldest first,
    /// and sets their <c>PickedAt</c>. Single processor only: several would need <c>SELECT … FOR UPDATE SKIP LOCKED</c>.
    /// </summary>
    Task<List<OutboxEvent>> ClaimBatchAsync(int batchSize, long nowMs, CancellationToken ct);

    /// <summary>Saves the processor's changes (status, attempts, errors) to already claimed events.</summary>
    Task UpdateAsync(IReadOnlyList<OutboxEvent> events, CancellationToken ct);

    /// <summary>
    /// Reindex replay: puts every <c>Processed</c> event with <c>OccurredAt &gt;= sinceMs</c> back to <c>Pending</c>
    /// (due now, attempts reset), so changes delivered to the old index during a rebuild reach the new one.
    /// </summary>
    /// <returns>The number of events requeued.</returns>
    Task<int> RequeueSinceAsync(long sinceMs, long nowMs, CancellationToken ct);

    /// <summary>Adds new events (one <c>SaveChanges</c>). For repairs and replays; card writes add theirs themselves.</summary>
    Task AddAsync(IReadOnlyList<OutboxEvent> events, CancellationToken ct);

    /// <summary>The newest event for the card, or null.</summary>
    Task<OutboxEvent?> GetLatestForCardAsync(string cardId, CancellationToken ct);

    /// <summary>
    /// Counts, the oldest pending event's age, lag percentiles of events processed since <paramref name="lagSinceMs"/>,
    /// and the <paramref name="recentLimit"/> newest events. <see cref="SyncStatus.Paused"/> is left false.
    /// </summary>
    Task<SyncStatus> GetStatusAsync(long nowMs, long lagSinceMs, int recentLimit, CancellationToken ct);
}
