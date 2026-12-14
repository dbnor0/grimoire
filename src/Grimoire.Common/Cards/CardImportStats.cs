namespace Grimoire.Common.Cards;

/// <summary>Counters of a card import, for one batch or a whole run.</summary>
public class CardImportStats
{
    /// <summary>Lines read from the file.</summary>
    public int Read { get; set; }

    public int Inserted { get; set; }
    public int Updated { get; set; }
    public int Unchanged { get; set; }

    /// <summary>Tokens, emblems, art series: not real cards.</summary>
    public int SkippedLayout { get; set; }

    /// <summary>Lines without an oracle id or a name.</summary>
    public int SkippedInvalid { get; set; }

    /// <summary>Cards edited through the API, which the import leaves alone.</summary>
    public int SkippedManual { get; set; }

    public long ElapsedMs { get; set; }

    /// <summary>Adds a batch's write counters to these totals.</summary>
    public void AddBatch(CardImportStats batch)
    {
        Inserted += batch.Inserted;
        Updated += batch.Updated;
        Unchanged += batch.Unchanged;
        SkippedManual += batch.SkippedManual;
    }
}
