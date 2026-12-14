using Grimoire.Common.Cards;

namespace Grimoire.Common.CollectionCards;

/// <summary>A card the user owns (from the search index) with the user's entries for it (from MariaDB).</summary>
public class OwnedCard
{
    public Card Card { get; set; } = null!;

    /// <summary>One per finish and condition the user has the card in.</summary>
    public List<CollectionCard> Entries { get; set; } = [];
}
