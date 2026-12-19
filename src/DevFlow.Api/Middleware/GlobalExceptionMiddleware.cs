using System.Net;
using System.Text.Json;
using DevFlow.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace DevFlow.Api.Middleware;

/// <summary>
/// Catches unhandled exceptions across the HTTP pipeline and returns RFC 7807 ProblemDetails responses.
/// </summary>
public class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, detail) = exception switch
        {
            NotFoundException notFound => (HttpStatusCode.NotFound, "Resource Not Found", notFound.Message),
            ConflictException conflict => (HttpStatusCode.Conflict, "Conflict", conflict.Message),
            ArgumentException argEx => (HttpStatusCode.BadRequest, "Invalid Request", argEx.Message),
            _ => (HttpStatusCode.InternalServerError, "Internal Server Error", "An unexpected error occurred.")
        };

        var traceId = context.TraceIdentifier;

        if ((int)statusCode >= 500)
        {
            logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path} (TraceId: {TraceId})",
                context.Request.Method,
                context.Request.Path,
                traceId);
        }
        else
        {
            logger.LogWarning(
                "Request {Method} {Path} failed with {StatusCode}: {Message} (TraceId: {TraceId})",
                context.Request.Method,
                context.Request.Path,
                (int)statusCode,
                exception.Message,
                traceId);
        }

        var problem = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = traceId;

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/problem+json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }
}
