using Grimoire.Common.Cards;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Grimoire.Server.Cards.ReindexCards;

/// <summary>Thin Quartz adapter: runs <see cref="IReindexCardsChore"/>. One reindex at a time.</summary>
[DisallowConcurrentExecution]
public class ReindexCardsJob : IJob
{
    public static readonly JobKey Key = new("reindex-cards", "cards");

    public const string RunIdKey = "runId";

    private readonly IReindexCardsChore _chore;
    private readonly ILogger<ReindexCardsJob> _logger;

    public ReindexCardsJob(IReindexCardsChore chore, ILogger<ReindexCardsJob> logger)
    {
        _chore = chore;
        _logger = logger;
    }

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        CardReindexRun run = new CardReindexRun { RunId = context.MergedJobDataMap.GetString(RunIdKey)! };

        _logger.LogDebug("CALL ReindexCardsJob -> IReindexCardsChore.ExecuteAsync runId={RunId}", run.RunId);
        CardReindexStats stats = await _chore.ExecuteAsync(run, cancellationToken);
        _logger.LogDebug("CALL ReindexCardsJob <- IReindexCardsChore.ExecuteAsync runId={RunId} switched={Switched}", run.RunId, stats.Switched);
    }
}
