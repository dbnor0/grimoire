using Grimoire.Common.Cards;

namespace Grimoire.Server.Cards.ImportCards;

/// <summary>Starts a card import in the background and returns immediately.</summary>
public interface IImportCardsAction
{
    /// <param name="limit">Stop after this many cards. Null imports everything.</param>
    Task<CardImportRun> ExecuteAsync(int? limit, CancellationToken ct);
}
