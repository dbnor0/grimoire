using System.ComponentModel.DataAnnotations;
using Grimoire.Common.CollectionCards;
using Grimoire.Common.Users;
using Grimoire.Server.Database.Cards;
using Grimoire.Server.Database.CollectionCards;
using Grimoire.Server.Database.Users;
using Grimoire.Server.Users;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.CollectionCards.ReplaceCollection;

public class ReplaceCollectionAction : IReplaceCollectionAction
{
    private const int MaxEntries = 10_000;
    private const int MaxQuantity = 9999;
    private const int MaxNotesLength = 500;
    private const int MaxUnknownIdsReported = 50;

    private readonly IUserRepository _userRepository;
    private readonly ICardRepository _cardRepository;
    private readonly ICollectionCardRepository _collectionCardRepository;
    private readonly ILogger<ReplaceCollectionAction> _logger;

    public ReplaceCollectionAction(
        IUserRepository userRepository,
        ICardRepository cardRepository,
        ICollectionCardRepository collectionCardRepository,
        ILogger<ReplaceCollectionAction> logger)
    {
        _userRepository = userRepository;
        _cardRepository = cardRepository;
        _collectionCardRepository = collectionCardRepository;
        _logger = logger;
    }

    public async Task<CollectionChanges> ExecuteAsync(string userId, IReadOnlyList<CollectionCard>? entries, string? ifMatch, CancellationToken ct)
    {
        if (entries is null)
            throw Invalid("entries", "The body must be a JSON array of collection entries.");
        if (entries.Count > MaxEntries)
            throw Invalid("entries", $"A collection can have at most {MaxEntries} entries.");

        HashSet<(string CardId, Finish Finish, Condition Condition)> keys = [];
        for (int i = 0; i < entries.Count; i++)
        {
            CollectionCard entry = entries[i];
            if (string.IsNullOrWhiteSpace(entry.CardId))
                throw Invalid($"[{i}].cardId", "cardId is required.");
            if (!Enum.IsDefined(entry.Finish))
                throw Invalid($"[{i}].finish", "finish must be Nonfoil, Foil or Etched.");
            if (!Enum.IsDefined(entry.Condition))
                throw Invalid($"[{i}].condition", "condition must be NearMint, LightlyPlayed, ModeratelyPlayed, HeavilyPlayed or Damaged.");
            if (entry.Quantity is < 1 or > MaxQuantity)
                throw Invalid($"[{i}].quantity", $"quantity must be between 1 and {MaxQuantity}.");
            if (entry.Notes is { Length: > MaxNotesLength })
                throw Invalid($"[{i}].notes", $"notes must be at most {MaxNotesLength} characters.");
            if (!keys.Add((entry.CardId, entry.Finish, entry.Condition)))
                throw Invalid($"[{i}]", "Each (cardId, finish, condition) may appear only once.");

            // Blank notes and no notes are the same thing; this keeps "unchanged" detection honest.
            entry.Notes = string.IsNullOrWhiteSpace(entry.Notes) ? null : entry.Notes;
        }

        _logger.LogDebug("CALL ReplaceCollectionAction -> IUserRepository.GetByIdAsync userId={UserId}", userId);
        User? user = await _userRepository.GetByIdAsync(userId, ct);
        _logger.LogDebug("CALL ReplaceCollectionAction <- IUserRepository.GetByIdAsync found={Found}", user is not null);
        if (user is null)
            throw new UserNotFoundException(userId);

        List<string> cardIds = keys.Select(k => k.CardId).Distinct().ToList();
        _logger.LogDebug("CALL ReplaceCollectionAction -> ICardRepository.FindExistingIdsAsync cards={Cards}", cardIds.Count);
        HashSet<string> existing = await _cardRepository.FindExistingIdsAsync(cardIds, ct);
        _logger.LogDebug("CALL ReplaceCollectionAction <- ICardRepository.FindExistingIdsAsync found={Found}", existing.Count);

        List<string> unknown = cardIds.Where(id => !existing.Contains(id)).Take(MaxUnknownIdsReported).ToList();
        if (unknown.Count > 0)
            throw new UnknownCardsException(unknown);

        _logger.LogDebug("CALL ReplaceCollectionAction -> ICollectionCardRepository.ReplaceAsync userId={UserId} entries={Entries} ifMatch={IfMatch}",
            userId, entries.Count, ifMatch);
        CollectionChanges changes = await _collectionCardRepository.ReplaceAsync(userId, entries, ifMatch, ct);
        _logger.LogDebug("CALL ReplaceCollectionAction <- ICollectionCardRepository.ReplaceAsync version={Version}", changes.Version);

        return changes;
    }

    private static ValidationException Invalid(string member, string message) =>
        new(new ValidationResult(message, [member]), null, null);
}
