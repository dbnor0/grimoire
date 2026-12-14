namespace Grimoire.Server.Users;

public class DuplicateUserNameException : Exception
{
    public DuplicateUserNameException(string name, string existingUserId)
        : base($"A user named '{name}' already exists.")
    {
        ExistingUserId = existingUserId;
    }

    public string ExistingUserId { get; }
}
