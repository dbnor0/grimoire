using Grimoire.Common.Cards;
using Grimoire.Server.Database.Cards;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Cards.GetCard;

public class GetCardAction : IGetCardAction
{
    private readonly ICardRepository _cardRepository;
    private readonly ILogger<GetCardAction> _logger;

    public GetCardAction(ICardRepository cardRepository, ILogger<GetCardAction> logger)
    {
        _cardRepository = cardRepository;
        _logger = logger;
    }

    public async Task<Card> ExecuteAsync(string id, CancellationToken ct)
    {
        _logger.LogDebug("CALL GetCardAction -> ICardRepository.GetByIdAsync cardId={CardId}", id);
        Card? card = await _cardRepository.GetByIdAsync(id, ct);
        _logger.LogDebug("CALL GetCardAction <- ICardRepository.GetByIdAsync found={Found}", card is not null);

        return card ?? throw new CardNotFoundException(id);
    }
}
