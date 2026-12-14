using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Grimoire.Server.Database.MariaDb;

/// <summary>
/// Lets change tracking see edits inside a JSON column (e.g. a list item added in place)
/// by comparing serialized forms instead of references.
/// </summary>
public class JsonColumnComparer<T> : ValueComparer<T>
{
    public JsonColumnComparer()
        : base(
            (left, right) => JsonColumn.Serialize(left) == JsonColumn.Serialize(right),
            value => JsonColumn.Serialize(value).GetHashCode(),
            value => JsonColumn.Deserialize<T>(JsonColumn.Serialize(value)))
    {
    }
}
