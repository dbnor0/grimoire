using System.Diagnostics;
using Grimoire.Common.Cards;
using Grimoire.Server.Database.Cards;
using Grimoire.Server.Database.Outbox;
using Grimoire.Server.Search.Cards;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Cards.ReindexCards;

public class ReindexCardsChore : IReindexCardsChore
{
    private const int BatchSize = 1000;

    /// <summary>The new index plus one older one, for rollback.</summary>
    private const int IndicesToKeep = 2;

    private readonly ICardRepository _cardRepository;
    private readonly IOutboxRepository _outboxRepository;
    private readonly ICardIndex _cardIndex;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ReindexCardsChore> _logger;

    public ReindexCardsChore(
        ICardRepository cardRepository,
        IOutboxRepository outboxRepository,
        ICardIndex cardIndex,
        TimeProvider timeProvider,
        ILogger<ReindexCardsChore> logger)
    {
        _cardRepository = cardRepository;
        _outboxRepository = outboxRepository;
        _cardIndex = cardIndex;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<CardReindexStats> ExecuteAsync(CardReindexRun run, CancellationToken ct)
    {
        long start = Stopwatch.GetTimestamp();
        // 1. Everything written from here on may land in the old index only; it is replayed at the end.
        long startedAt = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds();

        // The template must be current: a mapping change is "edit template, restart, reindex".
        _logger.LogDebug("CALL ReindexCardsChore -> ICardIndex.EnsureCreatedAsync");
        await _cardIndex.EnsureCreatedAsync(ct);
        _logger.LogDebug("CALL ReindexCardsChore <- ICardIndex.EnsureCreatedAsync");

        // 2. A new index next to the live one; the template applies.
        _logger.LogDebug("CALL ReindexCardsChore -> ICardIndex.CreateIndexAsync");
        string index = await _cardIndex.CreateIndexAsync(ct);
        _logger.LogDebug("CALL ReindexCardsChore <- ICardIndex.CreateIndexAsync index={Index}", index);
        _logger.LogInformation("REINDEX {RunId} started into {Index}", run.RunId, index);

        CardReindexStats stats = new CardReindexStats { Index = index };

        // 3. Copy MariaDB in key order, one _bulk per batch, external versions (= UpdatedAt) as in the sync.
        string? afterId = null;
        while (true)
        {
            _logger.LogDebug("CALL ReindexCardsChore -> ICardRepository.ListAsync after={AfterId} limit={Limit}", afterId, BatchSize);
            List<Card> cards = await _cardRepository.ListAsync(afterId, BatchSize, ct);
            _logger.LogDebug("CALL ReindexCardsChore <- ICardRepository.ListAsync found={Found}", cards.Count);
            if (cards.Count == 0)
                break;

            _logger.LogDebug("CALL ReindexCardsChore -> ICardIndex.CopyIntoAsync index={Index} cards={Cards}", index, cards.Count);
            IReadOnlyDictionary<string, CardIndexResult> results = await _cardIndex.CopyIntoAsync(index, cards, ct);
            _logger.LogDebug("CALL ReindexCardsChore <- ICardIndex.CopyIntoAsync results={Results}", results.Count);

            int failed = cards.Count(c => results.GetValueOrDefault(c.Id)?.IsSuccess != true);
            stats.Copied += cards.Count - failed;
            stats.Failed += failed;
            _logger.LogDebug("REINDEX {RunId} batch copied={Copied} failed={Failed} total={Total}", run.RunId, cards.Count - failed, failed, stats.Copied);

            afterId = cards[^1].Id;
        }

        // 4. Refresh and check the count before anyone can read the new index.
        _logger.LogDebug("CALL ReindexCardsChore -> ICardIndex.RefreshAndCountAsync index={Index}", index);
        stats.IndexCount = await _cardIndex.RefreshAndCountAsync(index, ct);
        _logger.LogDebug("CALL ReindexCardsChore <- ICardIndex.RefreshAndCountAsync count={Count}", stats.IndexCount);

        if (stats.Failed > 0 || stats.IndexCount != stats.Copied)
        {
            _logger.LogError("REINDEX {RunId} aborted: copied={Copied} failed={Failed} indexCount={IndexCount}; deleting {Index}, the alias stays",
                run.RunId, stats.Copied, stats.Failed, stats.IndexCount, index);
            _logger.LogDebug("CALL ReindexCardsChore -> ICardIndex.DeleteIndexAsync index={Index}", index);
            await _cardIndex.DeleteIndexAsync(index, ct);
            _logger.LogDebug("CALL ReindexCardsChore <- ICardIndex.DeleteIndexAsync");
            stats.ElapsedMs = (long)Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            return stats;
        }

        // 5. Move the alias atomically.
        _logger.LogDebug("CALL ReindexCardsChore -> ICardIndex.SwitchAliasAsync index={Index}", index);
        stats.PreviousIndices = await _cardIndex.SwitchAliasAsync(index, ct);
        _logger.LogDebug("CALL ReindexCardsChore <- ICardIndex.SwitchAliasAsync previous={Previous}", string.Join(",", stats.PreviousIndices));
        stats.Switched = true;

        // 6. Replay: changes delivered during the copy went to the old index. External versions make
        // the replay safe: anything the new index already has at that version is rejected as stale.
        _logger.LogDebug("CALL ReindexCardsChore -> IOutboxRepository.RequeueSinceAsync since={Since}", startedAt);
        stats.Requeued = await _outboxRepository.RequeueSinceAsync(startedAt, _timeProvider.GetUtcNow().ToUnixTimeMilliseconds(), ct);
        _logger.LogDebug("CALL ReindexCardsChore <- IOutboxRepository.RequeueSinceAsync requeued={Requeued}", stats.Requeued);

        // 7. Keep one older index for rollback (point the alias back by hand).
        _logger.LogDebug("CALL ReindexCardsChore -> ICardIndex.DeleteOldIndicesAsync keep={Keep}", IndicesToKeep);
        stats.DeletedIndices = await _cardIndex.DeleteOldIndicesAsync(IndicesToKeep, ct);
        _logger.LogDebug("CALL ReindexCardsChore <- ICardIndex.DeleteOldIndicesAsync deleted={Deleted}", stats.DeletedIndices.Count);

        stats.ElapsedMs = (long)Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        _logger.LogInformation(
            "REINDEX {RunId} done index={Index} copied={Copied} indexCount={IndexCount} previous={Previous} requeued={Requeued} deleted={Deleted} elapsedMs={ElapsedMs}",
            run.RunId, index, stats.Copied, stats.IndexCount, string.Join(",", stats.PreviousIndices), stats.Requeued,
            string.Join(",", stats.DeletedIndices), stats.ElapsedMs);
        return stats;
    }
}
