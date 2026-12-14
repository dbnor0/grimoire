namespace Grimoire.Server.CollectionCards;

/// <summary>A collection references cards that don't exist.</summary>
public class UnknownCardsException : Exception
{
    public UnknownCardsException(IReadOnlyList<string> cardIds)
        : base($"{cardIds.Count} card id(s) do not exist.")
    {
        CardIds = cardIds;
    }

    public IReadOnlyList<string> CardIds { get; }
}
