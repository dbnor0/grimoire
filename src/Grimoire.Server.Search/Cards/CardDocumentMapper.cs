using System.Globalization;
using Grimoire.Common.Cards;

namespace Grimoire.Server.Search.Cards;

public static class CardDocumentMapper
{
    public static CardDocument ToDocument(Card card, DateTimeOffset indexedAt)
    {
        ParsedTypeLine types = TypeLineParser.Parse(card.TypeLine);

        return new CardDocument
        {
            Id = card.Id,
            OracleId = card.OracleId,
            Source = card.Source.ToString(),
            Name = card.Name,
            NameSuggest = card.Name,
            ManaCost = card.ManaCost,
            ManaValue = (double)card.ManaValue,
            TypeLine = card.TypeLine,
            Supertypes = types.Supertypes,
            Types = types.Types,
            Subtypes = types.Subtypes,
            OracleText = card.OracleText,
            Power = card.Power,
            Toughness = card.Toughness,
            Loyalty = card.Loyalty,
            PowerValue = ParseNumber(card.Power),
            ToughnessValue = ParseNumber(card.Toughness),
            Colors = card.Colors,
            ColorIdentity = card.ColorIdentity,
            ColorCount = card.Colors.Count,
            Keywords = card.Keywords,
            LegalIn = FormatsWith(card, Legality.Legal),
            BannedIn = FormatsWith(card, Legality.Banned),
            RestrictedIn = FormatsWith(card, Legality.Restricted),
            Rarity = card.Rarity,
            SetCode = card.SetCode,
            ReleasedAt = card.ReleasedAt,
            PriceUsd = card.PriceUsd,
            EdhrecRank = card.EdhrecRank,
            ImageUrl = card.ImageUrl,
            Faces = card.Faces,
            UpdatedAt = card.UpdatedAt,
            Version = card.Version,
            IndexedAt = indexedAt,
        };
    }

    /// <summary>
    /// Back to a <see cref="Card"/> for search results. Not stored in ES: <c>CreatedAt</c>, <c>ContentHash</c>, <c>ScryfallId</c>;
    /// legalities come back without NotLegal formats.
    /// </summary>
    public static Card ToCard(CardDocument document)
    {
        Dictionary<string, Legality> legalities = [];
        foreach (string format in document.LegalIn)
            legalities[format] = Legality.Legal;
        foreach (string format in document.RestrictedIn)
            legalities[format] = Legality.Restricted;
        foreach (string format in document.BannedIn)
            legalities[format] = Legality.Banned;

        return new Card
        {
            Id = document.Id,
            OracleId = document.OracleId,
            Source = Enum.Parse<CardSource>(document.Source),
            Name = document.Name,
            ManaCost = document.ManaCost,
            ManaValue = (decimal)document.ManaValue,
            TypeLine = document.TypeLine,
            OracleText = document.OracleText,
            Power = document.Power,
            Toughness = document.Toughness,
            Loyalty = document.Loyalty,
            Colors = document.Colors,
            ColorIdentity = document.ColorIdentity,
            Keywords = document.Keywords,
            Legalities = legalities.OrderBy(kv => kv.Key, StringComparer.Ordinal).ToDictionary(),
            Rarity = document.Rarity,
            SetCode = document.SetCode,
            ReleasedAt = document.ReleasedAt,
            PriceUsd = document.PriceUsd,
            EdhrecRank = document.EdhrecRank,
            ImageUrl = document.ImageUrl,
            Faces = document.Faces,
            UpdatedAt = document.UpdatedAt,
            Version = document.Version,
        };
    }

    /// <summary>"3" → 3, "*" or "1+*" → null. The raw string is kept in its own field.</summary>
    private static double? ParseNumber(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : null;

    private static List<string> FormatsWith(Card card, Legality legality) =>
        card.Legalities.Where(kv => kv.Value == legality).Select(kv => kv.Key).ToList();
}
