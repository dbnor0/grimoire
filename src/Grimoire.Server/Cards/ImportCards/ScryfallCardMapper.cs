using System.Globalization;
using Grimoire.Common.Cards;
using Grimoire.Common.Cards.Scryfall;

namespace Grimoire.Server.Cards.ImportCards;

/// <summary>Turns a Scryfall card into a <see cref="Card"/> with its content fields and <see cref="Card.ContentHash"/> set.</summary>
public static class ScryfallCardMapper
{
    /// <summary>Layouts that are not real cards.</summary>
    public static readonly IReadOnlySet<string> SkippedLayouts =
        new HashSet<string> { "token", "double_faced_token", "emblem", "art_series" };

    /// <summary>Returns null when the card has no oracle id or no name.</summary>
    public static Card? Map(ScryfallCard source)
    {
        List<ScryfallCardFace> faces = source.CardFaces ?? [];

        // reversible_card has no top-level oracle_id.
        string? oracleId = source.OracleId ?? faces.FirstOrDefault()?.OracleId;
        if (oracleId is null || source.Name is null)
            return null;

        Card card = new Card
        {
            OracleId = oracleId,
            ScryfallId = source.Id,
            Name = source.Name,
            // Multi-face cards keep these on their faces; combine them.
            ManaCost = source.ManaCost ?? JoinFaces(faces.Select(f => f.ManaCost), " // "),
            ManaValue = source.Cmc ?? 0,
            TypeLine = source.TypeLine ?? JoinFaces(faces.Select(f => f.TypeLine), " // ") ?? "",
            OracleText = source.OracleText ?? JoinFaces(faces.Select(f => f.OracleText), "\n//\n"),
            Power = source.Power ?? faces.Select(f => f.Power).FirstOrDefault(p => p is not null),
            Toughness = source.Toughness ?? faces.Select(f => f.Toughness).FirstOrDefault(t => t is not null),
            Loyalty = source.Loyalty ?? faces.Select(f => f.Loyalty).FirstOrDefault(l => l is not null),
            Colors = source.Colors ?? faces.SelectMany(f => f.Colors ?? []).Distinct().Order().ToList(),
            ColorIdentity = source.ColorIdentity ?? [],
            Keywords = source.Keywords ?? [],
            Legalities = MapLegalities(source.Legalities),
            Rarity = source.Rarity ?? "",
            SetCode = source.Set ?? "",
            ReleasedAt = source.ReleasedAt,
            PriceUsd = ParsePrice(source.Prices?.Usd),
            ImageUrl = source.ImageUris?.Normal ?? faces.FirstOrDefault()?.ImageUris?.Normal,
            EdhrecRank = source.EdhrecRank,
            Faces = faces.Select(MapFace).ToList(),
        };

        card.ContentHash = CardContentHash.Compute(card);
        return card;
    }

    private static CardFace MapFace(ScryfallCardFace face) => new()
    {
        Name = face.Name ?? "",
        ManaCost = face.ManaCost,
        TypeLine = face.TypeLine,
        OracleText = face.OracleText,
        Power = face.Power,
        Toughness = face.Toughness,
        Loyalty = face.Loyalty,
        Colors = face.Colors ?? [],
        ImageUrl = face.ImageUris?.Normal,
    };

    private static string? JoinFaces(IEnumerable<string?> values, string separator)
    {
        List<string?> present = values.Where(v => !string.IsNullOrEmpty(v)).ToList();
        return present.Count == 0 ? null : string.Join(separator, present);
    }

    /// <summary>Sorted by format so the hash doesn't depend on the file's key order.</summary>
    private static Dictionary<string, Legality> MapLegalities(Dictionary<string, string>? legalities)
    {
        Dictionary<string, Legality> result = new Dictionary<string, Legality>();
        foreach ((string format, string status) in (legalities ?? []).OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            Legality? legality = status switch
            {
                "legal" => Legality.Legal,
                "not_legal" => Legality.NotLegal,
                "banned" => Legality.Banned,
                "restricted" => Legality.Restricted,
                _ => null,
            };
            if (legality is not null)
                result[format] = legality.Value;
        }

        return result;
    }

    private static decimal? ParsePrice(string? usd) =>
        decimal.TryParse(usd, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price) ? price : null;
}
