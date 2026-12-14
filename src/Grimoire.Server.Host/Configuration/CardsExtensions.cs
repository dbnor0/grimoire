using Grimoire.Server.Cards.CreateCard;
using Grimoire.Server.Cards.DeleteCard;
using Grimoire.Server.Cards.GetCard;
using Grimoire.Server.Cards.ImportCards;
using Grimoire.Server.Cards.ReindexCards;
using Grimoire.Server.Cards.SearchCards;
using Grimoire.Server.Cards.SuggestCards;
using Grimoire.Server.Cards.UpdateCard;

namespace Grimoire.Server.Host.Configuration;

public static class CardsExtensions
{
    /// <summary>Card actions and chores, registered explicitly (scoped).</summary>
    public static IServiceCollection AddCards(this IServiceCollection services)
    {
        services.AddScoped<IImportCardsAction, ImportCardsAction>();
        services.AddScoped<IImportCardsChore, ImportCardsChore>();
        services.AddScoped<ICreateCardAction, CreateCardAction>();
        services.AddScoped<IGetCardAction, GetCardAction>();
        services.AddScoped<IUpdateCardAction, UpdateCardAction>();
        services.AddScoped<IDeleteCardAction, DeleteCardAction>();
        services.AddScoped<ISearchCardsAction, SearchCardsAction>();
        services.AddScoped<ISuggestCardsAction, SuggestCardsAction>();
        services.AddScoped<IReindexCardsAction, ReindexCardsAction>();
        services.AddScoped<IReindexCardsChore, ReindexCardsChore>();
        return services;
    }
}
