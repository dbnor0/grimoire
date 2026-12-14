using System.Diagnostics;
using Grimoire.Common.Cards;
using Grimoire.Common.Outbox;
using Grimoire.Server.Database.Cards;
using Grimoire.Server.Database.Outbox;
using Grimoire.Server.Search;
using Grimoire.Server.Search.Cards;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Grimoire.Server.Sync;

/// <summary>
/// Delivers outbox events to Elasticsearch. Single instance. Each batch: claim pending events, coalesce them per card,
/// re-read the cards from MariaDB (events never carry the document), write one <c>_bulk</c> with external versions,
/// then mark each event processed or schedule a retry with backoff.
/// </summary>
public class OutboxProcessor : BackgroundService
{
    private const int MaxAttempts = 10;
    private const int MaxErrorLength = 2000;
    private static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(60);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SyncSwitch _syncSwitch;
    private readonly TimeProvider _timeProvider;
    private readonly SyncOptions _options;
    private readonly ILogger<OutboxProcessor> _logger;

    public OutboxProcessor(
        IServiceScopeFactory scopeFactory,
        SyncSwitch syncSwitch,
        TimeProvider timeProvider,
        IOptions<SyncOptions> options,
        ILogger<OutboxProcessor> logger)
    {
        _scopeFactory = scopeFactory;
        _syncSwitch = syncSwitch;
        _timeProvider = timeProvider;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        bool indexReady = false;
        bool wasPaused = false;
        int consecutiveOutages = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan delay = TimeSpan.FromMilliseconds(_options.PollIntervalMs);

            // Paused: claim nothing, so new events wait as Pending (that is the drift to observe).
            bool paused = _syncSwitch.IsPaused;
            if (paused != wasPaused)
                _logger.LogInformation("SYNC {State}", paused ? "paused" : "resumed");
            wasPaused = paused;

            try
            {
                if (paused)
                {
                    await Task.Delay(delay, _timeProvider, stoppingToken);
                    continue;
                }

                await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
                IServiceProvider services = scope.ServiceProvider;

                if (!indexReady)
                {
                    _logger.LogDebug("CALL OutboxProcessor -> ICardIndex.EnsureCreatedAsync");
                    await services.GetRequiredService<ICardIndex>().EnsureCreatedAsync(stoppingToken);
                    _logger.LogDebug("CALL OutboxProcessor <- ICardIndex.EnsureCreatedAsync");
                    indexReady = true;
                }

                int claimed = await ProcessBatchAsync(services, stoppingToken);
                if (consecutiveOutages > 0)
                    _logger.LogInformation("SYNC Elasticsearch is back after {Outages} failed attempts", consecutiveOutages);
                consecutiveOutages = 0;

                // A full outbox drains without pausing between batches.
                if (claimed > 0)
                    delay = TimeSpan.Zero;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (SearchUnavailableException ex)
            {
                // The whole batch backs off. Its events stay Pending with no attempt counted, so a long
                // outage never parks them; API writes keep succeeding and the outbox grows until ES returns.
                consecutiveOutages++;
                delay = Backoff(consecutiveOutages);
                _logger.LogWarning("SYNC Elasticsearch unavailable ({Message}); retrying in {DelayMs}ms", ex.Message, delay.TotalMilliseconds);
            }
            catch (Exception ex)
            {
                delay = TimeSpan.FromSeconds(5);
                _logger.LogError(ex, "SYNC batch failed; retrying in {DelayMs}ms", delay.TotalMilliseconds);
            }

            if (delay > TimeSpan.Zero)
            {
                try
                {
                    await Task.Delay(delay, _timeProvider, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    /// <returns>The number of events claimed.</returns>
    private async Task<int> ProcessBatchAsync(IServiceProvider services, CancellationToken ct)
    {
        IOutboxRepository outbox = services.GetRequiredService<IOutboxRepository>();
        ICardRepository cardRepository = services.GetRequiredService<ICardRepository>();
        ICardIndex index = services.GetRequiredService<ICardIndex>();

        _logger.LogTrace("CALL OutboxProcessor -> IOutboxRepository.ClaimBatchAsync batchSize={BatchSize}", _options.BatchSize);
        List<OutboxEvent> events = await outbox.ClaimBatchAsync(_options.BatchSize, Now(), ct);
        _logger.LogTrace("CALL OutboxProcessor <- IOutboxRepository.ClaimBatchAsync claimed={Claimed}", events.Count);

        if (events.Count == 0)
            return 0;

        if (_options.ArtificialDelayMs > 0)
            await Task.Delay(TimeSpan.FromMilliseconds(_options.ArtificialDelayMs), _timeProvider, ct);

        // Coalesce: several events for one card become one write of its current state.
        List<string> cardIds = events.Select(e => e.CardId).Distinct().ToList();

        long dbStart = Stopwatch.GetTimestamp();
        _logger.LogDebug("CALL OutboxProcessor -> ICardRepository.GetByIdsAsync ids={Ids}", cardIds.Count);
        List<Card> cards = await cardRepository.GetByIdsAsync(cardIds, ct);
        _logger.LogDebug("CALL OutboxProcessor <- ICardRepository.GetByIdsAsync found={Found}", cards.Count);
        double dbMs = Stopwatch.GetElapsedTime(dbStart).TotalMilliseconds;

        Dictionary<string, Card> cardsById = cards.ToDictionary(c => c.Id);
        List<string> deleteIds = cardIds.Where(id => !cardsById.ContainsKey(id)).ToList();

        long esStart = Stopwatch.GetTimestamp();
        _logger.LogDebug("CALL OutboxProcessor -> ICardIndex.BulkAsync upserts={Upserts} deletes={Deletes}", cards.Count, deleteIds.Count);
        IReadOnlyDictionary<string, CardIndexResult> results = await index.BulkAsync(cards, deleteIds, ct);
        _logger.LogDebug("CALL OutboxProcessor <- ICardIndex.BulkAsync results={Results}", results.Count);
        double esMs = Stopwatch.GetElapsedTime(esStart).TotalMilliseconds;

        long doneMs = Now();
        foreach (OutboxEvent e in events)
        {
            CardIndexResult result = results.GetValueOrDefault(e.CardId)
                ?? new CardIndexResult { Outcome = CardIndexOutcome.Failed, Error = "No item for this card in the bulk response." };
            Complete(e, result, doneMs);
        }

        _logger.LogDebug("CALL OutboxProcessor -> IOutboxRepository.UpdateAsync events={Events}", events.Count);
        await outbox.UpdateAsync(events, ct);
        _logger.LogDebug("CALL OutboxProcessor <- IOutboxRepository.UpdateAsync");

        LogBatch(events, cardIds, cardsById, results, dbMs, esMs);
        return events.Count;
    }

    private void Complete(OutboxEvent e, CardIndexResult result, long doneMs)
    {
        if (result.IsSuccess)
        {
            e.Status = OutboxStatus.Processed;
            e.ProcessedAt = doneMs;
            e.LastError = null;
            return;
        }

        e.Attempts++;
        e.LastError = result.Error is { Length: > MaxErrorLength } ? result.Error[..MaxErrorLength] : result.Error;
        if (e.Attempts >= MaxAttempts)
            e.Status = OutboxStatus.Parked;
        else
            e.NextAttemptAt = doneMs + (long)Backoff(e.Attempts).TotalMilliseconds;
    }

    private void LogBatch(
        List<OutboxEvent> events,
        List<string> cardIds,
        Dictionary<string, Card> cardsById,
        IReadOnlyDictionary<string, CardIndexResult> results,
        double dbMs,
        double esMs)
    {
        // Small batches log each card at Debug; big ones (the initial sync, a reindex) only at Trace. Failures always warn.
        LogLevel cardLevel = cardIds.Count <= _options.PerEventLogLimit ? LogLevel.Debug : LogLevel.Trace;

        // One line per card: the latest event stands for the coalesced ones.
        foreach (OutboxEvent e in events.GroupBy(e => e.CardId).Select(g => g.MaxBy(x => x.Id)!))
        {
            CardIndexOutcome outcome = results.GetValueOrDefault(e.CardId)?.Outcome ?? CardIndexOutcome.Failed;
            LogLevel level = outcome == CardIndexOutcome.Failed ? LogLevel.Warning : cardLevel;
            if (!_logger.IsEnabled(level))
                continue;

            string operation = cardsById.TryGetValue(e.CardId, out Card? card) ? "Upsert" : "Delete";
            long queueMs = (e.PickedAt ?? e.OccurredAt) - e.OccurredAt;
            _logger.Log(level, "SYNC Card {CardId} {Operation} v={Version} queue={QueueMs}ms index={IndexMs:0}ms → {Outcome}{Error}",
                e.CardId, operation, card?.UpdatedAt, queueMs, esMs, Describe(outcome),
                outcome == CardIndexOutcome.Failed ? $" ({e.LastError})" : "");
        }

        _logger.LogInformation(
            "SYNC batch events={Events} coalesced={Cards} indexed={Indexed} deleted={Deleted} stale={Stale} failed={Failed} dbMs={DbMs:0} esMs={EsMs:0}",
            events.Count, cardIds.Count,
            results.Values.Count(r => r.Outcome == CardIndexOutcome.Indexed),
            results.Values.Count(r => r.Outcome is CardIndexOutcome.Deleted or CardIndexOutcome.AlreadyDeleted),
            results.Values.Count(r => r.Outcome == CardIndexOutcome.StaleRejected),
            cardIds.Count(id => results.GetValueOrDefault(id)?.IsSuccess != true),
            dbMs, esMs);
    }

    private static string Describe(CardIndexOutcome outcome) => outcome switch
    {
        CardIndexOutcome.Indexed => "indexed",
        CardIndexOutcome.Deleted => "deleted",
        CardIndexOutcome.AlreadyDeleted => "already deleted",
        CardIndexOutcome.StaleRejected => "stale write rejected",
        _ => "failed",
    };

    /// <summary>1s, 2s, 4s, ... capped at 60s.</summary>
    private static TimeSpan Backoff(int attempt) =>
        TimeSpan.FromMilliseconds(Math.Min(MaxBackoff.TotalMilliseconds, 1000 * Math.Pow(2, attempt - 1)));

    private long Now() => _timeProvider.GetUtcNow().ToUnixTimeMilliseconds();
}
