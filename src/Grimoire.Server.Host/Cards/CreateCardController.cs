using Grimoire.Common.Cards;
using Grimoire.Server.Cards.CreateCard;
using Grimoire.Server.Host.Http;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Cards;

[ApiController]
[Route("api/cards")]
[Tags("Cards")]
public class CreateCardController : ControllerBase
{
    private readonly ICreateCardAction _action;
    private readonly ILogger<CreateCardController> _logger;

    public CreateCardController(ICreateCardAction action, ILogger<CreateCardController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>
    /// Creates a Manual card (the import never touches it). Required: <c>name</c>, <c>typeLine</c>.
    /// The card reaches Elasticsearch through the outbox, usually within a second.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<Card>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Post([FromBody] Card card, CancellationToken ct)
    {
        _logger.LogDebug("CALL CreateCardController -> ICreateCardAction.ExecuteAsync");
        Card created = await _action.ExecuteAsync(card, ct);
        _logger.LogDebug("CALL CreateCardController <- ICreateCardAction.ExecuteAsync cardId={CardId}", created.Id);

        Response.Headers.ETag = EntityTag.Format(created.Version);
        return Created($"/api/cards/{created.Id}", created);
    }
}
