using Grimoire.Common.Sync;

namespace Grimoire.Server.Sync.GetSyncStatus;

public interface IGetSyncStatusAction
{
    /// <summary>Pause flag, pending/parked counts, lag percentiles over the last 5 minutes and the 20 newest events.</summary>
    Task<SyncStatus> ExecuteAsync(CancellationToken ct);
}
