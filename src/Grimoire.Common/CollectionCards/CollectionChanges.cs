namespace Grimoire.Common.CollectionCards;

/// <summary>What a complete replace of a user's collection did.</summary>
public class CollectionChanges
{
    public int Inserted { get; set; }
    public int Updated { get; set; }
    public int Deleted { get; set; }
    public int Unchanged { get; set; }

    /// <summary>The collection's version after the replace (see <see cref="CollectionVersion"/>); the new ETag.</summary>
    public string Version { get; set; } = null!;
}
