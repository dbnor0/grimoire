using Grimoire.Common.Cards;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Grimoire.Server.Cards.ImportCards;

/// <summary>Thin Quartz adapter: reads the job data and runs <see cref="IImportCardsChore"/>. One import at a time.</summary>
[DisallowConcurrentExecution]
public class ImportCardsJob : IJob
{
    public static readonly JobKey Key = new("import-cards", "cards");

    public const string RunIdKey = "runId";
    public const string FileKeyKey = "fileKey";
    public const string LimitKey = "limit";

    private readonly IImportCardsChore _chore;
    private readonly ILogger<ImportCardsJob> _logger;

    public ImportCardsJob(IImportCardsChore chore, ILogger<ImportCardsJob> logger)
    {
        _chore = chore;
        _logger = logger;
    }

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        JobDataMap data = context.MergedJobDataMap;
        CardImportRun run = new CardImportRun
        {
            RunId = data.GetString(RunIdKey)!,
            FileKey = data.GetString(FileKeyKey)!,
            Limit = data.ContainsKey(LimitKey) ? data.GetInt(LimitKey) : null,
        };

        _logger.LogDebug("CALL ImportCardsJob -> IImportCardsChore.ExecuteAsync runId={RunId}", run.RunId);
        CardImportStats stats = await _chore.ExecuteAsync(run, cancellationToken);
        _logger.LogDebug("CALL ImportCardsJob <- IImportCardsChore.ExecuteAsync runId={RunId} elapsedMs={ElapsedMs}", run.RunId, stats.ElapsedMs);
    }
}
