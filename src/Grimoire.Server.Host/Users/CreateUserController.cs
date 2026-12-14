using Grimoire.Common.Users;
using Grimoire.Server.Host.Http;
using Grimoire.Server.Users.CreateUser;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Users;

[ApiController]
[Route("api/users")]
[Tags("Users")]
public class CreateUserController : ControllerBase
{
    private readonly ICreateUserAction _action;
    private readonly ILogger<CreateUserController> _logger;

    public CreateUserController(ICreateUserAction action, ILogger<CreateUserController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>Creates a user. Body: <c>{ "name": "..." }</c>; any other fields are ignored.</summary>
    [HttpPost]
    [ProducesResponseType<User>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Post([FromBody] User user, CancellationToken ct)
    {
        _logger.LogDebug("CALL CreateUserController -> ICreateUserAction.ExecuteAsync");
        User created = await _action.ExecuteAsync(user, ct);
        _logger.LogDebug("CALL CreateUserController <- ICreateUserAction.ExecuteAsync userId={UserId}", created.Id);

        Response.Headers.ETag = EntityTag.Format(created.Version);
        return Created($"/api/users/{created.Id}", created);
    }
}
