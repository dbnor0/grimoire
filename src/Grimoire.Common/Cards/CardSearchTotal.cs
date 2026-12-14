namespace Grimoire.Common.Cards;

/// <summary>Hit count. Counting stops at 10,000: then <see cref="Relation"/> is <c>gte</c> instead of <c>eq</c>.</summary>
public class CardSearchTotal
{
    public long Value { get; set; }
    public string Relation { get; set; } = "eq";
}
