using System.Security.Cryptography;
using System.Text;

namespace Grimoire.Common.CollectionCards;

/// <summary>
/// The version of a whole collection, used as its ETag: SHA-256 over the entries' ids and versions, in id order.
/// Any insert, update or delete of an entry changes it.
/// </summary>
public static class CollectionVersion
{
    public static string Compute(IEnumerable<CollectionCard> entries)
    {
        StringBuilder builder = new StringBuilder();
        foreach (CollectionCard entry in entries.OrderBy(e => e.Id, StringComparer.Ordinal))
            builder.Append(entry.Id).Append(':').Append(entry.Version).Append('\n');

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToHexStringLower(hash);
    }
}
