namespace Grimoire.Common.Cards;

/// <summary>
/// Splits a type line such as <c>Legendary Creature — Elf Druid</c> (faces joined with <c> // </c>)
/// into supertypes, types and subtypes. Values from all faces are combined without duplicates.
/// Scryfall separates types and subtypes with an em dash; a spaced hyphen (<c>Creature - Elf</c>, as people
/// type it) is accepted too. Imported type lines never contain one.
/// </summary>
public static class TypeLineParser
{
    private static readonly HashSet<string> KnownSupertypes = ["Basic", "Legendary", "Ongoing", "Snow", "World"];
    private static readonly string[] SubtypeSeparators = [" — ", " - "];

    public static ParsedTypeLine Parse(string? typeLine)
    {
        ParsedTypeLine result = new ParsedTypeLine();
        if (string.IsNullOrWhiteSpace(typeLine))
            return result;

        foreach (string face in typeLine.Split(" // ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] sides = face.Split(SubtypeSeparators, 2, StringSplitOptions.TrimEntries);

            foreach (string word in Words(sides[0]))
                Add(KnownSupertypes.Contains(word) ? result.Supertypes : result.Types, word);

            if (sides.Length == 2)
            {
                foreach (string word in Words(sides[1]))
                    Add(result.Subtypes, word);
            }
        }

        return result;
    }

    private static string[] Words(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static void Add(List<string> list, string value)
    {
        if (!list.Contains(value))
            list.Add(value);
    }
}
