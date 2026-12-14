namespace Grimoire.Server.FileStorage;

/// <summary>Reads files from object storage. Keys are paths inside the configured bucket, e.g. <c>scryfall/oracle-cards.jsonl.gz</c>.</summary>
public interface IFileStorage
{
    /// <summary>Opens the file for streaming. The caller disposes the stream.</summary>
    Task<Stream> OpenReadAsync(string key, CancellationToken ct);
}
