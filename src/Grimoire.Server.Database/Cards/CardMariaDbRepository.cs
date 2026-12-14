using Grimoire.Common.Cards;
using Grimoire.Common.Outbox;
using Grimoire.Common.Timing;
using Grimoire.Server.Database.MariaDb;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Database.Cards;

public class CardMariaDbRepository : ICardRepository
{
    private readonly IDbContextFactory<GrimoireDbContext> _dbContextFactory;
    private readonly TimeProvider _timeProvider;
    private readonly OperationTimer _timer;
    private readonly ILogger<CardMariaDbRepository> _logger;

    public CardMariaDbRepository(
        IDbContextFactory<GrimoireDbContext> dbContextFactory,
        TimeProvider timeProvider,
        OperationTimer timer,
        ILogger<CardMariaDbRepository> logger)
    {
        _dbContextFactory = dbContextFactory;
        _timeProvider = timeProvider;
        _timer = timer;
        _logger = logger;
    }

    public async Task<CardImportStats> ImportBatchAsync(IReadOnlyList<Card> cards, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");

        // A fresh context per batch keeps the change tracker small.
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        // Imported cards always have an oracle id: the mapper skips lines without one.
        List<string?> oracleIds = cards.Select(c => c.OracleId).ToList();
        _logger.LogDebug("CALL CardMariaDbRepository -> EF cards by OracleId count={Count}", oracleIds.Count);
        Dictionary<string, Card> existing = await db.Cards
            .Where(c => oracleIds.Contains(c.OracleId))
            .ToDictionaryAsync(c => c.OracleId!, ct);
        _logger.LogDebug("CALL CardMariaDbRepository <- EF cards by OracleId found={Found}", existing.Count);

        DateTimeOffset now = _timeProvider.GetUtcNow();
        long nowMs = now.ToUnixTimeMilliseconds();
        CardImportStats result = new CardImportStats();

        foreach (Card card in cards)
        {
            if (!existing.TryGetValue(card.OracleId!, out Card? stored))
            {
                card.Id = NewId(now);
                card.Source = CardSource.Scryfall;
                card.CreatedAt = nowMs;
                card.UpdatedAt = nowMs;
                card.Version = NewId(now);
                db.Cards.Add(card);
                db.Outbox.Add(NewUpsertEvent(card.Id, nowMs));
                result.Inserted++;
            }
            else if (stored.Source == CardSource.Manual)
            {
                result.SkippedManual++;
            }
            else if (stored.ContentHash == card.ContentHash)
            {
                result.Unchanged++;
            }
            else
            {
                // Keep identity and history, take the new content.
                card.Id = stored.Id;
                card.Source = stored.Source;
                card.CreatedAt = stored.CreatedAt;
                // Strictly increasing per card: it is also the ES external version.
                card.UpdatedAt = Math.Max(nowMs, stored.UpdatedAt + 1);
                card.Version = NewId(now);
                db.Entry(stored).CurrentValues.SetValues(card);
                db.Outbox.Add(NewUpsertEvent(stored.Id, nowMs));
                result.Updated++;
            }
        }

        _logger.LogDebug("CALL CardMariaDbRepository -> EF SaveChangesAsync inserted={Inserted} updated={Updated}", result.Inserted, result.Updated);
        int written = await db.SaveChangesAsync(ct);
        _logger.LogDebug("CALL CardMariaDbRepository <- EF SaveChangesAsync rows={Rows}", written);

        return result;
    }

    public async Task<List<Card>> GetByIdsAsync(IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL CardMariaDbRepository -> EF cards by Id count={Count}", ids.Count);
        List<Card> cards = await db.Cards.AsNoTracking().Where(c => ids.Contains(c.Id)).ToListAsync(ct);
        _logger.LogDebug("CALL CardMariaDbRepository <- EF cards by Id found={Found}", cards.Count);

        return cards;
    }

    public async Task AddAsync(Card card, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        db.Cards.Add(card);
        db.Outbox.Add(NewUpsertEvent(card.Id, card.UpdatedAt));

        _logger.LogDebug("CALL CardMariaDbRepository -> EF SaveChangesAsync insert card {CardId} + outbox event", card.Id);
        await db.SaveChangesAsync(ct);
        _logger.LogDebug("CALL CardMariaDbRepository <- EF SaveChangesAsync insert card {CardId}", card.Id);
    }

    public async Task UpdateAsync(Card card, string expectedVersion, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        // Attach as modified and claim the client's version as the original: EF then updates
        // WHERE Id = @id AND Version = @expectedVersion, and 0 rows affected becomes a DbUpdateConcurrencyException.
        db.Cards.Update(card).Property(c => c.Version).OriginalValue = expectedVersion;
        db.Outbox.Add(NewUpsertEvent(card.Id, card.UpdatedAt));

        _logger.LogDebug("CALL CardMariaDbRepository -> EF SaveChangesAsync update card {CardId} + outbox event", card.Id);
        await db.SaveChangesAsync(ct);
        _logger.LogDebug("CALL CardMariaDbRepository <- EF SaveChangesAsync update card {CardId}", card.Id);
    }

    public async Task DeleteAsync(string id, string expectedVersion, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        // A stub with only the key and the expected version: EF deletes WHERE Id = @id AND Version = @version.
        db.Cards.Remove(new Card { Id = id, Version = expectedVersion });

        long nowMs = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds();
        db.Outbox.Add(new OutboxEvent
        {
            CardId = id,
            Operation = OutboxOperation.Delete,
            Status = OutboxStatus.Pending,
            OccurredAt = nowMs,
            NextAttemptAt = nowMs,
        });

        _logger.LogDebug("CALL CardMariaDbRepository -> EF SaveChangesAsync delete card {CardId} + outbox event", id);
        await db.SaveChangesAsync(ct);
        _logger.LogDebug("CALL CardMariaDbRepository <- EF SaveChangesAsync delete card {CardId}", id);
    }

    public async Task<int> TouchAsync(IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        if (ids.Count == 0)
            return 0;

        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL CardMariaDbRepository -> EF cards to touch count={Count}", ids.Count);
        List<Card> cards = await db.Cards.Where(c => ids.Contains(c.Id)).ToListAsync(ct);
        _logger.LogDebug("CALL CardMariaDbRepository <- EF cards to touch found={Found}", cards.Count);

        DateTimeOffset now = _timeProvider.GetUtcNow();
        long nowMs = now.ToUnixTimeMilliseconds();
        foreach (Card card in cards)
        {
            // Strictly increasing per card: it is also the ES external version.
            card.UpdatedAt = Math.Max(nowMs, card.UpdatedAt + 1);
            card.Version = NewId(now);
            db.Outbox.Add(NewUpsertEvent(card.Id, nowMs));
        }

        _logger.LogDebug("CALL CardMariaDbRepository -> EF SaveChangesAsync touch count={Count}", cards.Count);
        await db.SaveChangesAsync(ct);
        _logger.LogDebug("CALL CardMariaDbRepository <- EF SaveChangesAsync touch");

        return cards.Count;
    }

    public async Task<Dictionary<string, string>> GetAllVersionsAsync(CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL CardMariaDbRepository -> EF all card versions");
        Dictionary<string, string> versions = await db.Cards.ToDictionaryAsync(c => c.Id, c => c.Version, ct);
        _logger.LogDebug("CALL CardMariaDbRepository <- EF all card versions count={Count}", versions.Count);

        return versions;
    }

    public async Task<List<Card>> ListAsync(string? afterId, int limit, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        IQueryable<Card> query = db.Cards.AsNoTracking();
        if (afterId is not null)
            query = query.Where(c => string.Compare(c.Id, afterId) > 0);

        _logger.LogDebug("CALL CardMariaDbRepository -> EF cards page after={AfterId} limit={Limit}", afterId, limit);
        List<Card> cards = await query.OrderBy(c => c.Id).Take(limit).ToListAsync(ct);
        _logger.LogDebug("CALL CardMariaDbRepository <- EF cards page found={Found}", cards.Count);

        return cards;
    }

    public async Task<Card?> GetByIdAsync(string id, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL CardMariaDbRepository -> EF card by Id {CardId}", id);
        Card? card = await db.Cards.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        _logger.LogDebug("CALL CardMariaDbRepository <- EF card by Id {CardId} found={Found}", id, card is not null);

        return card;
    }

    public async Task<HashSet<string>> FindExistingIdsAsync(IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL CardMariaDbRepository -> EF existing card ids count={Count}", ids.Count);
        List<string> existing = await db.Cards.Where(c => ids.Contains(c.Id)).Select(c => c.Id).ToListAsync(ct);
        _logger.LogDebug("CALL CardMariaDbRepository <- EF existing card ids found={Found}", existing.Count);

        return existing.ToHashSet();
    }

    private static string NewId(DateTimeOffset now) => Guid.CreateVersion7(now).ToString();

    private static OutboxEvent NewUpsertEvent(string cardId, long nowMs) => new()
    {
        CardId = cardId,
        Operation = OutboxOperation.Upsert,
        Status = OutboxStatus.Pending,
        OccurredAt = nowMs,
        NextAttemptAt = nowMs,
    };
}
