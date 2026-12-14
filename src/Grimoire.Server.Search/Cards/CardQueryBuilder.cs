using System.Text.Json.Nodes;
using Grimoire.Common.Cards;

namespace Grimoire.Server.Search.Cards;

/// <summary>
/// The one place card queries are built. Produces plain query DSL JSON, so a logged body pastes straight into
/// Kibana Dev Tools. Expects criteria already validated and normalized by the action.
/// </summary>
public static class CardQueryBuilder
{
    private static readonly string[] AllColors = ["W", "U", "B", "R", "G"];

    /// <summary>A <c>_search</c> body for one page; asks for one hit more than the page to tell whether another page follows.</summary>
    public static JsonObject Build(CardSearchCriteria criteria)
    {
        JsonArray sort = Sort(criteria.Sort);
        JsonObject body = new JsonObject
        {
            ["size"] = criteria.PageSize + 1,
            ["timeout"] = "2s",
            ["query"] = Query(criteria),
            ["sort"] = sort,
            ["aggs"] = Facets(),
        };

        if (criteria.Cursor is not null)
            body["search_after"] = CardSearchCursor.Decode(criteria.Cursor, criteria.Sort!, sort.Count);

        return body;
    }

    /// <summary>
    /// Autocomplete: <c>bool_prefix</c> over the <c>search_as_you_type</c> field and its shingle subfields, so
    /// "light bo" matches "Lightning Bolt" and whole-word matches rank higher. Only id and name come back.
    /// </summary>
    public static JsonObject BuildSuggest(string prefix, int limit) => new JsonObject
    {
        ["size"] = limit,
        ["timeout"] = "2s",
        ["_source"] = new JsonArray("id", "name"),
        ["query"] = new JsonObject
        {
            ["bool"] = new JsonObject
            {
                ["must"] = new JsonObject
                {
                    ["multi_match"] = new JsonObject
                    {
                        ["query"] = prefix,
                        ["type"] = "bool_prefix",
                        ["operator"] = "and",
                        ["fields"] = new JsonArray("nameSuggest", "nameSuggest._2gram", "nameSuggest._3gram"),
                    },
                },
                // Names that start with the typed text first ("light" → Lightning Bolt before Altar's Light).
                ["should"] = new JsonObject
                {
                    ["prefix"] = new JsonObject
                    {
                        ["name.keyword"] = new JsonObject { ["value"] = prefix.ToLowerInvariant(), ["boost"] = 5 },
                    },
                },
            },
        },
        // Ties (same score) in name order, so the list is stable.
        ["sort"] = new JsonArray(Order("_score", "desc"), Order("name.keyword", "asc")),
    };

    private static JsonObject Query(CardSearchCriteria criteria)
    {
        JsonArray must = [];
        JsonArray filter = [];

        if (criteria.Q is not null)
        {
            must.Add(new JsonObject
            {
                ["bool"] = new JsonObject
                {
                    ["should"] = new JsonArray
                    {
                        // Quotes make phrases; never throws on bad syntax.
                        new JsonObject
                        {
                            ["simple_query_string"] = new JsonObject
                            {
                                ["query"] = criteria.Q,
                                ["fields"] = new JsonArray("name^3", "typeLine^1.5", "oracleText"),
                                ["default_operator"] = "and",
                            },
                        },
                        // Typos in the name ("lightening bolt").
                        new JsonObject
                        {
                            ["match"] = new JsonObject
                            {
                                ["name"] = new JsonObject { ["query"] = criteria.Q, ["fuzziness"] = "AUTO", ["operator"] = "and" },
                            },
                        },
                    },
                    ["minimum_should_match"] = 1,
                },
            });
        }

        // Collection search: only cards the user owns (index.max_terms_count allows 65,536 ids).
        if (criteria.CardIds is not null)
            filter.Add(new JsonObject { ["terms"] = new JsonObject { ["id"] = new JsonArray(criteria.CardIds.Select(id => (JsonNode?)id).ToArray()) } });

        AddColorFilters(criteria, filter);

        if (criteria.Type is not null)
        {
            filter.Add(new JsonObject
            {
                ["bool"] = new JsonObject
                {
                    ["should"] = new JsonArray(Term("supertypes", criteria.Type), Term("types", criteria.Type), Term("subtypes", criteria.Type)),
                    ["minimum_should_match"] = 1,
                },
            });
        }

        if (criteria.MvMin is not null || criteria.MvMax is not null)
        {
            JsonObject range = new JsonObject();
            if (criteria.MvMin is not null)
                range["gte"] = criteria.MvMin.Value;
            if (criteria.MvMax is not null)
                range["lte"] = criteria.MvMax.Value;
            filter.Add(new JsonObject { ["range"] = new JsonObject { ["manaValue"] = range } });
        }

        // Restricted cards are still playable (one copy), so they count as legal.
        if (criteria.Format is not null)
        {
            filter.Add(new JsonObject
            {
                ["bool"] = new JsonObject
                {
                    ["should"] = new JsonArray(Term("legalIn", criteria.Format), Term("restrictedIn", criteria.Format)),
                    ["minimum_should_match"] = 1,
                },
            });
        }

        if (criteria.Rarity is not null)
            filter.Add(Term("rarity", criteria.Rarity));

        return new JsonObject { ["bool"] = new JsonObject { ["must"] = must, ["filter"] = filter } };
    }

    private static void AddColorFilters(CardSearchCriteria criteria, JsonArray filter)
    {
        switch (criteria.ColorMatch)
        {
            case "including":
                foreach (string color in criteria.Colors)
                    filter.Add(Term("colors", color));
                break;
            case "exact":
                foreach (string color in criteria.Colors)
                    filter.Add(Term("colors", color));
                filter.Add(Term("colorCount", criteria.Colors.Count));
                break;
            case "atMost":
                JsonArray mustNot = [];
                foreach (string color in AllColors.Except(criteria.Colors))
                    mustNot.Add(Term("colors", color));
                filter.Add(new JsonObject { ["bool"] = new JsonObject { ["must_not"] = mustNot } });
                break;
        }
    }

    /// <summary>Every sort ends with <c>id</c>, so <c>search_after</c> never skips or repeats ties.</summary>
    private static JsonArray Sort(string? sort) => sort switch
    {
        "relevance" => [Order("_score", "desc"), Order("id", "asc")],
        "mv" => [Order("manaValue", "asc"), Order("name.keyword", "asc"), Order("id", "asc")],
        "price" => [new JsonObject { ["priceUsd"] = new JsonObject { ["order"] = "asc", ["missing"] = "_last" } }, Order("id", "asc")],
        _ => [Order("name.keyword", "asc"), Order("id", "asc")],
    };

    private static JsonObject Facets() => new JsonObject
    {
        ["colors"] = new JsonObject { ["terms"] = new JsonObject { ["field"] = "colors", ["size"] = 5 } },
        ["types"] = new JsonObject { ["terms"] = new JsonObject { ["field"] = "types", ["size"] = 20 } },
        ["rarity"] = new JsonObject { ["terms"] = new JsonObject { ["field"] = "rarity", ["size"] = 10 } },
        ["manaValue"] = new JsonObject { ["histogram"] = new JsonObject { ["field"] = "manaValue", ["interval"] = 1, ["min_doc_count"] = 1 } },
    };

    private static JsonObject Term(string field, JsonNode? value) =>
        new JsonObject { ["term"] = new JsonObject { [field] = value } };

    private static JsonObject Order(string field, string order) =>
        new JsonObject { [field] = order };
}
