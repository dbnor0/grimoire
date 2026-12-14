using Grimoire.Common.Cards;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Grimoire.Server.Cards.ReindexCards;

public class ReindexCardsAction : IReindexCardsAction
{
    private readonly ISchedulerFactory _schedulerFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ReindexCardsAction> _logger;

    public ReindexCardsAction(ISchedulerFactory schedulerFactory, TimeProvider timeProvider, ILogger<ReindexCardsAction> logger)
    {
        _schedulerFactory = schedulerFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<CardReindexRun> ExecuteAsync(CancellationToken ct)
    {
        CardReindexRun run = new CardReindexRun { RunId = Guid.CreateVersion7(_timeProvider.GetUtcNow()).ToString() };

        IJobDetail job = JobBuilder.Create<ReindexCardsJob>()
            .WithIdentity(ReindexCardsJob.Key)
            .UsingJobData(ReindexCardsJob.RunIdKey, run.RunId)
            .Build();
        ITrigger trigger = TriggerBuilder.Create().StartNow().Build();

        _logger.LogDebug("CALL ReindexCardsAction -> ISchedulerFactory.GetScheduler");
        IScheduler scheduler = await _schedulerFactory.GetScheduler(ct);
        _logger.LogDebug("CALL ReindexCardsAction <- ISchedulerFactory.GetScheduler");

        try
        {
            // Fixed job key, so a second schedule while one runs fails atomically (same as the import).
            _logger.LogDebug("CALL ReindexCardsAction -> IScheduler.ScheduleJob runId={RunId}", run.RunId);
            await scheduler.ScheduleJob(job, trigger, cancellationToken: ct);
            _logger.LogDebug("CALL ReindexCardsAction <- IScheduler.ScheduleJob runId={RunId}", run.RunId);
        }
        catch (ObjectAlreadyExistsException)
        {
            _logger.LogDebug("CALL ReindexCardsAction <- IScheduler.ScheduleJob threw ObjectAlreadyExistsException");
            throw new CardReindexAlreadyRunningException();
        }

        return run;
    }
}
