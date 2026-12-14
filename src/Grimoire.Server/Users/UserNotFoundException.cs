namespace Grimoire.Server.Users;

public class UserNotFoundException : Exception
{
    public UserNotFoundException(string userId)
        : base($"User '{userId}' does not exist.")
    {
        UserId = userId;
    }

    public string UserId { get; }
}
