namespace Grimoire.Common.Sync;

/// <summary>
/// How long processed events waited from commit to Elasticsearch (<c>ProcessedAt − OccurredAt</c>), in ms.
/// Excludes the refresh delay before search sees the change.
/// </summary>
public class SyncLag
{
    /// <summary>Processed events the figures are computed from.</summary>
    public int Events { get; set; }

    public long P50 { get; set; }
    public long P95 { get; set; }
    public long Max { get; set; }
}
