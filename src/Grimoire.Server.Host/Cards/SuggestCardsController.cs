using Grimoire.Common.Cards;
using Grimoire.Server.Cards.SuggestCards;
using Microsoft.AspNetCore.Mvc;

namespace Grimoire.Server.Host.Cards;

[ApiController]
[Route("api/cards/autocomplete")]
[Tags("Cards")]
public class SuggestCardsController : ControllerBase
{
    private readonly ISuggestCardsAction _action;
    private readonly ILogger<SuggestCardsController> _logger;

    public SuggestCardsController(ISuggestCardsAction action, ILogger<SuggestCardsController> logger)
    {
        _action = action;
        _logger = logger;
    }

    /// <summary>Card names for what has been typed so far (<c>prefix</c>), best match first. <c>limit</c> 1–20, default 10.</summary>
    [HttpGet]
    [ProducesResponseType<CardSuggestions>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get([FromQuery] string? prefix, [FromQuery] int? limit, CancellationToken ct)
    {
        _logger.LogDebug("CALL SuggestCardsController -> ISuggestCardsAction.ExecuteAsync prefix={Prefix}", prefix);
        CardSuggestions suggestions = await _action.ExecuteAsync(prefix, limit, ct);
        _logger.LogDebug("CALL SuggestCardsController <- ISuggestCardsAction.ExecuteAsync items={Items}", suggestions.Items.Count);

        return Ok(suggestions);
    }
}
