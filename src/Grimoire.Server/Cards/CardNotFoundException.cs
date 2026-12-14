namespace Grimoire.Server.Cards;

public class CardNotFoundException : Exception
{
    public CardNotFoundException(string cardId)
        : base($"Card '{cardId}' does not exist.")
    {
        CardId = cardId;
    }

    public string CardId { get; }
}
