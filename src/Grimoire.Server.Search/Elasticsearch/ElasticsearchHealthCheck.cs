using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.Cluster;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using HealthStatus = Elastic.Clients.Elasticsearch.HealthStatus;

namespace Grimoire.Server.Search.Elasticsearch;

public class ElasticsearchHealthCheck : IHealthCheck
{
    private readonly ElasticsearchClient _client;
    private readonly ILogger<ElasticsearchHealthCheck> _logger;

    public ElasticsearchHealthCheck(ElasticsearchClient client, ILogger<ElasticsearchHealthCheck> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("CALL ElasticsearchHealthCheck -> ElasticsearchClient.Cluster.HealthAsync");
        HealthResponse response = await _client.Cluster.HealthAsync(cancellationToken);
        _logger.LogDebug("CALL ElasticsearchHealthCheck <- ElasticsearchClient.Cluster.HealthAsync valid={Valid}", response.IsValidResponse);

        if (!response.IsValidResponse)
        {
            response.TryGetOriginalException(out Exception? ex);
            return HealthCheckResult.Unhealthy("Elasticsearch is unreachable.", ex);
        }

        string description = $"cluster '{response.ClusterName}' status={response.Status}";
        return response.Status switch
        {
            HealthStatus.Green => HealthCheckResult.Healthy(description),
            HealthStatus.Yellow => HealthCheckResult.Degraded(description),
            _ => HealthCheckResult.Unhealthy(description),
        };
    }
}
