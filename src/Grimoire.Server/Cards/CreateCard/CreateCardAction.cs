using Grimoire.Common.Cards;
using Grimoire.Server.Database.Cards;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Cards.CreateCard;

public class CreateCardAction : ICreateCardAction
{
    private readonly ICardRepository _cardRepository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CreateCardAction> _logger;

    public CreateCardAction(ICardRepository cardRepository, TimeProvider timeProvider, ILogger<CreateCardAction> logger)
    {
        _cardRepository = cardRepository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Card> ExecuteAsync(Card card, CancellationToken ct)
    {
        Card created = CardContentValidator.Validate(card);
        created.Source = CardSource.Manual;

        // Content only: hashed before the id, timestamps and version exist (same as the import).
        created.ContentHash = CardContentHash.Compute(created);

        DateTimeOffset now = _timeProvider.GetUtcNow();
        long nowMs = now.ToUnixTimeMilliseconds();
        created.Id = Guid.CreateVersion7(now).ToString();
        created.CreatedAt = nowMs;
        created.UpdatedAt = nowMs;
        created.Version = Guid.CreateVersion7(now).ToString();

        _logger.LogDebug("CALL CreateCardAction -> ICardRepository.AddAsync cardId={CardId}", created.Id);
        await _cardRepository.AddAsync(created, ct);
        _logger.LogDebug("CALL CreateCardAction <- ICardRepository.AddAsync cardId={CardId}", created.Id);

        return created;
    }
}
