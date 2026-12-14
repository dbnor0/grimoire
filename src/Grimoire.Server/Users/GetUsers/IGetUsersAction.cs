using Grimoire.Common.Users;

namespace Grimoire.Server.Users.GetUsers;

public interface IGetUsersAction
{
    /// <param name="pageSize">1–100; null means 50.</param>
    /// <param name="cursor">The previous page's <see cref="UserPage.NextCursor"/>; null for the first page.</param>
    Task<UserPage> ExecuteAsync(int? pageSize, string? cursor, CancellationToken ct);
}
