namespace Grimoire.Common.Cards;

/// <summary>What a card search asks for. Built from query parameters; the action validates and normalizes it.</summary>
public class CardSearchCriteria
{
    /// <summary>Free text over name, type line and oracle text (at most 200 characters).</summary>
    public string? Q { get; set; }

    /// <summary>
    /// Restricts results to these card ids (collection search). Never taken from the request: validation drops it,
    /// and only the collection search action sets it, after validation.
    /// </summary>
    public List<string>? CardIds { get; set; }

    /// <summary>W, U, B, R, G (repeated or comma-separated: <c>colors=R,G</c>). Empty with <see cref="ColorMatch"/> <c>exact</c> or <c>atMost</c> means colorless.</summary>
    public List<string> Colors { get; set; } = [];

    /// <summary><c>including</c> (default), <c>exact</c> or <c>atMost</c>; null when no color filter applies.</summary>
    public string? ColorMatch { get; set; }

    /// <summary>A supertype, type or subtype, e.g. <c>Legendary</c>, <c>Creature</c>, <c>Elf</c>.</summary>
    public string? Type { get; set; }

    public decimal? MvMin { get; set; }
    public decimal? MvMax { get; set; }

    /// <summary>A format the card is legal (or restricted) in, e.g. <c>modern</c>.</summary>
    public string? Format { get; set; }

    public string? Rarity { get; set; }

    /// <summary><c>relevance</c> (default with <see cref="Q"/>), <c>name</c> (default without), <c>mv</c> or <c>price</c>.</summary>
    public string? Sort { get; set; }

    public int PageSize { get; set; }

    /// <summary>The previous page's <c>nextCursor</c>.</summary>
    public string? Cursor { get; set; }
}
