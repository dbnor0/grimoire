using Grimoire.Common.Cards;
using Grimoire.Server.Database.Cards;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Cards.UpdateCard;

public class UpdateCardAction : IUpdateCardAction
{
    private readonly ICardRepository _cardRepository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<UpdateCardAction> _logger;

    public UpdateCardAction(ICardRepository cardRepository, TimeProvider timeProvider, ILogger<UpdateCardAction> logger)
    {
        _cardRepository = cardRepository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Card> ExecuteAsync(string id, Card card, string? ifMatch, CancellationToken ct)
    {
        Card updated = CardContentValidator.Validate(card);

        _logger.LogDebug("CALL UpdateCardAction -> ICardRepository.GetByIdAsync cardId={CardId}", id);
        Card? stored = await _cardRepository.GetByIdAsync(id, ct);
        _logger.LogDebug("CALL UpdateCardAction <- ICardRepository.GetByIdAsync found={Found}", stored is not null);
        if (stored is null)
            throw new CardNotFoundException(id);

        // Not writable through the API: kept from the stored card. OracleId stays so the import still
        // recognizes the card (and skips it as Manual) instead of inserting a second copy.
        updated.Id = stored.Id;
        updated.OracleId = stored.OracleId;
        updated.ScryfallId = stored.ScryfallId;
        updated.EdhrecRank = stored.EdhrecRank;
        updated.Faces = stored.Faces;
        updated.Source = CardSource.Manual;
        updated.ContentHash = CardContentHash.Compute(updated);

        DateTimeOffset now = _timeProvider.GetUtcNow();
        updated.CreatedAt = stored.CreatedAt;
        // Strictly increasing per card: it is also the ES external version.
        updated.UpdatedAt = Math.Max(now.ToUnixTimeMilliseconds(), stored.UpdatedAt + 1);
        updated.Version = Guid.CreateVersion7(now).ToString();

        // Without If-Match the check still runs against the version just read, so a write that
        // slips in between is never silently overwritten.
        string expectedVersion = ifMatch ?? stored.Version;

        _logger.LogDebug("CALL UpdateCardAction -> ICardRepository.UpdateAsync cardId={CardId} expectedVersion={ExpectedVersion}", id, expectedVersion);
        await _cardRepository.UpdateAsync(updated, expectedVersion, ct);
        _logger.LogDebug("CALL UpdateCardAction <- ICardRepository.UpdateAsync cardId={CardId} version={Version}", id, updated.Version);

        return updated;
    }
}
