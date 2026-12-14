namespace Grimoire.Common.Sync;

/// <summary>
/// MariaDB (the truth) compared with the <c>cards</c> index by id and <c>Version</c>. Events still pending in the
/// outbox show up as differences until they are delivered, so drift right after a write is normal.
/// </summary>
public class ConsistencyReport
{
    public int DbCount { get; set; }
    public int EsCount { get; set; }

    /// <summary>In MariaDB, not in the index.</summary>
    public CardIdSample MissingInEs { get; set; } = new CardIdSample();

    /// <summary>In the index, no longer in MariaDB.</summary>
    public CardIdSample OrphanedInEs { get; set; } = new CardIdSample();

    /// <summary>In both, but the index holds an older version.</summary>
    public CardIdSample StaleInEs { get; set; } = new CardIdSample();

    /// <summary>Repair only: outbox events queued, one per differing card. 0 for a plain check.</summary>
    public int Queued { get; set; }

    public bool IsConsistent => MissingInEs.Count == 0 && OrphanedInEs.Count == 0 && StaleInEs.Count == 0;
}
