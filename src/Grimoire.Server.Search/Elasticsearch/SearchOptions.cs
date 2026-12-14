namespace Grimoire.Server.Search.Elasticsearch;

/// <summary>The <c>Search</c> configuration section.</summary>
public class SearchOptions
{
    public const string SectionName = "Search";

    /// <summary>Log every ES request body at Information level (paste into Kibana Dev Tools).</summary>
    public bool LogQueries { get; set; }
}
