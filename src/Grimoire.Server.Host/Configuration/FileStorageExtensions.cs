using Amazon.Runtime;
using Amazon.S3;
using Grimoire.Server.FileStorage;
using Grimoire.Server.FileStorage.S3;
using Microsoft.Extensions.Options;

namespace Grimoire.Server.Host.Configuration;

public static class FileStorageExtensions
{
    public static IServiceCollection AddS3FileStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<S3Options>(configuration.GetSection(S3Options.SectionName));

        services.AddSingleton<IAmazonS3>(sp =>
        {
            S3Options options = sp.GetRequiredService<IOptions<S3Options>>().Value;
            AmazonS3Config config = new AmazonS3Config
            {
                ServiceURL = options.ServiceUrl,
                ForcePathStyle = true, // http://host/bucket/key, not http://bucket.host/key
                AuthenticationRegion = "us-east-1",
                // SDK v4 adds checksums to every request by default; S3-compatible stores don't all support them.
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
            };
            return new AmazonS3Client(new BasicAWSCredentials(options.AccessKey, options.SecretKey), config);
        });

        services.AddSingleton<IFileStorage, S3FileStorage>();

        services.AddHealthChecks()
            .AddCheck<S3HealthCheck>("filestorage", timeout: TimeSpan.FromSeconds(3));

        return services;
    }
}
