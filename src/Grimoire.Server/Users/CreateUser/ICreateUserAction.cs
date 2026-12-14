using Grimoire.Common.Users;

namespace Grimoire.Server.Users.CreateUser;

public interface ICreateUserAction
{
    /// <summary>Creates a user. Only <see cref="User.Name"/> is read from <paramref name="user"/>; the rest is assigned.</summary>
    Task<User> ExecuteAsync(User user, CancellationToken ct);
}
