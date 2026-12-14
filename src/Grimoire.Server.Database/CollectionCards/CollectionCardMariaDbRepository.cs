using Grimoire.Common.CollectionCards;
using Grimoire.Common.Timing;
using Grimoire.Server.Database.MariaDb;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Database.CollectionCards;

public class CollectionCardMariaDbRepository : ICollectionCardRepository
{
    private readonly IDbContextFactory<GrimoireDbContext> _dbContextFactory;
    private readonly TimeProvider _timeProvider;
    private readonly OperationTimer _timer;
    private readonly ILogger<CollectionCardMariaDbRepository> _logger;

    public CollectionCardMariaDbRepository(
        IDbContextFactory<GrimoireDbContext> dbContextFactory,
        TimeProvider timeProvider,
        OperationTimer timer,
        ILogger<CollectionCardMariaDbRepository> logger)
    {
        _dbContextFactory = dbContextFactory;
        _timeProvider = timeProvider;
        _timer = timer;
        _logger = logger;
    }

    public async Task<CollectionChanges> ReplaceAsync(string userId, IReadOnlyList<CollectionCard> entries, string? expectedVersion, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL CollectionCardMariaDbRepository -> EF collection of user {UserId}", userId);
        List<CollectionCard> current = await db.CollectionCards.Where(c => c.UserId == userId).ToListAsync(ct);
        _logger.LogDebug("CALL CollectionCardMariaDbRepository <- EF collection of user {UserId} entries={Entries}", userId, current.Count);

        // If-Match is checked against the rows this replace diffs. Entries updated or deleted below also carry
        // their own Version token, so a concurrent change to one of them still fails the SaveChanges (412).
        string currentVersion = CollectionVersion.Compute(current);
        if (expectedVersion is not null && expectedVersion != currentVersion)
            throw new DbUpdateConcurrencyException($"The collection of user '{userId}' was modified (version {currentVersion}).");

        DateTimeOffset now = _timeProvider.GetUtcNow();
        long nowMs = now.ToUnixTimeMilliseconds();
        CollectionChanges changes = new CollectionChanges();

        Dictionary<(string CardId, Finish Finish, Condition Condition), CollectionCard> remaining =
            current.ToDictionary(c => (c.CardId, c.Finish, c.Condition));
        List<CollectionCard> result = new List<CollectionCard>(entries.Count);

        foreach (CollectionCard entry in entries)
        {
            if (remaining.Remove((entry.CardId, entry.Finish, entry.Condition), out CollectionCard? stored))
            {
                if (stored.Quantity == entry.Quantity && stored.Notes == entry.Notes)
                {
                    changes.Unchanged++;
                }
                else
                {
                    stored.Quantity = entry.Quantity;
                    stored.Notes = entry.Notes;
                    stored.UpdatedAt = nowMs;
                    stored.Version = NewId(now);
                    changes.Updated++;
                }

                result.Add(stored);
                continue;
            }

            CollectionCard inserted = new CollectionCard
            {
                Id = NewId(now),
                UserId = userId,
                CardId = entry.CardId,
                Finish = entry.Finish,
                Condition = entry.Condition,
                Quantity = entry.Quantity,
                Notes = entry.Notes,
                CreatedAt = nowMs,
                UpdatedAt = nowMs,
                Version = NewId(now),
            };
            db.CollectionCards.Add(inserted);
            result.Add(inserted);
            changes.Inserted++;
        }

        db.CollectionCards.RemoveRange(remaining.Values);
        changes.Deleted = remaining.Count;

        _logger.LogDebug(
            "CALL CollectionCardMariaDbRepository -> EF SaveChangesAsync inserted={Inserted} updated={Updated} deleted={Deleted}",
            changes.Inserted, changes.Updated, changes.Deleted);
        int rows = await db.SaveChangesAsync(ct);
        _logger.LogDebug("CALL CollectionCardMariaDbRepository <- EF SaveChangesAsync rows={Rows}", rows);

        changes.Version = CollectionVersion.Compute(result);
        return changes;
    }

    public async Task<List<CollectionCard>> ListAsync(string userId, string? afterId, int limit, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        IQueryable<CollectionCard> query = db.CollectionCards.AsNoTracking().Where(c => c.UserId == userId);
        if (afterId is not null)
            query = query.Where(c => string.Compare(c.Id, afterId) > 0);

        _logger.LogDebug("CALL CollectionCardMariaDbRepository -> EF collection page user={UserId} after={AfterId} limit={Limit}", userId, afterId, limit);
        List<CollectionCard> entries = await query.OrderBy(c => c.Id).Take(limit).ToListAsync(ct);
        _logger.LogDebug("CALL CollectionCardMariaDbRepository <- EF collection page found={Found}", entries.Count);

        return entries;
    }

    public async Task<List<string>> GetCardIdsAsync(string userId, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL CollectionCardMariaDbRepository -> EF owned card ids user={UserId}", userId);
        List<string> cardIds = await db.CollectionCards.Where(c => c.UserId == userId).Select(c => c.CardId).Distinct().ToListAsync(ct);
        _logger.LogDebug("CALL CollectionCardMariaDbRepository <- EF owned card ids found={Found}", cardIds.Count);

        return cardIds;
    }

    public async Task<List<CollectionCard>> ListByCardIdsAsync(string userId, IReadOnlyCollection<string> cardIds, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL CollectionCardMariaDbRepository -> EF entries by card user={UserId} cards={Cards}", userId, cardIds.Count);
        List<CollectionCard> entries = await db.CollectionCards.AsNoTracking()
            .Where(c => c.UserId == userId && cardIds.Contains(c.CardId))
            .OrderBy(c => c.Id)
            .ToListAsync(ct);
        _logger.LogDebug("CALL CollectionCardMariaDbRepository <- EF entries by card found={Found}", entries.Count);

        return entries;
    }

    public async Task<string> GetVersionAsync(string userId, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL CollectionCardMariaDbRepository -> EF collection versions user={UserId}", userId);
        List<CollectionCard> versions = await db.CollectionCards
            .Where(c => c.UserId == userId)
            .Select(c => new CollectionCard { Id = c.Id, Version = c.Version })
            .ToListAsync(ct);
        _logger.LogDebug("CALL CollectionCardMariaDbRepository <- EF collection versions entries={Entries}", versions.Count);

        return CollectionVersion.Compute(versions);
    }

    private static string NewId(DateTimeOffset now) => Guid.CreateVersion7(now).ToString();
}
