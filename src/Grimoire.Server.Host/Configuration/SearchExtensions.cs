using Elastic.Clients.Elasticsearch;
using Grimoire.Server.Search.Cards;
using Grimoire.Server.Search.Elasticsearch;
using Microsoft.Extensions.Options;

namespace Grimoire.Server.Host.Configuration;

public static class SearchExtensions
{
    public static IServiceCollection AddElasticsearchSearch(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ElasticsearchOptions>(configuration.GetSection(ElasticsearchOptions.SectionName));
        services.Configure<SearchOptions>(configuration.GetSection(SearchOptions.SectionName));

        // One client for the whole app: it owns the connection pool.
        services.AddSingleton(sp =>
        {
            ElasticsearchOptions options = sp.GetRequiredService<IOptions<ElasticsearchOptions>>().Value;
            ElasticsearchClientSettings settings = new ElasticsearchClientSettings(new Uri(options.Url))
                .RequestTimeout(TimeSpan.FromSeconds(options.RequestTimeoutSeconds));
            return new ElasticsearchClient(settings);
        });

        services.AddScoped<ICardIndex, CardElasticsearchIndex>();
        services.AddScoped<ICardSearch, CardElasticsearchSearch>();

        services.AddHealthChecks()
            .AddCheck<ElasticsearchHealthCheck>("elasticsearch", timeout: TimeSpan.FromSeconds(3));

        return services;
    }
}
