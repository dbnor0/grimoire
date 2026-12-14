using Grimoire.Server.CollectionCards.GetCollection;
using Grimoire.Server.CollectionCards.ReplaceCollection;
using Grimoire.Server.CollectionCards.SearchCollection;

namespace Grimoire.Server.Host.Configuration;

public static class CollectionCardsExtensions
{
    /// <summary>Collection actions, registered explicitly (scoped).</summary>
    public static IServiceCollection AddCollectionCards(this IServiceCollection services)
    {
        services.AddScoped<IReplaceCollectionAction, ReplaceCollectionAction>();
        services.AddScoped<IGetCollectionAction, GetCollectionAction>();
        services.AddScoped<ISearchCollectionAction, SearchCollectionAction>();
        return services;
    }
}
