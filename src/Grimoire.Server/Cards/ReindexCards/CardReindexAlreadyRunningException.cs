namespace Grimoire.Server.Cards.ReindexCards;

/// <summary>A reindex is already running; only one at a time.</summary>
public class CardReindexAlreadyRunningException : Exception
{
    public CardReindexAlreadyRunningException()
        : base("A reindex of the cards index is already running.")
    {
    }
}
