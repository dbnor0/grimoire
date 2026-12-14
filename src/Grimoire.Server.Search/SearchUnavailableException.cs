namespace Grimoire.Server.Search;

/// <summary>Elasticsearch could not be reached or rejected a whole request (not a single document).</summary>
public class SearchUnavailableException : Exception
{
    public SearchUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
