using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.Core.Bulk;
using Elastic.Transport;
using Grimoire.Common.Cards;
using Grimoire.Common.Timing;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Search.Cards;

public class CardElasticsearchIndex : ICardIndex
{
    /// <summary>Code reads and writes only through the alias; the real indices are <c>cards-{yyyyMMddHHmmss}</c>.</summary>
    public const string Alias = "cards";

    private const string TemplateName = "grimoire-cards";
    private const string TemplateResource = "Grimoire.Server.Search.Cards.Templates.grimoire-cards.json";

    private readonly ElasticsearchClient _client;
    private readonly TimeProvider _timeProvider;
    private readonly OperationTimer _timer;
    private readonly ILogger<CardElasticsearchIndex> _logger;

    public CardElasticsearchIndex(ElasticsearchClient client, TimeProvider timeProvider, OperationTimer timer, ILogger<CardElasticsearchIndex> logger)
    {
        _client = client;
        _timeProvider = timeProvider;
        _timer = timer;
        _logger = logger;
    }

    public async Task EnsureCreatedAsync(CancellationToken ct)
    {
        // Raw JSON through the transport: the typed template APIs change between client versions.
        string template = await ReadTemplateAsync(ct);

        _logger.LogDebug("CALL CardElasticsearchIndex -> Transport PUT /_index_template/{Template}", TemplateName);
        StringResponse putTemplate = await _client.Transport.PutAsync<StringResponse>($"/_index_template/{TemplateName}", PostData.String(template), ct);
        _logger.LogDebug("CALL CardElasticsearchIndex <- Transport PUT /_index_template/{Template} status={Status}", TemplateName, putTemplate.ApiCallDetails.HttpStatusCode);
        EnsureSuccess(putTemplate, "put index template");

        _logger.LogDebug("CALL CardElasticsearchIndex -> Transport HEAD /_alias/{Alias}", Alias);
        VoidResponse aliasExists = await _client.Transport.HeadAsync($"/_alias/{Alias}", ct);
        _logger.LogDebug("CALL CardElasticsearchIndex <- Transport HEAD /_alias/{Alias} status={Status}", Alias, aliasExists.ApiCallDetails.HttpStatusCode);
        if (aliasExists.ApiCallDetails.HttpStatusCode == 200)
            return;
        EnsureReachable(aliasExists, "check alias");

        string indexName = $"{Alias}-{_timeProvider.GetUtcNow().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)}";

        _logger.LogDebug("CALL CardElasticsearchIndex -> Transport PUT /{Index}", indexName);
        StringResponse createIndex = await _client.Transport.PutAsync<StringResponse>(
            $"/{indexName}", PostData.String($$"""{ "aliases": { "{{Alias}}": { "is_write_index": true } } }"""), ct);
        _logger.LogDebug("CALL CardElasticsearchIndex <- Transport PUT /{Index} status={Status}", indexName, createIndex.ApiCallDetails.HttpStatusCode);
        EnsureSuccess(createIndex, "create index");

        _logger.LogInformation("ES created index {Index} behind alias {Alias}", indexName, Alias);
    }

    public Task<IReadOnlyDictionary<string, CardIndexResult>> BulkAsync(IReadOnlyList<Card> upserts, IReadOnlyList<string> deleteIds, CancellationToken ct) =>
        BulkIntoAsync(Alias, upserts, deleteIds, ct);

    public Task<IReadOnlyDictionary<string, CardIndexResult>> CopyIntoAsync(string index, IReadOnlyList<Card> cards, CancellationToken ct) =>
        BulkIntoAsync(index, cards, [], ct);

    public async Task<string> CreateIndexAsync(CancellationToken ct)
    {
        string indexName = $"{Alias}-{_timeProvider.GetUtcNow().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)}";

        // No body: settings and mappings come from the index template (cards-*).
        _logger.LogDebug("CALL CardElasticsearchIndex -> Transport PUT /{Index}", indexName);
        StringResponse response = await _client.Transport.PutAsync<StringResponse>($"/{indexName}", PostData.String("{}"), ct);
        _logger.LogDebug("CALL CardElasticsearchIndex <- Transport PUT /{Index} status={Status}", indexName, response.ApiCallDetails.HttpStatusCode);
        EnsureSuccess(response, "create index");

        return indexName;
    }

    public async Task<long> RefreshAndCountAsync(string index, CancellationToken ct)
    {
        _logger.LogDebug("CALL CardElasticsearchIndex -> Transport POST /{Index}/_refresh", index);
        StringResponse refresh = await _client.Transport.PostAsync<StringResponse>($"/{index}/_refresh", PostData.Empty, ct);
        _logger.LogDebug("CALL CardElasticsearchIndex <- Transport POST /{Index}/_refresh status={Status}", index, refresh.ApiCallDetails.HttpStatusCode);
        EnsureSuccess(refresh, "refresh index");

        _logger.LogDebug("CALL CardElasticsearchIndex -> Transport GET /{Index}/_count", index);
        StringResponse count = await _client.Transport.GetAsync<StringResponse>($"/{index}/_count", ct);
        _logger.LogDebug("CALL CardElasticsearchIndex <- Transport GET /{Index}/_count status={Status}", index, count.ApiCallDetails.HttpStatusCode);
        EnsureSuccess(count, "count documents");

        using JsonDocument json = JsonDocument.Parse(count.Body);
        return json.RootElement.GetProperty("count").GetInt64();
    }

    public async Task<List<string>> SwitchAliasAsync(string index, CancellationToken ct)
    {
        List<string> previous = await GetAliasIndicesAsync(ct);

        // One _aliases request: ES applies all actions atomically, so readers never see zero or two indices.
        JsonArray actions = [];
        foreach (string old in previous.Where(i => i != index))
            actions.Add(new JsonObject { ["remove"] = new JsonObject { ["index"] = old, ["alias"] = Alias } });
        actions.Add(new JsonObject { ["add"] = new JsonObject { ["index"] = index, ["alias"] = Alias, ["is_write_index"] = true } });
        string body = new JsonObject { ["actions"] = actions }.ToJsonString();

        _logger.LogDebug("CALL CardElasticsearchIndex -> Transport POST /_aliases {Body}", body);
        StringResponse response = await _client.Transport.PostAsync<StringResponse>("/_aliases", PostData.String(body), ct);
        _logger.LogDebug("CALL CardElasticsearchIndex <- Transport POST /_aliases status={Status}", response.ApiCallDetails.HttpStatusCode);
        EnsureSuccess(response, "switch alias");

        return previous;
    }

    public async Task<List<string>> DeleteOldIndicesAsync(int keep, CancellationToken ct)
    {
        _logger.LogDebug("CALL CardElasticsearchIndex -> Transport GET /_cat/indices/{Alias}-*", Alias);
        StringResponse list = await _client.Transport.GetAsync<StringResponse>($"/_cat/indices/{Alias}-*?format=json&h=index", ct);
        _logger.LogDebug("CALL CardElasticsearchIndex <- Transport GET /_cat/indices status={Status}", list.ApiCallDetails.HttpStatusCode);
        EnsureSuccess(list, "list indices");

        List<string> aliased = await GetAliasIndicesAsync(ct);
        using JsonDocument json = JsonDocument.Parse(list.Body);
        // Names end in a timestamp, so ordinal order is age order. Never delete what the alias points at.
        List<string> doomed = json.RootElement.EnumerateArray()
            .Select(e => e.GetProperty("index").GetString()!)
            .OrderByDescending(name => name, StringComparer.Ordinal)
            .Skip(keep)
            .Where(name => !aliased.Contains(name))
            .ToList();

        foreach (string index in doomed)
        {
            _logger.LogDebug("CALL CardElasticsearchIndex -> Transport DELETE /{Index}", index);
            StringResponse delete = await _client.Transport.DeleteAsync<StringResponse>($"/{index}", cancellationToken: ct);
            _logger.LogDebug("CALL CardElasticsearchIndex <- Transport DELETE /{Index} status={Status}", index, delete.ApiCallDetails.HttpStatusCode);
            EnsureSuccess(delete, "delete index");
        }

        return doomed;
    }

    public async Task DeleteIndexAsync(string index, CancellationToken ct)
    {
        _logger.LogDebug("CALL CardElasticsearchIndex -> Transport DELETE /{Index}", index);
        StringResponse delete = await _client.Transport.DeleteAsync<StringResponse>($"/{index}", cancellationToken: ct);
        _logger.LogDebug("CALL CardElasticsearchIndex <- Transport DELETE /{Index} status={Status}", index, delete.ApiCallDetails.HttpStatusCode);
        EnsureSuccess(delete, "delete index");
    }

    /// <summary>The indices the alias points at (normally one).</summary>
    private async Task<List<string>> GetAliasIndicesAsync(CancellationToken ct)
    {
        _logger.LogDebug("CALL CardElasticsearchIndex -> Transport GET /_alias/{Alias}", Alias);
        StringResponse response = await _client.Transport.GetAsync<StringResponse>($"/_alias/{Alias}", ct);
        _logger.LogDebug("CALL CardElasticsearchIndex <- Transport GET /_alias/{Alias} status={Status}", Alias, response.ApiCallDetails.HttpStatusCode);
        if (response.ApiCallDetails.HttpStatusCode == 404)
            return [];
        EnsureSuccess(response, "read alias");

        using JsonDocument json = JsonDocument.Parse(response.Body);
        return json.RootElement.EnumerateObject().Select(p => p.Name).ToList();
    }

    private async Task<IReadOnlyDictionary<string, CardIndexResult>> BulkIntoAsync(
        string target, IReadOnlyList<Card> upserts, IReadOnlyList<string> deleteIds, CancellationToken ct)
    {
        Dictionary<string, CardIndexResult> results = new Dictionary<string, CardIndexResult>();
        if (upserts.Count == 0 && deleteIds.Count == 0)
            return results;

        DateTimeOffset indexedAt = _timeProvider.GetUtcNow();
        BulkOperationsCollection operations = new BulkOperationsCollection();
        foreach (Card card in upserts)
        {
            operations.Add(new BulkIndexOperation<CardDocument>(CardDocumentMapper.ToDocument(card, indexedAt))
            {
                Id = card.Id,
                // ES keeps the highest version it has seen; an older write is rejected with a 409.
                Version = card.UpdatedAt,
                VersionType = VersionType.External,
            });
        }

        foreach (string id in deleteIds)
            operations.Add(new BulkDeleteOperation(id));

        BulkResponse response;
        using (_timer.Measure("es"))
        {
            _logger.LogDebug("CALL CardElasticsearchIndex -> ElasticsearchClient.BulkAsync operations={Operations}", operations.Count);
            response = await _client.BulkAsync(new BulkRequest(target) { Operations = operations }, ct);
            _logger.LogDebug("CALL CardElasticsearchIndex <- ElasticsearchClient.BulkAsync valid={Valid} errors={Errors} took={Took}ms",
                response.IsValidResponse, response.Errors, response.Took);
        }

        if (!response.IsValidResponse && !response.Errors)
        {
            response.TryGetOriginalException(out Exception? exception);
            throw new SearchUnavailableException($"Bulk request failed: {response.ElasticsearchServerError?.Error?.Reason ?? exception?.Message ?? "no response"}", exception);
        }

        _timer.Record("es-took", response.Took);

        foreach (ResponseItem item in response.Items)
        {
            if (item.Id is null)
                continue;
            results[item.Id] = ToResult(item);
        }

        return results;
    }

    private static CardIndexResult ToResult(ResponseItem item)
    {
        bool isDelete = item.Operation == "delete";

        if (item.Status is >= 200 and < 300)
            return new CardIndexResult { Outcome = isDelete ? CardIndexOutcome.Deleted : CardIndexOutcome.Indexed };
        if (item.Status == 409)
            return new CardIndexResult { Outcome = CardIndexOutcome.StaleRejected };
        if (isDelete && item.Status == 404)
            return new CardIndexResult { Outcome = CardIndexOutcome.AlreadyDeleted };

        return new CardIndexResult
        {
            Outcome = CardIndexOutcome.Failed,
            Error = $"{item.Status} {item.Error?.Type}: {item.Error?.Reason}",
        };
    }

    private static async Task<string> ReadTemplateAsync(CancellationToken ct)
    {
        await using Stream stream = typeof(CardElasticsearchIndex).Assembly.GetManifestResourceStream(TemplateResource)
            ?? throw new InvalidOperationException($"Embedded resource {TemplateResource} is missing.");
        using StreamReader reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(ct);
    }

    private static void EnsureSuccess(TransportResponse response, string what)
    {
        EnsureReachable(response, what);
        if (response.ApiCallDetails.HttpStatusCode is not (>= 200 and < 300))
            throw new SearchUnavailableException($"Could not {what}: HTTP {response.ApiCallDetails.HttpStatusCode} {(response as StringResponse)?.Body}");
    }

    private static void EnsureReachable(TransportResponse response, string what)
    {
        if (response.ApiCallDetails.HttpStatusCode is null)
            throw new SearchUnavailableException($"Could not {what}: Elasticsearch is unreachable.", response.ApiCallDetails.OriginalException);
    }
}
