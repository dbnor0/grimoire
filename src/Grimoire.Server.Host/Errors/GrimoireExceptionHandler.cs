using System.ComponentModel.DataAnnotations;
using Elastic.Transport;
using Grimoire.Server.Cards;
using Grimoire.Server.Cards.ImportCards;
using Grimoire.Server.Cards.ReindexCards;
using Grimoire.Server.CollectionCards;
using Grimoire.Server.Search;
using Grimoire.Server.Users;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace Grimoire.Server.Host.Errors;

/// <summary>
/// The only place exceptions meet status codes: maps domain exceptions, plus the EF and ES client
/// exceptions that can surface directly, to ProblemDetails.
/// Anything not listed here falls through to the default handler: a 500 without a stack trace.
/// </summary>
public class GrimoireExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;

    public GrimoireExceptionHandler(IProblemDetailsService problemDetailsService)
    {
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails? problem = exception switch
        {
            // Domain exceptions.
            CardImportAlreadyRunningException => CreateProblem(StatusCodes.Status409Conflict, exception.Message),
            CardReindexAlreadyRunningException => CreateProblem(StatusCodes.Status409Conflict, exception.Message),
            CardNotFoundException => CreateProblem(StatusCodes.Status404NotFound, exception.Message),
            ImportedCardDeletionException => CreateProblem(StatusCodes.Status409Conflict, exception.Message),
            UserNotFoundException => CreateProblem(StatusCodes.Status404NotFound, exception.Message),
            DuplicateUserNameException duplicate => CreateConflict(duplicate.Message, "existingUserId", duplicate.ExistingUserId),
            UnknownCardsException unknown => CreateUnknownCards(unknown),

            ValidationException validation => CreateValidationProblem(validation),
            // Must come before DbUpdateException, which it derives from.
            DbUpdateConcurrencyException => CreateProblem(StatusCodes.Status412PreconditionFailed, "The resource was modified by someone else."),
            DbUpdateException { InnerException: MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry } } =>
                CreateProblem(StatusCodes.Status409Conflict, "The resource already exists."),
            SearchUnavailableException or TransportException => CreateProblem(StatusCodes.Status503ServiceUnavailable, "Search is temporarily unavailable."),
            _ => null,
        };

        if (problem is null)
            return false;

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static ProblemDetails CreateProblem(int status, string detail) =>
        new() { Status = status, Detail = detail };

    /// <summary>A 409 that names the resource it collided with, so the client can use it instead.</summary>
    private static ProblemDetails CreateConflict(string detail, string key, string existingId)
    {
        ProblemDetails problem = CreateProblem(StatusCodes.Status409Conflict, detail);
        problem.Extensions[key] = existingId;
        return problem;
    }

    /// <summary>422: the request is well-formed but references cards that don't exist (up to 50 listed).</summary>
    private static ProblemDetails CreateUnknownCards(UnknownCardsException exception)
    {
        ProblemDetails problem = CreateProblem(StatusCodes.Status422UnprocessableEntity, exception.Message);
        problem.Extensions["cardIds"] = exception.CardIds;
        return problem;
    }

    private static ValidationProblemDetails CreateValidationProblem(ValidationException exception)
    {
        string message = exception.ValidationResult.ErrorMessage ?? exception.Message;
        IEnumerable<string> members = exception.ValidationResult.MemberNames.DefaultIfEmpty("request");

        return new ValidationProblemDetails(members.ToDictionary(member => member, _ => new[] { message }))
        {
            Status = StatusCodes.Status400BadRequest,
        };
    }
}
