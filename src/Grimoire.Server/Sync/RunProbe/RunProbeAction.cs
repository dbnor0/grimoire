using System.Diagnostics;
using Grimoire.Common.Cards;
using Grimoire.Common.Outbox;
using Grimoire.Common.Sync;
using Grimoire.Server.Database.Cards;
using Grimoire.Server.Database.Outbox;
using Grimoire.Server.Search.Cards;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Sync.RunProbe;

public class RunProbeAction : IRunProbeAction
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(25);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly ICardRepository _cardRepository;
    private readonly IOutboxRepository _outboxRepository;
    private readonly ICardSearch _cardSearch;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RunProbeAction> _logger;

    public RunProbeAction(
        ICardRepository cardRepository,
        IOutboxRepository outboxRepository,
        ICardSearch cardSearch,
        TimeProvider timeProvider,
        ILogger<RunProbeAction> logger)
    {
        _cardRepository = cardRepository;
        _outboxRepository = outboxRepository;
        _cardSearch = cardSearch;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<ProbeTimeline> ExecuteAsync(CancellationToken ct)
    {
        Card card = NewProbeCard(out string token);
        ProbeTimeline timeline = new ProbeTimeline { CardId = card.Id };
        long start = Stopwatch.GetTimestamp();

        _logger.LogDebug("CALL RunProbeAction -> ICardRepository.AddAsync cardId={CardId}", card.Id);
        await _cardRepository.AddAsync(card, ct);
        _logger.LogDebug("CALL RunProbeAction <- ICardRepository.AddAsync cardId={CardId}", card.Id);
        timeline.CommitMs = ElapsedMs(start);
        long committed = Stopwatch.GetTimestamp();

        try
        {
            // The token is a single made-up word in the name: only this card matches it.
            CardSearchCriteria byToken = new CardSearchCriteria { Q = token, Sort = "relevance", PageSize = 1 };
            while (timeline.SearchVisibleMs is null && Stopwatch.GetElapsedTime(committed) < Timeout)
            {
                if (timeline.GetVisibleMs is null)
                {
                    _logger.LogTrace("CALL RunProbeAction -> ICardSearch.GetIndexedVersionAsync cardId={CardId}", card.Id);
                    long? indexed = await _cardSearch.GetIndexedVersionAsync(card.Id, ct);
                    _logger.LogTrace("CALL RunProbeAction <- ICardSearch.GetIndexedVersionAsync version={Version}", indexed);
                    if (indexed is not null)
                        timeline.GetVisibleMs = ElapsedMs(committed);
                }

                if (timeline.GetVisibleMs is not null)
                {
                    _logger.LogTrace("CALL RunProbeAction -> ICardSearch.SearchAsync q={Q}", token);
                    CardSearchPage page = await _cardSearch.SearchAsync(byToken, ct);
                    _logger.LogTrace("CALL RunProbeAction <- ICardSearch.SearchAsync total={Total}", page.Total.Value);
                    if (page.Total.Value > 0)
                    {
                        timeline.SearchVisibleMs = ElapsedMs(committed);
                        break;
                    }
                }

                await Task.Delay(PollInterval, _timeProvider, ct);
            }

            timeline.TimedOut = timeline.SearchVisibleMs is null;

            _logger.LogDebug("CALL RunProbeAction -> IOutboxRepository.GetLatestForCardAsync cardId={CardId}", card.Id);
            OutboxEvent? outboxEvent = await _outboxRepository.GetLatestForCardAsync(card.Id, ct);
            _logger.LogDebug("CALL RunProbeAction <- IOutboxRepository.GetLatestForCardAsync status={Status}", outboxEvent?.Status);
            if (outboxEvent?.PickedAt is not null)
                timeline.QueuedMs = outboxEvent.PickedAt.Value - outboxEvent.OccurredAt;
            if (outboxEvent is { PickedAt: not null, ProcessedAt: not null })
                timeline.IndexedMs = outboxEvent.ProcessedAt.Value - outboxEvent.PickedAt.Value;
        }
        finally
        {
            // Clean up even on timeout; the delete goes through the outbox like any other write.
            _logger.LogDebug("CALL RunProbeAction -> ICardRepository.DeleteAsync cardId={CardId}", card.Id);
            await _cardRepository.DeleteAsync(card.Id, card.Version, CancellationToken.None);
            _logger.LogDebug("CALL RunProbeAction <- ICardRepository.DeleteAsync cardId={CardId}", card.Id);
        }

        timeline.TotalMs = ElapsedMs(start);
        _logger.LogInformation(
            "PROBE commit={CommitMs}ms | queued={QueuedMs}ms | indexed={IndexedMs}ms | get-by-id visible=+{GetMs}ms | search visible=+{SearchMs}ms | total={TotalMs}ms{TimedOut}",
            timeline.CommitMs, Show(timeline.QueuedMs), Show(timeline.IndexedMs), Show(timeline.GetVisibleMs), Show(timeline.SearchVisibleMs),
            timeline.TotalMs, timeline.TimedOut ? " (timed out)" : "");

        return timeline;
    }

    private Card NewProbeCard(out string token)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        long nowMs = now.ToUnixTimeMilliseconds();
        token = "probe" + Guid.NewGuid().ToString("N")[..10];

        Card card = new Card
        {
            Source = CardSource.Manual,
            Name = $"Grimoire Probe {token}",
            TypeLine = "Artifact",
            Rarity = "common",
            SetCode = "",
        };
        card.ContentHash = CardContentHash.Compute(card);
        card.Id = Guid.CreateVersion7(now).ToString();
        card.CreatedAt = nowMs;
        card.UpdatedAt = nowMs;
        card.Version = Guid.CreateVersion7(now).ToString();
        return card;
    }

    private static long ElapsedMs(long since) => (long)Stopwatch.GetElapsedTime(since).TotalMilliseconds;

    private static string Show(long? ms) => ms?.ToString() ?? "?";
}
