using System.Text.Json;
using System.Text.Json.Serialization;

namespace Grimoire.Server.Database.MariaDb;

/// <summary>The serializer settings for every JSON column (lists, legalities, faces).</summary>
public static class JsonColumn
{
    public static readonly JsonSerializerOptions Options = CreateOptions();

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    public static T Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, Options) ?? throw new JsonException($"Column held null JSON for {typeof(T).Name}.");

    private static JsonSerializerOptions CreateOptions()
    {
        JsonSerializerOptions options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        // Enums as Scryfall spells them: not_legal, banned, ...
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }
}
