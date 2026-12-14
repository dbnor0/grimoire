using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Grimoire.Common.Cards;

namespace Grimoire.Server.Cards;

/// <summary>
/// Validation and normalization of card search parameters (card search and collection search).
/// Throws <see cref="ValidationException"/> on the first invalid parameter.
/// </summary>
public static class CardSearchCriteriaValidator
{
    private const int MaxQueryLength = 200;
    private const int MaxTypeLength = 100;
    private const int MaxFormatLength = 32;
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 100;

    private static readonly string[] ColorOrder = ["W", "U", "B", "R", "G"];
    private static readonly string[] ColorMatches = ["including", "exact", "atMost"];
    private static readonly string[] Sorts = ["relevance", "name", "mv", "price"];
    private static readonly string[] Rarities = ["common", "uncommon", "rare", "mythic", "special", "bonus"];

    /// <summary>
    /// A new, normalized criteria: trimmed text, canonical spellings, defaults filled in.
    /// <see cref="CardSearchCriteria.CardIds"/> is always dropped; it is not a request parameter.
    /// </summary>
    public static CardSearchCriteria Validate(CardSearchCriteria criteria)
    {
        string? q = Text(criteria.Q, "q", MaxQueryLength);
        List<string> colors = Colors(criteria.Colors);
        string? colorMatch = OneOf(criteria.ColorMatch, "colorMatch", ColorMatches);

        if (criteria.MvMin < 0 || criteria.MvMax < 0)
            throw Invalid("mvMin", "mvMin and mvMax must be 0 or more.");
        if (criteria.MvMin > criteria.MvMax)
            throw Invalid("mvMin", "mvMin must not be greater than mvMax.");

        int pageSize = criteria.PageSize == 0 ? DefaultPageSize : criteria.PageSize;
        if (pageSize is < 1 or > MaxPageSize)
            throw Invalid("pageSize", $"pageSize must be between 1 and {MaxPageSize}.");

        string? type = Text(criteria.Type, "type", MaxTypeLength);

        return new CardSearchCriteria
        {
            Q = q,
            Colors = colors,
            // No color filter unless colors or a match mode were given; colors alone mean "including".
            ColorMatch = colorMatch ?? (colors.Count > 0 ? "including" : null),
            // Types are stored capitalized ("Creature", "Elf"); keyword fields match exactly.
            Type = type is null ? null : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(type.ToLowerInvariant()),
            MvMin = criteria.MvMin,
            MvMax = criteria.MvMax,
            Format = Text(criteria.Format, "format", MaxFormatLength)?.ToLowerInvariant(),
            Rarity = OneOf(criteria.Rarity, "rarity", Rarities),
            Sort = OneOf(criteria.Sort, "sort", Sorts) ?? (q is null ? "name" : "relevance"),
            PageSize = pageSize,
            Cursor = string.IsNullOrWhiteSpace(criteria.Cursor) ? null : criteria.Cursor.Trim(),
        };
    }

    private static string? Text(string? value, string field, int maxLength)
    {
        string? trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (trimmed is { Length: var length } && length > maxLength)
            throw Invalid(field, $"{field} must be at most {maxLength} characters.");
        return trimmed;
    }

    /// <summary>Case-insensitive; returns the canonical spelling.</summary>
    private static string? OneOf(string? value, string field, string[] allowed)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        return allowed.FirstOrDefault(a => string.Equals(a, value.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw Invalid(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
    }

    /// <summary>Accepts repeated values and comma-separated ones (<c>colors=R,G</c>); returns them in WUBRG order.</summary>
    private static List<string> Colors(List<string> colors)
    {
        HashSet<string> given = [];
        foreach (string color in colors.SelectMany(c => (c ?? "").Split(',')))
        {
            string normalized = color.Trim().ToUpperInvariant();
            if (normalized.Length == 0)
                continue;
            if (!ColorOrder.Contains(normalized))
                throw Invalid("colors", "colors may only contain W, U, B, R and G.");
            given.Add(normalized);
        }

        return ColorOrder.Where(given.Contains).ToList();
    }

    private static ValidationException Invalid(string member, string message) =>
        new(new ValidationResult(message, [member]), null, null);
}
