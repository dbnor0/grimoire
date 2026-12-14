using Grimoire.Common.CollectionCards;

namespace Grimoire.Server.Database.CollectionCards;

public interface ICollectionCardRepository
{
    /// <summary>
    /// Makes the user's collection exactly <paramref name="entries"/> in one <c>SaveChanges</c>, matching by
    /// (card, finish, condition): new keys are inserted, changed quantity/notes updated, missing keys deleted,
    /// identical entries left alone (their version doesn't change).
    /// </summary>
    /// <param name="expectedVersion">The client's If-Match (a <see cref="CollectionVersion"/>), or null to skip the check.</param>
    /// <exception cref="Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException">
    /// The collection's version isn't <paramref name="expectedVersion"/>, or an entry changed while saving.
    /// </exception>
    Task<CollectionChanges> ReplaceAsync(string userId, IReadOnlyList<CollectionCard> entries, string? expectedVersion, CancellationToken ct);

    /// <summary>Keyset pagination: the user's entries with an id greater than <paramref name="afterId"/>, in id order.</summary>
    Task<List<CollectionCard>> ListAsync(string userId, string? afterId, int limit, CancellationToken ct);

    /// <summary>The distinct ids of the cards the user owns (any finish or condition).</summary>
    Task<List<string>> GetCardIdsAsync(string userId, CancellationToken ct);

    /// <summary>The user's entries for these cards, in id order.</summary>
    Task<List<CollectionCard>> ListByCardIdsAsync(string userId, IReadOnlyCollection<string> cardIds, CancellationToken ct);

    /// <summary>The current <see cref="CollectionVersion"/> of the user's whole collection.</summary>
    Task<string> GetVersionAsync(string userId, CancellationToken ct);
}
