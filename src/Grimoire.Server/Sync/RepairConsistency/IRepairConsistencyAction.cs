using Grimoire.Common.Sync;

namespace Grimoire.Server.Sync.RepairConsistency;

public interface IRepairConsistencyAction
{
    /// <summary>
    /// Runs the consistency check, then: missing or stale cards get a new version (and outbox event) without a content
    /// change; orphaned ids get a delete event. The processor does the rest. Nothing is written to the index directly.
    /// </summary>
    Task<ConsistencyReport> ExecuteAsync(CancellationToken ct);
}
