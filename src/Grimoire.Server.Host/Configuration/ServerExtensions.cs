using Grimoire.Common.Timing;

namespace Grimoire.Server.Host.Configuration;

public static class ServerExtensions
{
    /// <summary>Shared server services: the clock and the per-request timer.</summary>
    public static IServiceCollection AddServerCore(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<OperationTimer>();
        return services;
    }
}
