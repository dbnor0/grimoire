using Grimoire.Server.Sync;
using Grimoire.Server.Sync.CheckConsistency;
using Grimoire.Server.Sync.GetSyncStatus;
using Grimoire.Server.Sync.RepairConsistency;
using Grimoire.Server.Sync.RunProbe;
using Grimoire.Server.Sync.SetSyncPaused;

namespace Grimoire.Server.Host.Configuration;

public static class SyncExtensions
{
    /// <summary>The outbox processor that delivers card changes to Elasticsearch, its pause switch and its diagnostics actions.</summary>
    public static IServiceCollection AddSync(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SyncOptions>(configuration.GetSection(SyncOptions.SectionName));
        services.AddSingleton<SyncSwitch>();
        services.AddHostedService<OutboxProcessor>();

        services.AddScoped<IGetSyncStatusAction, GetSyncStatusAction>();
        services.AddScoped<ISetSyncPausedAction, SetSyncPausedAction>();
        services.AddScoped<IRunProbeAction, RunProbeAction>();
        services.AddScoped<ICheckConsistencyAction, CheckConsistencyAction>();
        services.AddScoped<IRepairConsistencyAction, RepairConsistencyAction>();
        return services;
    }
}
