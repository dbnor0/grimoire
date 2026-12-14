namespace Grimoire.Common.Cards;

/// <summary>Where a card's current data comes from. The import only touches <see cref="Scryfall"/> cards.</summary>
public enum CardSource
{
    /// <summary>Imported from the Scryfall bulk file; the next import may update it.</summary>
    Scryfall,

    /// <summary>Created or edited through the API; the import leaves it alone.</summary>
    Manual,
}
