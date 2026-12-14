namespace Grimoire.Common.Users;

/// <summary>One page of users in id order (UUIDv7, so oldest first).</summary>
public class UserPage
{
    public List<User> Items { get; set; } = [];

    /// <summary>Pass as <c>cursor</c> to get the next page. Null on the last page.</summary>
    public string? NextCursor { get; set; }
}
