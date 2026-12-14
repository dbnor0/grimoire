using Grimoire.Common.Outbox;
using Grimoire.Common.Sync;
using Grimoire.Server.Database.Cards;
using Grimoire.Server.Database.Outbox;
using Grimoire.Server.Search.Cards;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Sync.RepairConsistency;

public class RepairConsistencyAction : IRepairConsistencyAction
{
    private readonly ICardRepository _cardRepository;
    private readonly ICardSearch _cardSearch;
    private readonly IOutboxRepository _outboxRepository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RepairConsistencyAction> _logger;

    public RepairConsistencyAction(
        ICardRepository cardRepository,
        ICardSearch cardSearch,
        IOutboxRepository outboxRepository,
        TimeProvider timeProvider,
        ILogger<RepairConsistencyAction> logger)
    {
        _cardRepository = cardRepository;
        _cardSearch = cardSearch;
        _outboxRepository = outboxRepository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<ConsistencyReport> ExecuteAsync(CancellationToken ct)
    {
        _logger.LogDebug("CALL RepairConsistencyAction -> ICardRepository.GetAllVersionsAsync");
        Dictionary<string, string> db = await _cardRepository.GetAllVersionsAsync(ct);
        _logger.LogDebug("CALL RepairConsistencyAction <- ICardRepository.GetAllVersionsAsync count={Count}", db.Count);

        _logger.LogDebug("CALL RepairConsistencyAction -> ICardSearch.GetAllVersionsAsync");
        Dictionary<string, string> es = await _cardSearch.GetAllVersionsAsync(ct);
        _logger.LogDebug("CALL RepairConsistencyAction <- ICardSearch.GetAllVersionsAsync count={Count}", es.Count);

        ConsistencyReport report = CardConsistency.Compare(db, es, out List<string> outdated, out List<string> orphaned);

        // Missing or stale: a new version, not a re-send. A document deleted behind the outbox's back leaves a
        // tombstone one version higher (kept for index.gc_deletes, 60 s), which would reject the unchanged version.
        _logger.LogDebug("CALL RepairConsistencyAction -> ICardRepository.TouchAsync cards={Cards}", outdated.Count);
        int touched = await _cardRepository.TouchAsync(outdated, ct);
        _logger.LogDebug("CALL RepairConsistencyAction <- ICardRepository.TouchAsync touched={Touched}", touched);

        // Orphaned: the card is gone from MariaDB, so the processor's re-read finds nothing and deletes the document.
        long nowMs = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds();
        List<OutboxEvent> deletes = orphaned.Select(id => new OutboxEvent
        {
            CardId = id,
            Operation = OutboxOperation.Delete,
            Status = OutboxStatus.Pending,
            OccurredAt = nowMs,
            NextAttemptAt = nowMs,
        }).ToList();

        _logger.LogDebug("CALL RepairConsistencyAction -> IOutboxRepository.AddAsync events={Events}", deletes.Count);
        await _outboxRepository.AddAsync(deletes, ct);
        _logger.LogDebug("CALL RepairConsistencyAction <- IOutboxRepository.AddAsync");

        report.Queued = touched + deletes.Count;
        _logger.LogInformation("SYNC consistency repair db={Db} es={Es} missing={Missing} orphaned={Orphaned} stale={Stale} queued={Queued}",
            report.DbCount, report.EsCount, report.MissingInEs.Count, report.OrphanedInEs.Count, report.StaleInEs.Count, report.Queued);
        return report;
    }
}
