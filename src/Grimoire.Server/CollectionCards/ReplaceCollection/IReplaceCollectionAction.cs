using Grimoire.Common.CollectionCards;

namespace Grimoire.Server.CollectionCards.ReplaceCollection;

public interface IReplaceCollectionAction
{
    /// <summary>
    /// Makes the user's collection exactly <paramref name="entries"/> (complete replace, upsert by card, finish and condition).
    /// Only <c>CardId</c>, <c>Finish</c>, <c>Condition</c>, <c>Quantity</c> and <c>Notes</c> are read from each entry.
    /// </summary>
    /// <param name="ifMatch">The collection version the client last saw, or null to replace unconditionally.</param>
    Task<CollectionChanges> ExecuteAsync(string userId, IReadOnlyList<CollectionCard>? entries, string? ifMatch, CancellationToken ct);
}
