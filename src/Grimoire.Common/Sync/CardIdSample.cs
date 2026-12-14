namespace Grimoire.Common.Sync;

/// <summary>How many cards fall in a category, with up to 50 of their ids as examples.</summary>
public class CardIdSample
{
    public int Count { get; set; }
    public List<string> Ids { get; set; } = [];
}
