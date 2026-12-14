namespace Grimoire.Server.Host.Http;

/// <summary>ETag / If-Match values: resource versions are sent quoted, <c>"version"</c>.</summary>
public static class EntityTag
{
    public static string Format(string version) => $"\"{version}\"";

    /// <summary><c>"v"</c> or <c>W/"v"</c> → <c>v</c>; absent, blank or <c>*</c> → null (no check).</summary>
    public static string? ParseIfMatch(string? header)
    {
        if (string.IsNullOrWhiteSpace(header))
            return null;

        string value = header.Trim();
        if (value == "*")
            return null;
        if (value.StartsWith("W/", StringComparison.Ordinal))
            value = value[2..];
        return value.Trim('"');
    }
}
