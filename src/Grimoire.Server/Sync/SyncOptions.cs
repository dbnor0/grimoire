namespace Grimoire.Server.Sync;

/// <summary>The <c>Sync</c> configuration section.</summary>
public class SyncOptions
{
    public const string SectionName = "Sync";

    /// <summary>How long to wait when the outbox is empty.</summary>
    public int PollIntervalMs { get; set; } = 250;

    public int BatchSize { get; set; } = 500;

    /// <summary>Added before each batch to make sync lag easy to see. 0 in normal use.</summary>
    public int ArtificialDelayMs { get; set; }

    /// <summary>Batches with at most this many cards log one SYNC line per card; larger ones only log the batch line (plus failures).</summary>
    public int PerEventLogLimit { get; set; } = 20;
}
