namespace Grimoire.Common.Cards;

/// <summary>A scheduled rebuild of the cards index. Progress and results go to <c>REINDEX</c> log lines.</summary>
public class CardReindexRun
{
    public string RunId { get; set; } = null!;
}
