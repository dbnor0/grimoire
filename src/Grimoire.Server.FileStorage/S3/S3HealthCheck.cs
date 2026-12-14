using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Grimoire.Server.FileStorage.S3;

public class S3HealthCheck : IHealthCheck
{
    private readonly IAmazonS3 _s3;
    private readonly S3Options _options;
    private readonly ILogger<S3HealthCheck> _logger;

    public S3HealthCheck(IAmazonS3 s3, IOptions<S3Options> options, ILogger<S3HealthCheck> logger)
    {
        _s3 = s3;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            // Proves the endpoint is up, the credentials work and the bucket exists.
            _logger.LogDebug("CALL S3HealthCheck -> IAmazonS3.ListObjectsV2Async bucket={Bucket}", _options.Bucket);
            await _s3.ListObjectsV2Async(new ListObjectsV2Request { BucketName = _options.Bucket, MaxKeys = 1 }, cancellationToken);
            _logger.LogDebug("CALL S3HealthCheck <- IAmazonS3.ListObjectsV2Async bucket={Bucket}", _options.Bucket);

            return HealthCheckResult.Healthy($"bucket '{_options.Bucket}' at {_options.ServiceUrl}");
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("File storage is unreachable.", ex);
        }
    }
}
