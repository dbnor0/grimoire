namespace Grimoire.Common.CollectionCards;

/// <summary>One page of a user's collection in id order (UUIDv7, so oldest first).</summary>
public class CollectionCardPage
{
    public List<CollectionCard> Items { get; set; } = [];

    /// <summary>Pass as <c>cursor</c> to get the next page. Null on the last page.</summary>
    public string? NextCursor { get; set; }

    /// <summary>The whole collection's <see cref="CollectionVersion"/> (not just this page's); the ETag for If-Match on PUT.</summary>
    public string Version { get; set; } = null!;
}
