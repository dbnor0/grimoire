namespace Grimoire.Common.Cards;

/// <summary>One background card import: created by the import action, executed by the import chore.</summary>
public class CardImportRun
{
    /// <summary>UUIDv7 string; appears in every IMPORT log line of this run.</summary>
    public string RunId { get; set; } = null!;

    /// <summary>Key of the gzipped Scryfall JSON Lines file in file storage.</summary>
    public string FileKey { get; set; } = null!;

    /// <summary>Stop after this many cards (after layout filtering). Null imports everything.</summary>
    public int? Limit { get; set; }
}
