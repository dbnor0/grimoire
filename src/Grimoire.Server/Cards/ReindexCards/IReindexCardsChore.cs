using Grimoire.Common.Cards;

namespace Grimoire.Server.Cards.ReindexCards;

public interface IReindexCardsChore
{
    /// <summary>
    /// Rebuilds the cards index from MariaDB next to the live one, switches the alias atomically, replays the outbox
    /// events since the start and deletes older indices (keeping one for rollback). Logs <c>REINDEX</c> lines.
    /// </summary>
    Task<CardReindexStats> ExecuteAsync(CardReindexRun run, CancellationToken ct);
}
