using Grimoire.Common.Users;

namespace Grimoire.Server.Users.GetUser;

public interface IGetUserAction
{
    /// <exception cref="UserNotFoundException">No user has this id.</exception>
    Task<User> ExecuteAsync(string id, CancellationToken ct);
}
