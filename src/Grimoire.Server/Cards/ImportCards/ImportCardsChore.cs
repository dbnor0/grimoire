using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using Grimoire.Common.Cards;
using Grimoire.Common.Cards.Scryfall;
using Grimoire.Server.Database.Cards;
using Grimoire.Server.FileStorage;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Cards.ImportCards;

/// <summary>
/// Streams the gzipped Scryfall JSON Lines file from file storage and upserts cards into MariaDB in batches.
/// Never calls Elasticsearch: each insert or update writes an outbox event, and the outbox processor syncs ES.
/// </summary>
public class ImportCardsChore : IImportCardsChore
{
    private const int BatchSize = 1000;

    private static readonly JsonSerializerOptions ScryfallJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    private readonly IFileStorage _fileStorage;
    private readonly ICardRepository _cardRepository;
    private readonly ILogger<ImportCardsChore> _logger;

    public ImportCardsChore(IFileStorage fileStorage, ICardRepository cardRepository, ILogger<ImportCardsChore> logger)
    {
        _fileStorage = fileStorage;
        _cardRepository = cardRepository;
        _logger = logger;
    }

    public async Task<CardImportStats> ExecuteAsync(CardImportRun run, CancellationToken ct)
    {
        long start = Stopwatch.GetTimestamp();
        CardImportStats result = new CardImportStats();
        List<Card> batch = new List<Card>(BatchSize);
        int batchNumber = 0;
        int mapped = 0;

        _logger.LogDebug("IMPORT {RunId} started file={FileKey} limit={Limit}", run.RunId, run.FileKey, run.Limit?.ToString() ?? "none");

        _logger.LogDebug("CALL ImportCardsChore -> IFileStorage.OpenReadAsync key={FileKey}", run.FileKey);
        Stream file = await _fileStorage.OpenReadAsync(run.FileKey, ct);
        _logger.LogDebug("CALL ImportCardsChore <- IFileStorage.OpenReadAsync key={FileKey}", run.FileKey);

        await using (file)
        await using (GZipStream gzip = new GZipStream(file, CompressionMode.Decompress))
        using (StreamReader reader = new StreamReader(gzip))
        {
            while (run.Limit is null || mapped < run.Limit)
            {
                string? line = await reader.ReadLineAsync(ct);
                if (line is null)
                    break;
                if (line.Length == 0)
                    continue;

                result.Read++;
                ScryfallCard? scryfallCard = JsonSerializer.Deserialize<ScryfallCard>(line, ScryfallJsonOptions);

                if (scryfallCard?.Layout is not null && ScryfallCardMapper.SkippedLayouts.Contains(scryfallCard.Layout))
                {
                    result.SkippedLayout++;
                    continue;
                }

                Card? card = scryfallCard is null ? null : ScryfallCardMapper.Map(scryfallCard);
                if (card is null)
                {
                    result.SkippedInvalid++;
                    continue;
                }

                batch.Add(card);
                mapped++;

                if (batch.Count == BatchSize)
                {
                    await WriteBatchAsync(run.RunId, ++batchNumber, batch, result, ct);
                    batch.Clear();
                }
            }
        }

        if (batch.Count > 0)
            await WriteBatchAsync(run.RunId, ++batchNumber, batch, result, ct);

        result.ElapsedMs = (long)Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        _logger.LogInformation(
            "IMPORT {RunId} done read={Read} inserted={Inserted} updated={Updated} unchanged={Unchanged} skippedLayout={SkippedLayout} skippedInvalid={SkippedInvalid} skippedManual={SkippedManual} elapsedMs={ElapsedMs}",
            run.RunId, result.Read, result.Inserted, result.Updated, result.Unchanged,
            result.SkippedLayout, result.SkippedInvalid, result.SkippedManual, result.ElapsedMs);

        return result;
    }

    private async Task WriteBatchAsync(string runId, int batchNumber, List<Card> batch, CardImportStats result, CancellationToken ct)
    {
        long start = Stopwatch.GetTimestamp();

        _logger.LogDebug("CALL ImportCardsChore -> ICardRepository.ImportBatchAsync batch={BatchNumber} cards={Cards}", batchNumber, batch.Count);
        CardImportStats batchResult = await _cardRepository.ImportBatchAsync(batch, ct);
        _logger.LogDebug("CALL ImportCardsChore <- ICardRepository.ImportBatchAsync batch={BatchNumber}", batchNumber);

        result.AddBatch(batchResult);

        _logger.LogDebug(
            "IMPORT {RunId} batch {BatchNumber} cards={Cards} inserted={Inserted} updated={Updated} unchanged={Unchanged} skippedManual={SkippedManual} dbMs={DbMs:0}",
            runId, batchNumber, batch.Count, batchResult.Inserted, batchResult.Updated, batchResult.Unchanged,
            batchResult.SkippedManual, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }
}
