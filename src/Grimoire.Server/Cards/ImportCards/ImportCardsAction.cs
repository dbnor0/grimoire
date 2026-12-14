using System.ComponentModel.DataAnnotations;
using Grimoire.Common.Cards;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Grimoire.Server.Cards.ImportCards;

public class ImportCardsAction : IImportCardsAction
{
    /// <summary>Where the Scryfall file is uploaded (see CLAUDE.md, "Getting the file").</summary>
    public const string ScryfallFileKey = "scryfall/oracle-cards.jsonl.gz";

    private readonly ISchedulerFactory _schedulerFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ImportCardsAction> _logger;

    public ImportCardsAction(ISchedulerFactory schedulerFactory, TimeProvider timeProvider, ILogger<ImportCardsAction> logger)
    {
        _schedulerFactory = schedulerFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<CardImportRun> ExecuteAsync(int? limit, CancellationToken ct)
    {
        if (limit is < 1)
            throw new ValidationException(new ValidationResult("limit must be at least 1.", ["limit"]), null, limit);

        CardImportRun run = new CardImportRun
        {
            RunId = Guid.CreateVersion7(_timeProvider.GetUtcNow()).ToString(),
            FileKey = ScryfallFileKey,
            Limit = limit,
        };

        JobBuilder<ImportCardsJob> jobBuilder = JobBuilder.Create<ImportCardsJob>()
            .WithIdentity(ImportCardsJob.Key)
            .UsingJobData(ImportCardsJob.RunIdKey, run.RunId)
            .UsingJobData(ImportCardsJob.FileKeyKey, run.FileKey);
        if (run.Limit is not null)
            jobBuilder = jobBuilder.UsingJobData(ImportCardsJob.LimitKey, run.Limit.Value);

        ITrigger trigger = TriggerBuilder.Create().StartNow().Build();

        _logger.LogDebug("CALL ImportCardsAction -> ISchedulerFactory.GetScheduler");
        IScheduler scheduler = await _schedulerFactory.GetScheduler(ct);
        _logger.LogDebug("CALL ImportCardsAction <- ISchedulerFactory.GetScheduler");

        try
        {
            // The job has a fixed key and exists until its run finishes, so a second schedule fails atomically.
            _logger.LogDebug("CALL ImportCardsAction -> IScheduler.ScheduleJob runId={RunId}", run.RunId);
            await scheduler.ScheduleJob(jobBuilder.Build(), trigger, cancellationToken: ct);
            _logger.LogDebug("CALL ImportCardsAction <- IScheduler.ScheduleJob runId={RunId}", run.RunId);
        }
        catch (ObjectAlreadyExistsException)
        {
            _logger.LogDebug("CALL ImportCardsAction <- IScheduler.ScheduleJob threw ObjectAlreadyExistsException");
            throw new CardImportAlreadyRunningException();
        }

        return run;
    }
}
