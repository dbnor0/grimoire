namespace Grimoire.Server.Cards.DeleteCard;

public interface IDeleteCardAction
{
    /// <summary>
    /// Deletes a Manual card, removes it from every collection (cascade) and queues its removal from Elasticsearch.
    /// </summary>
    /// <param name="ifMatch">The version the client last saw, or null to delete whatever is stored now.</param>
    /// <exception cref="CardNotFoundException">No card has this id.</exception>
    /// <exception cref="ImportedCardDeletionException">The card comes from the Scryfall import.</exception>
    Task ExecuteAsync(string id, string? ifMatch, CancellationToken ct);
}
