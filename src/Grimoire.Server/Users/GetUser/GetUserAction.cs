using Grimoire.Common.Users;
using Grimoire.Server.Database.Users;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Users.GetUser;

public class GetUserAction : IGetUserAction
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<GetUserAction> _logger;

    public GetUserAction(IUserRepository userRepository, ILogger<GetUserAction> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<User> ExecuteAsync(string id, CancellationToken ct)
    {
        _logger.LogDebug("CALL GetUserAction -> IUserRepository.GetByIdAsync userId={UserId}", id);
        User? user = await _userRepository.GetByIdAsync(id, ct);
        _logger.LogDebug("CALL GetUserAction <- IUserRepository.GetByIdAsync found={Found}", user is not null);

        return user ?? throw new UserNotFoundException(id);
    }
}
