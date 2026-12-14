using Grimoire.Common.Outbox;
using Grimoire.Common.Sync;
using Grimoire.Common.Timing;
using Grimoire.Server.Database.MariaDb;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Database.Outbox;

public class OutboxMariaDbRepository : IOutboxRepository
{
    private readonly IDbContextFactory<GrimoireDbContext> _dbContextFactory;
    private readonly OperationTimer _timer;
    private readonly ILogger<OutboxMariaDbRepository> _logger;

    public OutboxMariaDbRepository(IDbContextFactory<GrimoireDbContext> dbContextFactory, OperationTimer timer, ILogger<OutboxMariaDbRepository> logger)
    {
        _dbContextFactory = dbContextFactory;
        _timer = timer;
        _logger = logger;
    }

    public async Task<List<OutboxEvent>> ClaimBatchAsync(int batchSize, long nowMs, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogTrace("CALL OutboxMariaDbRepository -> EF pending outbox events limit={Limit}", batchSize);
        List<OutboxEvent> events = await db.Outbox
            .Where(e => e.Status == OutboxStatus.Pending && e.NextAttemptAt <= nowMs)
            .OrderBy(e => e.Id)
            .Take(batchSize)
            .ToListAsync(ct);
        _logger.LogTrace("CALL OutboxMariaDbRepository <- EF pending outbox events found={Found}", events.Count);

        if (events.Count == 0)
            return events;

        foreach (OutboxEvent e in events)
            e.PickedAt = nowMs;

        _logger.LogDebug("CALL OutboxMariaDbRepository -> EF SaveChangesAsync claimed={Claimed}", events.Count);
        await db.SaveChangesAsync(ct);
        _logger.LogDebug("CALL OutboxMariaDbRepository <- EF SaveChangesAsync");

        return events;
    }

    public async Task UpdateAsync(IReadOnlyList<OutboxEvent> events, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        db.Outbox.UpdateRange(events);

        _logger.LogDebug("CALL OutboxMariaDbRepository -> EF SaveChangesAsync events={Events}", events.Count);
        await db.SaveChangesAsync(ct);
        _logger.LogDebug("CALL OutboxMariaDbRepository <- EF SaveChangesAsync");
    }

    public async Task<int> RequeueSinceAsync(long sinceMs, long nowMs, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL OutboxMariaDbRepository -> EF ExecuteUpdateAsync requeue since={Since}", sinceMs);
        int requeued = await db.Outbox
            .Where(e => e.Status == OutboxStatus.Processed && e.OccurredAt >= sinceMs)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status, OutboxStatus.Pending)
                .SetProperty(e => e.NextAttemptAt, nowMs)
                .SetProperty(e => e.Attempts, 0)
                .SetProperty(e => e.PickedAt, (long?)null)
                .SetProperty(e => e.ProcessedAt, (long?)null), ct);
        _logger.LogDebug("CALL OutboxMariaDbRepository <- EF ExecuteUpdateAsync requeued={Requeued}", requeued);

        return requeued;
    }

    public async Task AddAsync(IReadOnlyList<OutboxEvent> events, CancellationToken ct)
    {
        if (events.Count == 0)
            return;

        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        db.Outbox.AddRange(events);

        _logger.LogDebug("CALL OutboxMariaDbRepository -> EF SaveChangesAsync add events={Events}", events.Count);
        await db.SaveChangesAsync(ct);
        _logger.LogDebug("CALL OutboxMariaDbRepository <- EF SaveChangesAsync");
    }

    public async Task<OutboxEvent?> GetLatestForCardAsync(string cardId, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogTrace("CALL OutboxMariaDbRepository -> EF latest event card={CardId}", cardId);
        OutboxEvent? latest = await db.Outbox.AsNoTracking().Where(e => e.CardId == cardId).OrderByDescending(e => e.Id).FirstOrDefaultAsync(ct);
        _logger.LogTrace("CALL OutboxMariaDbRepository <- EF latest event found={Found}", latest is not null);

        return latest;
    }

    public async Task<SyncStatus> GetStatusAsync(long nowMs, long lagSinceMs, int recentLimit, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL OutboxMariaDbRepository -> EF outbox counts");
        int pending = await db.Outbox.CountAsync(e => e.Status == OutboxStatus.Pending, ct);
        int parked = await db.Outbox.CountAsync(e => e.Status == OutboxStatus.Parked, ct);
        // The (Status, Id) index makes this the first pending row; ids follow commit order.
        long? oldestPendingAt = await db.Outbox.Where(e => e.Status == OutboxStatus.Pending)
            .OrderBy(e => e.Id).Select(e => (long?)e.OccurredAt).FirstOrDefaultAsync(ct);
        _logger.LogDebug("CALL OutboxMariaDbRepository <- EF outbox counts pending={Pending} parked={Parked}", pending, parked);

        _logger.LogDebug("CALL OutboxMariaDbRepository -> EF lags since={Since}", lagSinceMs);
        List<long> lags = await db.Outbox
            .Where(e => e.Status == OutboxStatus.Processed && e.ProcessedAt >= lagSinceMs)
            .Select(e => e.ProcessedAt!.Value - e.OccurredAt)
            .ToListAsync(ct);
        _logger.LogDebug("CALL OutboxMariaDbRepository <- EF lags found={Found}", lags.Count);

        _logger.LogDebug("CALL OutboxMariaDbRepository -> EF recent events limit={Limit}", recentLimit);
        List<OutboxEvent> recent = await db.Outbox.AsNoTracking().OrderByDescending(e => e.Id).Take(recentLimit).ToListAsync(ct);
        _logger.LogDebug("CALL OutboxMariaDbRepository <- EF recent events found={Found}", recent.Count);

        lags.Sort();
        return new SyncStatus
        {
            Pending = pending,
            Parked = parked,
            OldestPendingAgeMs = oldestPendingAt is null ? null : nowMs - oldestPendingAt.Value,
            LagMs = new SyncLag
            {
                Events = lags.Count,
                P50 = Percentile(lags, 0.50),
                P95 = Percentile(lags, 0.95),
                Max = lags.Count == 0 ? 0 : lags[^1],
            },
            Recent = recent,
        };
    }

    /// <summary>Nearest-rank percentile of an ascending list; 0 when empty.</summary>
    private static long Percentile(List<long> sorted, double p) =>
        sorted.Count == 0 ? 0 : sorted[Math.Max(0, (int)Math.Ceiling(p * sorted.Count) - 1)];
}
