using Grimoire.Common.Sync;

namespace Grimoire.Server.Sync.RunProbe;

public interface IRunProbeAction
{
    /// <summary>
    /// Writes a throwaway Manual card through the normal write path (card + outbox event), polls every 25 ms
    /// (10 s timeout) until a GET by id and then a search see it, deletes it again and returns the timeline.
    /// </summary>
    Task<ProbeTimeline> ExecuteAsync(CancellationToken ct);
}
