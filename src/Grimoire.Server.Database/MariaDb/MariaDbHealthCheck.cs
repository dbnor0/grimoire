using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Database.MariaDb;

public class MariaDbHealthCheck : IHealthCheck
{
    private readonly GrimoireDbContext _db;
    private readonly ILogger<MariaDbHealthCheck> _logger;

    public MariaDbHealthCheck(GrimoireDbContext db, ILogger<MariaDbHealthCheck> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            // A plain round-trip, bypassing the retry strategy so an outage reports quickly.
            DbConnection connection = _db.Database.GetDbConnection();

            _logger.LogDebug("CALL MariaDbHealthCheck -> DbConnection.OpenAsync");
            await connection.OpenAsync(cancellationToken);
            _logger.LogDebug("CALL MariaDbHealthCheck <- DbConnection.OpenAsync");

            try
            {
                await using DbCommand command = connection.CreateCommand();
                command.CommandText = "SELECT VERSION()";

                _logger.LogDebug("CALL MariaDbHealthCheck -> DbCommand.ExecuteScalarAsync");
                object? version = await command.ExecuteScalarAsync(cancellationToken);
                _logger.LogDebug("CALL MariaDbHealthCheck <- DbCommand.ExecuteScalarAsync version={Version}", version);

                return HealthCheckResult.Healthy($"MariaDB {version}");
            }
            finally
            {
                await connection.CloseAsync();
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("MariaDB is unreachable.", ex);
        }
    }
}
