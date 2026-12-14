namespace Grimoire.Server.Search.Elasticsearch;

/// <summary>The <c>Elasticsearch</c> configuration section.</summary>
public class ElasticsearchOptions
{
    public const string SectionName = "Elasticsearch";

    public string Url { get; set; } = "http://localhost:9200";
    public int RequestTimeoutSeconds { get; set; } = 5;
}
