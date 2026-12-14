using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Grimoire.Server.FileStorage.S3;

public class S3FileStorage : IFileStorage
{
    private readonly IAmazonS3 _s3;
    private readonly S3Options _options;
    private readonly ILogger<S3FileStorage> _logger;

    public S3FileStorage(IAmazonS3 s3, IOptions<S3Options> options, ILogger<S3FileStorage> logger)
    {
        _s3 = s3;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<Stream> OpenReadAsync(string key, CancellationToken ct)
    {
        _logger.LogDebug("CALL S3FileStorage -> IAmazonS3.GetObjectAsync bucket={Bucket} key={Key}", _options.Bucket, key);
        // The response owns the HTTP connection; disposing the returned stream releases it.
        GetObjectResponse response = await _s3.GetObjectAsync(_options.Bucket, key, ct);
        _logger.LogDebug("CALL S3FileStorage <- IAmazonS3.GetObjectAsync bytes={Bytes}", response.ContentLength);

        return response.ResponseStream;
    }
}
