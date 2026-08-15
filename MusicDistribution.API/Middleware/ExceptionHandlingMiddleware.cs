using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MusicDistribution.Domain.Exceptions;

namespace MusicDistribution.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            await HandleExceptionAsync(context, exception);
        }
    }

    private async Task HandleExceptionAsync(
        HttpContext context,
        Exception exception)
    {
        var (statusCode, title, detail) = Translate(exception);

        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        // An expected failure is a normal outcome and logs as information.
        // Anything that reached the catch-all is a defect, so it logs as an
        // error with the full exception - which is where the detail the
        // client no longer receives actually goes.
        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Unhandled exception on {Method} {Path}. TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path,
                traceId);
        }
        else
        {
            _logger.LogInformation(
                "Request failed with {StatusCode}: {Title}. TraceId: {TraceId}",
                statusCode,
                title,
                traceId);
        }

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        problem.Extensions["traceId"] = traceId;

        context.Response.StatusCode = statusCode;

        // The content type has to be passed to WriteAsJsonAsync - setting
        // Response.ContentType beforehand does not survive, the serialiser
        // overwrites it with application/json.
        await context.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json");
    }

    /// <summary>
    /// Maps an exception to a response. The rule is that a caller only ever
    /// sees a message the application deliberately wrote for them: the
    /// catch-all returns fixed text, because an unexpected exception's message
    /// can carry connection strings, SQL, or file paths.
    /// </summary>
    private static (int StatusCode, string Title, string Detail) Translate(
        Exception exception) => exception switch
    {
        KeyNotFoundException => (
            StatusCodes.Status404NotFound,
            "Resource not found",
            exception.Message),

        // Only the domain's own refusals surface their message. A raw
        // InvalidOperationException - which EF and LINQ throw routinely -
        // falls through to the catch-all below.
        DomainException => (
            StatusCodes.Status409Conflict,
            "Business rule violation",
            exception.Message),

        ArgumentException => (
            StatusCodes.Status400BadRequest,
            "Invalid request",
            exception.Message),

        _ => (
            StatusCodes.Status500InternalServerError,
            "An unexpected error occurred",
            "Something went wrong while handling the request. " +
            "Quote the traceId when reporting this.")
    };
}
