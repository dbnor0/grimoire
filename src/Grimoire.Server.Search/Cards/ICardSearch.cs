using Grimoire.Common.Cards;

namespace Grimoire.Server.Search.Cards;

/// <summary>Reads the <c>cards</c> alias in Elasticsearch.</summary>
public interface ICardSearch
{
    /// <summary>One page of hits plus totals and facets for already-validated criteria.</summary>
    /// <exception cref="SearchUnavailableException">Elasticsearch is unreachable or failed the request.</exception>
    /// <exception cref="System.ComponentModel.DataAnnotations.ValidationException">The cursor doesn't belong to this search.</exception>
    Task<CardSearchPage> SearchAsync(CardSearchCriteria criteria, CancellationToken ct);

    /// <summary>
    /// The indexed document's <c>updatedAt</c> (its external version) via a realtime GET by id, which sees a write
    /// as soon as it is indexed, before any refresh. Null when the index has no such document.
    /// </summary>
    /// <exception cref="SearchUnavailableException">Elasticsearch is unreachable or failed the request.</exception>
    Task<long?> GetIndexedVersionAsync(string id, CancellationToken ct);

    /// <summary>
    /// Every indexed card's id → <c>version</c> (the DB concurrency token), read with <c>search_after</c> in id order
    /// and <c>_source</c> limited to the version. For the consistency check.
    /// </summary>
    /// <exception cref="SearchUnavailableException">Elasticsearch is unreachable or failed the request.</exception>
    Task<Dictionary<string, string>> GetAllVersionsAsync(CancellationToken ct);

    /// <summary>Card names matching what has been typed so far (each word a prefix, the last one possibly partial).</summary>
    /// <exception cref="SearchUnavailableException">Elasticsearch is unreachable or failed the request.</exception>
    Task<CardSuggestions> SuggestAsync(string prefix, int limit, CancellationToken ct);
}
