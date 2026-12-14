using Grimoire.Server.Database.Cards;
using Grimoire.Server.Database.CollectionCards;
using Grimoire.Server.Database.MariaDb;
using Grimoire.Server.Database.Outbox;
using Grimoire.Server.Database.Users;
using Microsoft.EntityFrameworkCore;

namespace Grimoire.Server.Host.Configuration;

public static class DatabaseExtensions
{
    public const string ConnectionStringName = "Grimoire";

    public static IServiceCollection AddMariaDbDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Missing connection string 'ConnectionStrings:{ConnectionStringName}'.");

        // The factory serves repositories that need a fresh context per unit of work (import batches);
        // the scoped context serves everything else.
        services.AddDbContextFactory<GrimoireDbContext>(options => options.UseMySql(
            connectionString,
            new MariaDbServerVersion(new Version(11, 4)),
            mysql => mysql.EnableRetryOnFailure()));
        services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<GrimoireDbContext>>().CreateDbContext());

        services.AddScoped<ICardRepository, CardMariaDbRepository>();
        services.AddScoped<IOutboxRepository, OutboxMariaDbRepository>();
        services.AddScoped<IUserRepository, UserMariaDbRepository>();
        services.AddScoped<ICollectionCardRepository, CollectionCardMariaDbRepository>();

        services.AddHealthChecks()
            .AddCheck<MariaDbHealthCheck>("mariadb", timeout: TimeSpan.FromSeconds(3));

        return services;
    }

    /// <summary>Applies pending EF migrations. Called at startup in Development only.</summary>
    public static async Task ApplyMariaDbMigrationsAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        GrimoireDbContext db = scope.ServiceProvider.GetRequiredService<GrimoireDbContext>();
        ILogger logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseExtensions));

        logger.LogDebug("CALL DatabaseExtensions -> DatabaseFacade.MigrateAsync");
        await db.Database.MigrateAsync(ct);
        logger.LogDebug("CALL DatabaseExtensions <- DatabaseFacade.MigrateAsync");
    }
}
