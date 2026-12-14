using System.ComponentModel.DataAnnotations;
using Grimoire.Common.CollectionCards;
using Grimoire.Common.Users;
using Grimoire.Server.Database.CollectionCards;
using Grimoire.Server.Database.Users;
using Grimoire.Server.Users;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.CollectionCards.GetCollection;

public class GetCollectionAction : IGetCollectionAction
{
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 100;

    private readonly IUserRepository _userRepository;
    private readonly ICollectionCardRepository _collectionCardRepository;
    private readonly ILogger<GetCollectionAction> _logger;

    public GetCollectionAction(IUserRepository userRepository, ICollectionCardRepository collectionCardRepository, ILogger<GetCollectionAction> logger)
    {
        _userRepository = userRepository;
        _collectionCardRepository = collectionCardRepository;
        _logger = logger;
    }

    public async Task<CollectionCardPage> ExecuteAsync(string userId, int? pageSize, string? cursor, CancellationToken ct)
    {
        int size = pageSize ?? DefaultPageSize;
        if (size is < 1 or > MaxPageSize)
            throw new ValidationException(new ValidationResult($"pageSize must be between 1 and {MaxPageSize}.", ["pageSize"]), null, pageSize);

        _logger.LogDebug("CALL GetCollectionAction -> IUserRepository.GetByIdAsync userId={UserId}", userId);
        User? user = await _userRepository.GetByIdAsync(userId, ct);
        _logger.LogDebug("CALL GetCollectionAction <- IUserRepository.GetByIdAsync found={Found}", user is not null);
        if (user is null)
            throw new UserNotFoundException(userId);

        // The cursor is the last id of the previous page: UUIDv7 ids sort by creation time.
        string? afterId = string.IsNullOrEmpty(cursor) ? null : cursor;

        // One extra row tells whether another page exists.
        _logger.LogDebug("CALL GetCollectionAction -> ICollectionCardRepository.ListAsync after={AfterId} limit={Limit}", afterId, size + 1);
        List<CollectionCard> entries = await _collectionCardRepository.ListAsync(userId, afterId, size + 1, ct);
        _logger.LogDebug("CALL GetCollectionAction <- ICollectionCardRepository.ListAsync found={Found}", entries.Count);

        _logger.LogDebug("CALL GetCollectionAction -> ICollectionCardRepository.GetVersionAsync userId={UserId}", userId);
        string version = await _collectionCardRepository.GetVersionAsync(userId, ct);
        _logger.LogDebug("CALL GetCollectionAction <- ICollectionCardRepository.GetVersionAsync version={Version}", version);

        bool hasMore = entries.Count > size;
        if (hasMore)
            entries.RemoveAt(entries.Count - 1);

        return new CollectionCardPage
        {
            Items = entries,
            NextCursor = hasMore ? entries[^1].Id : null,
            Version = version,
        };
    }
}
