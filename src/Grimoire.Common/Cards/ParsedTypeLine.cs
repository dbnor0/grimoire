namespace Grimoire.Common.Cards;

public class ParsedTypeLine
{
    /// <summary>Basic, Legendary, Ongoing, Snow, World.</summary>
    public List<string> Supertypes { get; set; } = [];

    /// <summary>Creature, Instant, Artifact, ...</summary>
    public List<string> Types { get; set; } = [];

    /// <summary>Elf, Druid, Equipment, ...</summary>
    public List<string> Subtypes { get; set; } = [];
}
