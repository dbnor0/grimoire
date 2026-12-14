using Grimoire.Common.Cards;
using Grimoire.Server.Database.Cards;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Cards.DeleteCard;

public class DeleteCardAction : IDeleteCardAction
{
    private readonly ICardRepository _cardRepository;
    private readonly ILogger<DeleteCardAction> _logger;

    public DeleteCardAction(ICardRepository cardRepository, ILogger<DeleteCardAction> logger)
    {
        _cardRepository = cardRepository;
        _logger = logger;
    }

    public async Task ExecuteAsync(string id, string? ifMatch, CancellationToken ct)
    {
        _logger.LogDebug("CALL DeleteCardAction -> ICardRepository.GetByIdAsync cardId={CardId}", id);
        Card? stored = await _cardRepository.GetByIdAsync(id, ct);
        _logger.LogDebug("CALL DeleteCardAction <- ICardRepository.GetByIdAsync found={Found}", stored is not null);
        if (stored is null)
            throw new CardNotFoundException(id);

        if (stored.Source == CardSource.Scryfall)
            throw new ImportedCardDeletionException(id);

        // Without If-Match the check still runs against the version just read (see UpdateCardAction).
        string expectedVersion = ifMatch ?? stored.Version;

        _logger.LogDebug("CALL DeleteCardAction -> ICardRepository.DeleteAsync cardId={CardId} expectedVersion={ExpectedVersion}", id, expectedVersion);
        await _cardRepository.DeleteAsync(id, expectedVersion, ct);
        _logger.LogDebug("CALL DeleteCardAction <- ICardRepository.DeleteAsync cardId={CardId}", id);
    }
}
