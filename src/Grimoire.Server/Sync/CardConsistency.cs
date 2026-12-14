using Grimoire.Common.Sync;

namespace Grimoire.Server.Sync;

/// <summary>Compares MariaDB's card versions with the index's (both id → <c>Version</c>).</summary>
public static class CardConsistency
{
    private const int SampleSize = 50;

    /// <param name="outdated">Cards in MariaDB that the index lacks or holds an older version of.</param>
    /// <param name="orphaned">Ids in the index that MariaDB no longer has.</param>
    public static ConsistencyReport Compare(
        Dictionary<string, string> db,
        Dictionary<string, string> es,
        out List<string> outdated,
        out List<string> orphaned)
    {
        List<string> missing = db.Keys.Where(id => !es.ContainsKey(id)).Order(StringComparer.Ordinal).ToList();
        orphaned = es.Keys.Where(id => !db.ContainsKey(id)).Order(StringComparer.Ordinal).ToList();
        List<string> stale = db.Where(kv => es.TryGetValue(kv.Key, out string? indexed) && indexed != kv.Value)
            .Select(kv => kv.Key).Order(StringComparer.Ordinal).ToList();

        outdated = [.. missing, .. stale];
        return new ConsistencyReport
        {
            DbCount = db.Count,
            EsCount = es.Count,
            MissingInEs = Sample(missing),
            OrphanedInEs = Sample(orphaned),
            StaleInEs = Sample(stale),
        };
    }

    private static CardIdSample Sample(List<string> ids) =>
        new() { Count = ids.Count, Ids = ids.Take(SampleSize).ToList() };
}
