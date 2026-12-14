using Grimoire.Common.Cards;

namespace Grimoire.Server.Cards.CreateCard;

public interface ICreateCardAction
{
    /// <summary>
    /// Creates a <see cref="CardSource.Manual"/> card and queues its sync to Elasticsearch (outbox, same transaction).
    /// Content fields are read from <paramref name="card"/>; id, source, oracle/scryfall ids, faces, EDHREC rank,
    /// timestamps, version and content hash are assigned here.
    /// </summary>
    Task<Card> ExecuteAsync(Card card, CancellationToken ct);
}
