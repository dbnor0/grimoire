using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Grimoire.Server.Database.MariaDb;

/// <summary>Stores a value as a JSON string column.</summary>
public class JsonColumnConverter<T> : ValueConverter<T, string>
{
    public JsonColumnConverter()
        : base(value => JsonColumn.Serialize(value), json => JsonColumn.Deserialize<T>(json))
    {
    }
}
