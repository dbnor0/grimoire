using Grimoire.Common.Cards;

namespace Grimoire.Server.Cards.GetCard;

public interface IGetCardAction
{
    /// <summary>Reads the card from MariaDB, the source of truth (not from Elasticsearch).</summary>
    /// <exception cref="CardNotFoundException">No card has this id.</exception>
    Task<Card> ExecuteAsync(string id, CancellationToken ct);
}
