namespace Grimoire.Server.Sync;

/// <summary>
/// Runtime pause flag for the outbox processor (singleton). Not persisted: a restart resumes the sync.
/// While paused, writes still commit their outbox events; they wait as Pending.
/// </summary>
public class SyncSwitch
{
    private volatile bool _paused;

    public bool IsPaused => _paused;

    public void Set(bool paused) => _paused = paused;
}
