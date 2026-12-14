using Grimoire.Common.Users;
using Grimoire.Server.Users.GetUsers;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Users;

[ApiController]
[Route("api/users")]
[Tags("Users")]
public class GetUsersController : ControllerBase
{
    private readonly IGetUsersAction _action;
    private readonly ILogger<GetUsersController> _logger;

    public GetUsersController(IGetUsersAction action, ILogger<GetUsersController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>Users in creation order, keyset-paginated: pass <c>nextCursor</c> back as <c>cursor</c>.</summary>
    [HttpGet]
    [ProducesResponseType<UserPage>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Get([FromQuery] int? pageSize, [FromQuery] string? cursor, CancellationToken ct)
    {
        _logger.LogDebug("CALL GetUsersController -> IGetUsersAction.ExecuteAsync pageSize={PageSize} cursor={Cursor}", pageSize, cursor);
        UserPage page = await _action.ExecuteAsync(pageSize, cursor, ct);
        _logger.LogDebug("CALL GetUsersController <- IGetUsersAction.ExecuteAsync items={Items}", page.Items.Count);

        return Ok(page);
    }
}
