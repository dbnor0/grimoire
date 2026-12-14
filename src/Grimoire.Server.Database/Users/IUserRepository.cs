using Grimoire.Common.Users;

namespace Grimoire.Server.Database.Users;

public interface IUserRepository
{
    /// <summary>Inserts a user whose id, timestamps and version are already set.</summary>
    Task AddAsync(User user, CancellationToken ct);

    /// <returns>The user, or null when there is none with this id.</returns>
    Task<User?> GetByIdAsync(string id, CancellationToken ct);

    /// <returns>The id of the user with this name (case-insensitive, per the column collation), or null.</returns>
    Task<string?> FindIdByNameAsync(string name, CancellationToken ct);

    /// <summary>Keyset pagination: users with an id greater than <paramref name="afterId"/>, in id order.</summary>
    Task<List<User>> ListAsync(string? afterId, int limit, CancellationToken ct);
}
