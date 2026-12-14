using System.Text.Json.Serialization;
using Grimoire.Server.Host.Errors;

namespace Grimoire.Server.Host.Configuration;

public static class ApiExtensions
{
    /// <summary>Controllers, ProblemDetails, exception mapping and OpenAPI.</summary>
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        // Bodies bind to domain classes (e.g. User), whose non-nullable server-assigned fields (Id, Version)
        // must not become implicitly [Required]. Validation lives in the actions.
        services.AddControllers(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
            // Enums by name in requests and responses: "finish": "Foil", not 1.
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
        services.AddProblemDetails();
        services.AddExceptionHandler<GrimoireExceptionHandler>();
        services.AddOpenApi();
        return services;
    }
}
