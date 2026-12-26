using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Sprout.Application.Errors;
using Sprout.Domain.Common;

namespace Sprout.Api.Errors;

/// <summary>Turns the exceptions we expect into responses. Any other becomes a 500 that gives nothing away.</summary>
internal sealed class ApiExceptionHandler(IProblemDetailsService problems, ILogger<ApiExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (Describe(exception) is not var (status, code, detail))
        {
            return false;
        }

        // The framework does not log exceptions that are handled here.
        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "The request failed with the code {Code}.", code);
        }

        var problem = new ProblemDetails { Status = status, Detail = detail };
        if (exception is ValidationException validation)
        {
            problem.Extensions["errors"] = validation.Errors
                .GroupBy(error => JsonNamingPolicy.CamelCase.ConvertName(error.PropertyName))
                .ToDictionary(field => field.Key, field => field.Select(error => error.ErrorMessage).ToArray());
        }

        context.Response.StatusCode = status;
        ErrorCode.Set(context, code);
        await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
        return true;
    }

    private static (int Status, string Code, string Detail)? Describe(Exception exception) => exception switch
    {
        ValidationException => (StatusCodes.Status400BadRequest, "validation_failed", "Some fields need fixing."),
        DomainException e => (StatusCodes.Status400BadRequest, "invalid_request", e.Message),
        BadHttpRequestException e => (e.StatusCode, "invalid_request", "The request could not be read."),
        NotSignedInException e => (StatusCodes.Status401Unauthorized, "not_signed_in", e.Message),
        NotApprovedException e => (StatusCodes.Status403Forbidden, "not_approved", e.Message),
        ForbiddenException e => (StatusCodes.Status403Forbidden, "forbidden", e.Message),
        NotFoundException e => (StatusCodes.Status404NotFound, "not_found", e.Message),
        ConflictException e => (StatusCodes.Status409Conflict, "conflict", e.Message),
        SignInUnavailableException e => (StatusCodes.Status503ServiceUnavailable, "sign_in_unavailable", e.Message),
        _ => null,
    };
}
