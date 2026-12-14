using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Elastic.Clients.Elasticsearch;
using Elastic.Transport;
using Grimoire.Common.Cards;
using Grimoire.Common.Timing;
using Grimoire.Server.Search.Elasticsearch;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Grimoire.Server.Search.Cards;

public class CardElasticsearchSearch : ICardSearch
{
    /// <summary>How the ES client writes <see cref="CardDocument"/> (camelCase).</summary>
    private static readonly JsonSerializerOptions DocumentJson = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    private readonly ElasticsearchClient _client;
    private readonly OperationTimer _timer;
    private readonly IOptions<SearchOptions> _options;
    private readonly ILogger<CardElasticsearchSearch> _logger;

    public CardElasticsearchSearch(ElasticsearchClient client, OperationTimer timer, IOptions<SearchOptions> options, ILogger<CardElasticsearchSearch> logger)
    {
        _client = client;
        _timer = timer;
        _options = options;
        _logger = logger;
    }

    public async Task<CardSearchPage> SearchAsync(CardSearchCriteria criteria, CancellationToken ct)
    {
        using JsonDocument json = await SendSearchAsync(CardQueryBuilder.Build(criteria), ct);
        return ToPage(json.RootElement, criteria);
    }

    public async Task<CardSuggestions> SuggestAsync(string prefix, int limit, CancellationToken ct)
    {
        using JsonDocument json = await SendSearchAsync(CardQueryBuilder.BuildSuggest(prefix, limit), ct);

        long took = json.RootElement.GetProperty("took").GetInt64();
        _timer.Record("es-took", took);

        CardSuggestions suggestions = new CardSuggestions { TookMs = took };
        foreach (JsonElement hit in json.RootElement.GetProperty("hits").GetProperty("hits").EnumerateArray())
        {
            JsonElement source = hit.GetProperty("_source");
            suggestions.Items.Add(new CardSuggestion
            {
                Id = source.GetProperty("id").GetString()!,
                Name = source.GetProperty("name").GetString()!,
            });
        }

        return suggestions;
    }

    public async Task<Dictionary<string, string>> GetAllVersionsAsync(CancellationToken ct)
    {
        const int PageSize = 10_000;
        Dictionary<string, string> versions = [];
        JsonArray? after = null;

        while (true)
        {
            JsonObject query = new JsonObject
            {
                ["size"] = PageSize,
                ["track_total_hits"] = false,
                ["_source"] = new JsonArray("version"),
                ["sort"] = new JsonArray(new JsonObject { ["id"] = "asc" }),
            };
            if (after is not null)
                query["search_after"] = after;

            using JsonDocument json = await SendSearchAsync(query, ct);
            JsonElement hits = json.RootElement.GetProperty("hits").GetProperty("hits");
            foreach (JsonElement hit in hits.EnumerateArray())
            {
                string id = hit.GetProperty("_id").GetString()!;
                versions[id] = hit.GetProperty("_source").GetProperty("version").GetString()!;
                after = new JsonArray(id);
            }

            if (hits.GetArrayLength() < PageSize)
                return versions;
        }
    }

    public async Task<long?> GetIndexedVersionAsync(string id, CancellationToken ct)
    {
        string path = $"/{CardElasticsearchIndex.Alias}/_doc/{Uri.EscapeDataString(id)}?_source_includes=updatedAt";

        StringResponse response;
        using (_timer.Measure("es"))
        {
            _logger.LogTrace("CALL CardElasticsearchSearch -> Transport GET {Path}", path);
            response = await _client.Transport.GetAsync<StringResponse>(path, ct);
            _logger.LogTrace("CALL CardElasticsearchSearch <- Transport GET status={Status}", response.ApiCallDetails.HttpStatusCode);
        }

        int? status = response.ApiCallDetails.HttpStatusCode;
        if (status == 404)
            return null;
        if (status is null)
            throw new SearchUnavailableException("Elasticsearch is unreachable.", response.ApiCallDetails.OriginalException);
        if (status is not (>= 200 and < 300))
            throw new SearchUnavailableException($"Get failed: HTTP {status} {response.Body}");

        using JsonDocument json = JsonDocument.Parse(response.Body);
        return json.RootElement.GetProperty("_source").GetProperty("updatedAt").GetInt64();
    }

    /// <summary>POSTs a body to <c>cards/_search</c>; any failure of the request as a whole is a <see cref="SearchUnavailableException"/>.</summary>
    private async Task<JsonDocument> SendSearchAsync(JsonObject query, CancellationToken ct)
    {
        string body = query.ToJsonString();
        if (_options.Value.LogQueries)
            _logger.LogInformation("ES query GET /{Alias}/_search\n{Body}", CardElasticsearchIndex.Alias, body);

        StringResponse response;
        using (_timer.Measure("es"))
        {
            _logger.LogDebug("CALL CardElasticsearchSearch -> Transport POST /{Alias}/_search", CardElasticsearchIndex.Alias);
            response = await _client.Transport.PostAsync<StringResponse>($"/{CardElasticsearchIndex.Alias}/_search", PostData.String(body), ct);
            _logger.LogDebug("CALL CardElasticsearchSearch <- Transport POST /{Alias}/_search status={Status}",
                CardElasticsearchIndex.Alias, response.ApiCallDetails.HttpStatusCode);
        }

        int? status = response.ApiCallDetails.HttpStatusCode;
        if (status is null)
            throw new SearchUnavailableException("Elasticsearch is unreachable.", response.ApiCallDetails.OriginalException);
        if (status is not (>= 200 and < 300))
            throw new SearchUnavailableException($"Search failed: HTTP {status} {response.Body}");

        return JsonDocument.Parse(response.Body);
    }

    private CardSearchPage ToPage(JsonElement root, CardSearchCriteria criteria)
    {
        int pageSize = criteria.PageSize;
        long took = root.GetProperty("took").GetInt64();
        _timer.Record("es-took", took);
        if (root.GetProperty("timed_out").GetBoolean())
            _logger.LogWarning("ES search timed out after 2s; returning partial results");

        JsonElement hits = root.GetProperty("hits");
        JsonElement total = hits.GetProperty("total");
        CardSearchPage page = new CardSearchPage
        {
            Total = new CardSearchTotal { Value = total.GetProperty("value").GetInt64(), Relation = total.GetProperty("relation").GetString()! },
            TookMs = took,
        };

        JsonArray? lastSort = null;
        foreach (JsonElement hit in hits.GetProperty("hits").EnumerateArray().Take(pageSize))
        {
            CardDocument document = hit.GetProperty("_source").Deserialize<CardDocument>(DocumentJson)!;
            page.Items.Add(CardDocumentMapper.ToCard(document));
            lastSort = JsonNode.Parse(hit.GetProperty("sort").GetRawText())!.AsArray();
        }

        // The query asks for one hit more than the page: if it came back, another page follows.
        if (hits.GetProperty("hits").GetArrayLength() > pageSize && lastSort is not null)
            page.NextCursor = CardSearchCursor.Encode(criteria.Sort!, lastSort);

        JsonElement aggregations = root.GetProperty("aggregations");
        page.Facets = new CardSearchFacets
        {
            Colors = Buckets(aggregations, "colors"),
            Types = Buckets(aggregations, "types"),
            Rarity = Buckets(aggregations, "rarity"),
            ManaValue = Buckets(aggregations, "manaValue"),
        };

        return page;
    }

    private static List<FacetCount> Buckets(JsonElement aggregations, string name) =>
        aggregations.GetProperty(name).GetProperty("buckets").EnumerateArray()
            .Select(bucket => new FacetCount
            {
                // Histogram keys are numbers (3.0); terms keys are strings.
                Value = bucket.GetProperty("key") is { ValueKind: JsonValueKind.Number } key
                    ? key.GetDouble().ToString(CultureInfo.InvariantCulture)
                    : bucket.GetProperty("key").GetString()!,
                Count = bucket.GetProperty("doc_count").GetInt64(),
            })
            .ToList();
}
