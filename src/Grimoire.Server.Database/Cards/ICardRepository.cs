using Grimoire.Common.Cards;

namespace Grimoire.Server.Database.Cards;

public interface ICardRepository
{
    /// <summary>
    /// Upserts one import batch in a single <c>SaveChanges</c>, matching on <see cref="Card.OracleId"/>.
    /// New cards are inserted as <see cref="CardSource.Scryfall"/>; <see cref="CardSource.Manual"/> cards are left alone;
    /// cards whose <see cref="Card.ContentHash"/> is unchanged are skipped. Every insert and update writes an outbox event.
    /// </summary>
    /// <param name="cards">Mapped cards with content fields and <see cref="Card.ContentHash"/> set; ids, timestamps and versions are assigned here.</param>
    Task<CardImportStats> ImportBatchAsync(IReadOnlyList<Card> cards, CancellationToken ct);

    /// <summary>
    /// Inserts a card whose id, timestamps, version and hash are already set, together with its outbox
    /// event, in one <c>SaveChanges</c>: the dual write to Elasticsearch happens through the outbox.
    /// </summary>
    Task AddAsync(Card card, CancellationToken ct);

    /// <summary>
    /// Overwrites every column of the card with <paramref name="card"/> (whose new version, timestamps and hash are
    /// already set) plus an outbox event, in one <c>SaveChanges</c>. The UPDATE runs as <c>WHERE Version = expectedVersion</c>.
    /// </summary>
    /// <exception cref="Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException">
    /// The stored version isn't <paramref name="expectedVersion"/> (or the card is gone).
    /// </exception>
    Task UpdateAsync(Card card, string expectedVersion, CancellationToken ct);

    /// <summary>
    /// Deletes the card (<c>WHERE Id = @id AND Version = @expectedVersion</c>) plus a Delete outbox event, in one
    /// <c>SaveChanges</c>. The database cascades the delete to every collection entry of the card.
    /// </summary>
    /// <exception cref="Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException">
    /// The stored version isn't <paramref name="expectedVersion"/> (or the card is already gone).
    /// </exception>
    Task DeleteAsync(string id, string expectedVersion, CancellationToken ct);

    /// <summary>
    /// Re-asserts these cards without changing their content: a new <c>UpdatedAt</c> (so a higher external version)
    /// and <c>Version</c>, plus an outbox event each, in one <c>SaveChanges</c>. Ids that no longer exist are skipped.
    /// For repairs: re-sending an unchanged version can lose to an ES delete tombstone.
    /// </summary>
    /// <returns>The number of cards touched.</returns>
    Task<int> TouchAsync(IReadOnlyCollection<string> ids, CancellationToken ct);

    /// <summary>Every card's id → <c>Version</c>. For the consistency check (~36k small rows).</summary>
    Task<Dictionary<string, string>> GetAllVersionsAsync(CancellationToken ct);

    /// <summary>Keyset pagination over all cards in id order: the cards with an id greater than <paramref name="afterId"/>.</summary>
    Task<List<Card>> ListAsync(string? afterId, int limit, CancellationToken ct);

    /// <returns>The card, untracked, or null when there is none with this id.</returns>
    Task<Card?> GetByIdAsync(string id, CancellationToken ct);

    /// <summary>Current state of the given cards, untracked. Missing ids are simply absent.</summary>
    Task<List<Card>> GetByIdsAsync(IReadOnlyCollection<string> ids, CancellationToken ct);

    /// <summary>Which of the given ids belong to existing cards.</summary>
    Task<HashSet<string>> FindExistingIdsAsync(IReadOnlyCollection<string> ids, CancellationToken ct);
}
