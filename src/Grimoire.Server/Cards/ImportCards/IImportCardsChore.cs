using Grimoire.Common.Cards;

namespace Grimoire.Server.Cards.ImportCards;

/// <summary>The heavy part of the card import. Runs in the background (a Quartz job), never in a request.</summary>
public interface IImportCardsChore
{
    Task<CardImportStats> ExecuteAsync(CardImportRun run, CancellationToken ct);
}
