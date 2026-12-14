using System.ComponentModel.DataAnnotations;
using Grimoire.Common.Users;
using Grimoire.Server.Database.Users;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Users.GetUsers;

public class GetUsersAction : IGetUsersAction
{
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 100;

    private readonly IUserRepository _userRepository;
    private readonly ILogger<GetUsersAction> _logger;

    public GetUsersAction(IUserRepository userRepository, ILogger<GetUsersAction> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<UserPage> ExecuteAsync(int? pageSize, string? cursor, CancellationToken ct)
    {
        int size = pageSize ?? DefaultPageSize;
        if (size is < 1 or > MaxPageSize)
            throw new ValidationException(new ValidationResult($"pageSize must be between 1 and {MaxPageSize}.", ["pageSize"]), null, pageSize);

        // The cursor is the last id of the previous page: UUIDv7 ids sort by creation time.
        string? afterId = string.IsNullOrEmpty(cursor) ? null : cursor;

        // One extra row tells whether another page exists.
        _logger.LogDebug("CALL GetUsersAction -> IUserRepository.ListAsync after={AfterId} limit={Limit}", afterId, size + 1);
        List<User> users = await _userRepository.ListAsync(afterId, size + 1, ct);
        _logger.LogDebug("CALL GetUsersAction <- IUserRepository.ListAsync found={Found}", users.Count);

        bool hasMore = users.Count > size;
        if (hasMore)
            users.RemoveAt(users.Count - 1);

        return new UserPage
        {
            Items = users,
            NextCursor = hasMore ? users[^1].Id : null,
        };
    }
}
