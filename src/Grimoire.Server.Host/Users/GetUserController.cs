using Grimoire.Common.Users;
using Grimoire.Server.Host.Http;
using Grimoire.Server.Users.GetUser;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Users;

[ApiController]
[Route("api/users/{id}")]
[Tags("Users")]
public class GetUserController : ControllerBase
{
    private readonly IGetUserAction _action;
    private readonly ILogger<GetUserController> _logger;

    public GetUserController(IGetUserAction action, ILogger<GetUserController> logger)
    {
        _action = action;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType<User>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(string id, CancellationToken ct)
    {
        _logger.LogDebug("CALL GetUserController -> IGetUserAction.ExecuteAsync userId={UserId}", id);
        User user = await _action.ExecuteAsync(id, ct);
        _logger.LogDebug("CALL GetUserController <- IGetUserAction.ExecuteAsync userId={UserId}", id);

        Response.Headers.ETag = EntityTag.Format(user.Version);
        return Ok(user);
    }
}
