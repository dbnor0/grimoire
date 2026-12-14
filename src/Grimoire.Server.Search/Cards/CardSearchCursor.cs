using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Grimoire.Server.Search.Cards;

/// <summary>
/// The opaque paging cursor: base64url-encoded JSON <c>{ "sort": "mv", "after": [...] }</c> holding the sort it was made
/// for and the last hit's sort values (for <c>search_after</c>). The sort name stops a cursor from being reused with another sort.
/// </summary>
public static class CardSearchCursor
{
    public static string Encode(string sort, JsonArray sortValues)
    {
        JsonObject cursor = new JsonObject { ["sort"] = sort, ["after"] = sortValues.DeepClone() };
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(cursor.ToJsonString()))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <returns>The <c>search_after</c> values.</returns>
    /// <exception cref="ValidationException">Not a cursor this search produced (wrong shape or another sort).</exception>
    public static JsonArray Decode(string cursor, string sort, int expectedValues)
    {
        try
        {
            string base64 = cursor.Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');
            JsonNode? node = JsonNode.Parse(Convert.FromBase64String(base64));
            if (node is JsonObject decoded
                && decoded["sort"] is JsonValue sortValue && sortValue.TryGetValue(out string? decodedSort) && decodedSort == sort
                && decoded["after"] is JsonArray after && after.Count == expectedValues && after.All(v => v is JsonValue))
                return (JsonArray)after.DeepClone();
        }
        catch (Exception exception) when (exception is FormatException or JsonException or InvalidOperationException)
        {
        }

        throw new ValidationException(new ValidationResult("cursor is not valid for this search (it must come from nextCursor with the same sort).", ["cursor"]), null, null);
    }
}
