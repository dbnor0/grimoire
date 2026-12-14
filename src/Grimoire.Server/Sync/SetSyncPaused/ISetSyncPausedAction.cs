namespace Grimoire.Server.Sync.SetSyncPaused;

public interface ISetSyncPausedAction
{
    /// <summary>Pauses (true) or resumes (false) the outbox processor. Idempotent; not persisted across restarts.</summary>
    Task ExecuteAsync(bool paused, CancellationToken ct);
}
