using System.ComponentModel.DataAnnotations;
using Grimoire.Common.Cards;

namespace Grimoire.Server.Cards;

/// <summary>
/// Validation and normalization of the card fields the API lets clients write (create and update).
/// Throws <see cref="ValidationException"/> on the first invalid field.
/// </summary>
public static class CardContentValidator
{
    // Column sizes from CardConfiguration.
    private const int MaxNameLength = 300;
    private const int MaxTypeLineLength = 300;
    private const int MaxManaCostLength = 100;
    private const int MaxStatLength = 16;
    private const int MaxSetCodeLength = 16;
    private const int MaxImageUrlLength = 500;

    private const int MaxOracleTextLength = 10_000;
    private const int MaxKeywords = 50;
    private const int MaxKeywordLength = 100;
    private const int MaxFormatLength = 32;
    private const decimal MaxManaValue = 1000;
    private const decimal MaxPriceUsd = 1_000_000;
    private const string DefaultRarity = "common";

    /// <summary>WUBRG: the order colors are stored in.</summary>
    private static readonly string[] ColorOrder = ["W", "U", "B", "R", "G"];

    private static readonly HashSet<string> Rarities = ["common", "uncommon", "rare", "mythic", "special", "bonus"];

    /// <summary>
    /// A new card holding only the validated, normalized writable fields of <paramref name="input"/>:
    /// name, mana cost and value, type line, oracle text, power, toughness, loyalty, colors, color identity,
    /// keywords, legalities, rarity, set code, release date, price and image URL. Everything else is left at its default.
    /// </summary>
    public static Card Validate(Card input) => new()
    {
        Name = RequiredText(input.Name, "name", MaxNameLength),
        ManaCost = OptionalText(input.ManaCost, "manaCost", MaxManaCostLength),
        ManaValue = InRange(input.ManaValue, "manaValue", MaxManaValue),
        TypeLine = RequiredText(input.TypeLine, "typeLine", MaxTypeLineLength),
        OracleText = OptionalText(input.OracleText, "oracleText", MaxOracleTextLength),
        Power = OptionalText(input.Power, "power", MaxStatLength),
        Toughness = OptionalText(input.Toughness, "toughness", MaxStatLength),
        Loyalty = OptionalText(input.Loyalty, "loyalty", MaxStatLength),
        Colors = Colors(input.Colors, "colors"),
        ColorIdentity = Colors(input.ColorIdentity, "colorIdentity"),
        Keywords = Keywords(input.Keywords),
        Legalities = Legalities(input.Legalities),
        Rarity = Rarity(input.Rarity),
        SetCode = OptionalText(input.SetCode, "setCode", MaxSetCodeLength)?.ToLowerInvariant() ?? "",
        ReleasedAt = input.ReleasedAt,
        PriceUsd = input.PriceUsd is null ? null : InRange(input.PriceUsd.Value, "priceUsd", MaxPriceUsd),
        ImageUrl = ImageUrl(input.ImageUrl),
    };

    private static string RequiredText(string? value, string field, int maxLength) =>
        OptionalText(value, field, maxLength) ?? throw Invalid(field, $"{field} is required.");

    /// <summary>Trimmed; blank becomes null.</summary>
    private static string? OptionalText(string? value, string field, int maxLength)
    {
        string? trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (trimmed is { Length: var length } && length > maxLength)
            throw Invalid(field, $"{field} must be at most {maxLength} characters.");
        return trimmed;
    }

    private static decimal InRange(decimal value, string field, decimal max)
    {
        if (value < 0 || value > max)
            throw Invalid(field, $"{field} must be between 0 and {max}.");
        if (decimal.Round(value, 2) != value)
            throw Invalid(field, $"{field} can have at most 2 decimal places.");
        return value;
    }

    /// <summary>Uppercase W, U, B, R, G only; duplicates removed; stored in WUBRG order. Colorless is an empty list.</summary>
    private static List<string> Colors(List<string>? colors, string field)
    {
        HashSet<string> given = [];
        foreach (string color in colors ?? [])
        {
            string normalized = (color ?? "").Trim().ToUpperInvariant();
            if (!ColorOrder.Contains(normalized))
                throw Invalid(field, $"{field} may only contain W, U, B, R and G.");
            given.Add(normalized);
        }

        return ColorOrder.Where(given.Contains).ToList();
    }

    private static List<string> Keywords(List<string>? keywords)
    {
        List<string> result = [];
        foreach (string keyword in keywords ?? [])
        {
            string? trimmed = OptionalText(keyword, "keywords", MaxKeywordLength);
            if (trimmed is not null && !result.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
                result.Add(trimmed);
        }

        if (result.Count > MaxKeywords)
            throw Invalid("keywords", $"keywords can have at most {MaxKeywords} entries.");
        return result;
    }

    /// <summary>Format names lowercased (as Scryfall spells them, e.g. "modern"); sorted like the import does.</summary>
    private static Dictionary<string, Legality> Legalities(Dictionary<string, Legality>? legalities)
    {
        Dictionary<string, Legality> result = [];
        foreach ((string format, Legality legality) in (legalities ?? []).OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            string normalized = format.Trim().ToLowerInvariant();
            if (normalized.Length == 0 || normalized.Length > MaxFormatLength)
                throw Invalid("legalities", $"Format names must be 1 to {MaxFormatLength} characters.");
            if (!Enum.IsDefined(legality))
                throw Invalid("legalities", $"Unknown legality for '{normalized}'.");
            result[normalized] = legality;
        }

        return result;
    }

    private static string Rarity(string? rarity)
    {
        string normalized = string.IsNullOrWhiteSpace(rarity) ? DefaultRarity : rarity.Trim().ToLowerInvariant();
        if (!Rarities.Contains(normalized))
            throw Invalid("rarity", $"rarity must be one of: {string.Join(", ", Rarities)}.");
        return normalized;
    }

    private static string? ImageUrl(string? imageUrl)
    {
        string? trimmed = OptionalText(imageUrl, "imageUrl", MaxImageUrlLength);
        if (trimmed is not null
            && !(Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
            throw Invalid("imageUrl", "imageUrl must be an absolute http or https URL.");
        return trimmed;
    }

    private static ValidationException Invalid(string member, string message) =>
        new(new ValidationResult(message, [member]), null, null);
}
