using System.ComponentModel.DataAnnotations;
using Grimoire.Common.Users;
using Grimoire.Server.Database.Users;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Users.CreateUser;

public class CreateUserAction : ICreateUserAction
{
    private const int MaxNameLength = 100;

    private readonly IUserRepository _userRepository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CreateUserAction> _logger;

    public CreateUserAction(IUserRepository userRepository, TimeProvider timeProvider, ILogger<CreateUserAction> logger)
    {
        _userRepository = userRepository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<User> ExecuteAsync(User user, CancellationToken ct)
    {
        string name = user.Name?.Trim() ?? "";
        if (name.Length == 0)
            throw new ValidationException(new ValidationResult("name is required.", ["name"]), null, user.Name);
        if (name.Length > MaxNameLength)
            throw new ValidationException(new ValidationResult($"name must be at most {MaxNameLength} characters.", ["name"]), null, user.Name);

        // Friendly 409 with the existing id. Two racing requests still collide on the unique index (1062 → 409).
        _logger.LogDebug("CALL CreateUserAction -> IUserRepository.FindIdByNameAsync");
        string? existingId = await _userRepository.FindIdByNameAsync(name, ct);
        _logger.LogDebug("CALL CreateUserAction <- IUserRepository.FindIdByNameAsync found={Found}", existingId is not null);
        if (existingId is not null)
            throw new DuplicateUserNameException(name, existingId);

        DateTimeOffset now = _timeProvider.GetUtcNow();
        long nowMs = now.ToUnixTimeMilliseconds();
        User created = new User
        {
            Id = Guid.CreateVersion7(now).ToString(),
            Name = name,
            CreatedAt = nowMs,
            UpdatedAt = nowMs,
            Version = Guid.CreateVersion7(now).ToString(),
        };

        _logger.LogDebug("CALL CreateUserAction -> IUserRepository.AddAsync userId={UserId}", created.Id);
        await _userRepository.AddAsync(created, ct);
        _logger.LogDebug("CALL CreateUserAction <- IUserRepository.AddAsync userId={UserId}", created.Id);

        return created;
    }
}
