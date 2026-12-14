using Quartz;

namespace Grimoire.Server.Host.Configuration;

public static class SchedulingExtensions
{
    /// <summary>
    /// Quartz with the in-memory job store: nothing survives a restart. Jobs are resolved from a DI scope per run,
    /// so they can take scoped services. On shutdown, running jobs get their cancellation token signalled.
    /// </summary>
    public static IServiceCollection AddScheduling(this IServiceCollection services)
    {
        services.AddQuartz();
        services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
        return services;
    }
}
