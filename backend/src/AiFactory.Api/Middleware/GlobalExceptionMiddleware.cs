using FluentValidation;
using System.Net;
using System.Text.Json;

namespace AiFactory.Api.Middleware;

public sealed class GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ValidationException ex)
        {
            logger.LogWarning(ex, "Validation failure.");
            await WriteError(context, HttpStatusCode.BadRequest, "validation.failed", "Validation failed.",
                ex.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));
        }
        catch (KeyNotFoundException ex)
        {
            logger.LogWarning(ex, "Resource not found.");
            await WriteError(context, HttpStatusCode.NotFound, "resource.not_found", ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogWarning(ex, "Unauthorized access.");
            await WriteError(context, HttpStatusCode.Unauthorized, "auth.unauthorized", ex.Message);
        }
        catch (ArgumentException ex)
        {
            logger.LogWarning(ex, "Bad request argument.");
            await WriteError(context, HttpStatusCode.BadRequest, "request.invalid", ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Domain rule violated: {Message}", ex.Message);
            await WriteError(context, HttpStatusCode.Conflict, "workflow.invalid_state", ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception.");
            await WriteError(context, HttpStatusCode.InternalServerError, "internal.error", "Unexpected server error.");
        }
    }

    private static async Task WriteError(HttpContext context, HttpStatusCode statusCode, string code, string message, object? details = null)
    {
        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        var payload = JsonSerializer.Serialize(new
        {
            code,
            message,
            details
        });

        await context.Response.WriteAsync(payload);
    }
}
