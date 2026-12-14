using Grimoire.Server.Users.CreateUser;
using Grimoire.Server.Users.GetUser;
using Grimoire.Server.Users.GetUsers;

namespace Grimoire.Server.Host.Configuration;

public static class UsersExtensions
{
    /// <summary>User actions, registered explicitly (scoped).</summary>
    public static IServiceCollection AddUsers(this IServiceCollection services)
    {
        services.AddScoped<ICreateUserAction, CreateUserAction>();
        services.AddScoped<IGetUserAction, GetUserAction>();
        services.AddScoped<IGetUsersAction, GetUsersAction>();
        return services;
    }
}
