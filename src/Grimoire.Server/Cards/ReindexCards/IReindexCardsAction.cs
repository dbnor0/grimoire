using Grimoire.Common.Cards;

namespace Grimoire.Server.Cards.ReindexCards;

public interface IReindexCardsAction
{
    /// <summary>Schedules a background rebuild of the cards index (<see cref="IReindexCardsChore"/>).</summary>
    /// <exception cref="CardReindexAlreadyRunningException">One is already running.</exception>
    Task<CardReindexRun> ExecuteAsync(CancellationToken ct);
}
