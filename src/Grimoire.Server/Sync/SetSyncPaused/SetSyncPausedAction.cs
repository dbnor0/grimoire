namespace Grimoire.Server.Sync.SetSyncPaused;

public class SetSyncPausedAction : ISetSyncPausedAction
{
    private readonly SyncSwitch _syncSwitch;

    public SetSyncPausedAction(SyncSwitch syncSwitch)
    {
        _syncSwitch = syncSwitch;
    }

    public Task ExecuteAsync(bool paused, CancellationToken ct)
    {
        // The processor notices on its next poll and logs "SYNC paused" / "SYNC resumed".
        _syncSwitch.Set(paused);
        return Task.CompletedTask;
    }
}
