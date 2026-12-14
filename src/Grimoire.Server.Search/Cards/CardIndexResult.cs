namespace Grimoire.Server.Search.Cards;

public class CardIndexResult
{
    public CardIndexOutcome Outcome { get; set; }

    /// <summary>The ES error when <see cref="Outcome"/> is <see cref="CardIndexOutcome.Failed"/>.</summary>
    public string? Error { get; set; }

    public bool IsSuccess => Outcome != CardIndexOutcome.Failed;
}
