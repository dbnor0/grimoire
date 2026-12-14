using Grimoire.Common.Cards;

namespace Grimoire.Server.Cards.UpdateCard;

public interface IUpdateCardAction
{
    /// <summary>
    /// Full replace of the card's writable fields (the same ones create reads). The card becomes
    /// <see cref="CardSource.Manual"/>, so the import leaves it alone from now on. Queues its sync to Elasticsearch.
    /// </summary>
    /// <param name="ifMatch">The version the client last saw, or null to update whatever is stored now.</param>
    /// <exception cref="CardNotFoundException">No card has this id.</exception>
    Task<Card> ExecuteAsync(string id, Card card, string? ifMatch, CancellationToken ct);
}
