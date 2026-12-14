namespace Grimoire.Server.Cards;

/// <summary>
/// Only Manual cards can be deleted: the next import would re-insert a deleted Scryfall card.
/// Editing the card first makes it Manual.
/// </summary>
public class ImportedCardDeletionException : Exception
{
    public ImportedCardDeletionException(string cardId)
        : base($"Card '{cardId}' comes from the Scryfall import and would be re-imported. Only Manual cards can be deleted; edit it first to make it Manual.")
    {
        CardId = cardId;
    }

    public string CardId { get; }
}
