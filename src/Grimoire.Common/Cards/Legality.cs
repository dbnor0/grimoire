namespace Grimoire.Common.Cards;

/// <summary>A card's status in one format. Scryfall spells these legal, not_legal, banned, restricted.</summary>
public enum Legality
{
    Legal,
    NotLegal,
    Banned,
    Restricted,
}
