namespace Grimoire.Common.Cards;

/// <summary>What one reindex did.</summary>
public class CardReindexStats
{
    /// <summary>The new index; the alias points at it when <see cref="Switched"/>.</summary>
    public string Index { get; set; } = null!;

    public int Copied { get; set; }
    public int Failed { get; set; }
    public long IndexCount { get; set; }

    /// <summary>False when the copy had failures or the count didn't match: the new index was deleted, the old one stays live.</summary>
    public bool Switched { get; set; }

    /// <summary>Outbox events since the start put back to Pending, so changes made during the copy reach the new index.</summary>
    public int Requeued { get; set; }

    public List<string> PreviousIndices { get; set; } = [];
    public List<string> DeletedIndices { get; set; } = [];
    public long ElapsedMs { get; set; }
}
