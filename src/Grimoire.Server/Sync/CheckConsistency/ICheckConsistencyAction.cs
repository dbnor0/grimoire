using Grimoire.Common.Sync;

namespace Grimoire.Server.Sync.CheckConsistency;

public interface ICheckConsistencyAction
{
    /// <summary>Compares every card's id and version in MariaDB with the index. Read-only.</summary>
    Task<ConsistencyReport> ExecuteAsync(CancellationToken ct);
}
