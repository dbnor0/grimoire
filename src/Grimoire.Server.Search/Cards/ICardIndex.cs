using Grimoire.Common.Cards;

namespace Grimoire.Server.Search.Cards;

/// <summary>Writes to the <c>cards</c> alias in Elasticsearch.</summary>
public interface ICardIndex
{
    /// <summary>Puts the index template and, if the alias is missing, creates an index behind it. Idempotent.</summary>
    Task EnsureCreatedAsync(CancellationToken ct);

    /// <summary>
    /// Writes all upserts (external version = <see cref="Card.UpdatedAt"/>) and deletes in one <c>_bulk</c> request.
    /// Returns one result per card id. Throws <see cref="SearchUnavailableException"/> when the request as a whole fails.
    /// </summary>
    Task<IReadOnlyDictionary<string, CardIndexResult>> BulkAsync(IReadOnlyList<Card> upserts, IReadOnlyList<string> deleteIds, CancellationToken ct);

    // Reindex: build a new index next to the live one, then move the alias.

    /// <summary>Creates <c>cards-{yyyyMMddHHmmss}</c> without an alias; the template supplies settings and mappings.</summary>
    Task<string> CreateIndexAsync(CancellationToken ct);

    /// <summary>Like <see cref="BulkAsync"/> (external versions), but into a named index instead of the alias.</summary>
    Task<IReadOnlyDictionary<string, CardIndexResult>> CopyIntoAsync(string index, IReadOnlyList<Card> cards, CancellationToken ct);

    /// <summary>Refreshes the index and returns its document count.</summary>
    Task<long> RefreshAndCountAsync(string index, CancellationToken ct);

    /// <summary>Points the alias (as write index) at <paramref name="index"/> in one atomic <c>_aliases</c> request.</summary>
    /// <returns>The indices the alias pointed at before.</returns>
    Task<List<string>> SwitchAliasAsync(string index, CancellationToken ct);

    /// <summary>Deletes <c>cards-*</c> indices beyond the newest <paramref name="keep"/>, never the aliased one.</summary>
    /// <returns>The deleted index names.</returns>
    Task<List<string>> DeleteOldIndicesAsync(int keep, CancellationToken ct);

    /// <summary>Deletes one index (a failed reindex's leftover).</summary>
    Task DeleteIndexAsync(string index, CancellationToken ct);
}
