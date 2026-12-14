using Grimoire.Common.CollectionCards;

namespace Grimoire.Server.CollectionCards.GetCollection;

public interface IGetCollectionAction
{
    /// <param name="pageSize">1–100; null means 50.</param>
    /// <param name="cursor">The previous page's <see cref="CollectionCardPage.NextCursor"/>; null for the first page.</param>
    Task<CollectionCardPage> ExecuteAsync(string userId, int? pageSize, string? cursor, CancellationToken ct);
}
