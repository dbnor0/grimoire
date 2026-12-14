using System.Security.Cryptography;
using System.Text.Json;

namespace Grimoire.Common.Cards;

/// <summary>
/// SHA-256 of a card's content. Computed before ids, timestamps and versions are assigned, so only content counts.
/// The import compares it to skip unchanged cards.
/// </summary>
public static class CardContentHash
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Compute(Card card)
    {
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(card, Options);
        return Convert.ToHexStringLower(SHA256.HashData(json));
    }
}
