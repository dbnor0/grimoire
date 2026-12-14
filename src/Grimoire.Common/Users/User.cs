namespace Grimoire.Common.Users;

/// <summary>A collection owner. No authentication: callers identify themselves with <c>X-User-Id</c>.</summary>
public class User
{
    /// <summary>UUIDv7 string.</summary>
    public string Id { get; set; } = null!;

    /// <summary>Unique display name.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Unix milliseconds.</summary>
    public long CreatedAt { get; set; }

    /// <summary>Unix milliseconds.</summary>
    public long UpdatedAt { get; set; }

    /// <summary>Opaque concurrency token (a new UUIDv7 on every write). Exposed as the ETag.</summary>
    public string Version { get; set; } = null!;
}
