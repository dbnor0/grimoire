using Grimoire.Common.Sync;
using Grimoire.Server.Database.Outbox;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Sync.GetSyncStatus;

public class GetSyncStatusAction : IGetSyncStatusAction
{
    private const int RecentLimit = 20;
    private static readonly TimeSpan LagWindow = TimeSpan.FromMinutes(5);

    private readonly IOutboxRepository _outboxRepository;
    private readonly SyncSwitch _syncSwitch;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GetSyncStatusAction> _logger;

    public GetSyncStatusAction(IOutboxRepository outboxRepository, SyncSwitch syncSwitch, TimeProvider timeProvider, ILogger<GetSyncStatusAction> logger)
    {
        _outboxRepository = outboxRepository;
        _syncSwitch = syncSwitch;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<SyncStatus> ExecuteAsync(CancellationToken ct)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        long nowMs = now.ToUnixTimeMilliseconds();

        _logger.LogDebug("CALL GetSyncStatusAction -> IOutboxRepository.GetStatusAsync");
        SyncStatus status = await _outboxRepository.GetStatusAsync(nowMs, (now - LagWindow).ToUnixTimeMilliseconds(), RecentLimit, ct);
        _logger.LogDebug("CALL GetSyncStatusAction <- IOutboxRepository.GetStatusAsync pending={Pending} parked={Parked}", status.Pending, status.Parked);

        status.Paused = _syncSwitch.IsPaused;
        return status;
    }
}
