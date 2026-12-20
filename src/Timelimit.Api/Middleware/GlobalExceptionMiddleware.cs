using System.Net;
using System.Text.Json;
using Timelimit.Application.Contracts.Common;

namespace Timelimit.Api.Middleware;

public class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            if (ex is AuthException authEx)
            {
                logger.LogWarning("Auth error ({Code}): {Message}. TraceId: {TraceId}",
                    authEx.Code, authEx.Message, context.TraceIdentifier);
            }
            else
            {
                logger.LogError(ex, "Unhandled exception occurred. TraceId: {TraceId}", context.TraceIdentifier);
            }

            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var (statusCode, code, message, validationErrors) = exception switch
        {
            AuthException authEx => (authEx.StatusCode, authEx.Code, authEx.Message, authEx.ValidationErrors),
            UnauthorizedAccessException => ((int)HttpStatusCode.Unauthorized, "unauthorized", "Unauthorized access.", null),
            KeyNotFoundException => ((int)HttpStatusCode.NotFound, "not_found", exception.Message, null),
            ArgumentException => ((int)HttpStatusCode.BadRequest, "bad_request", exception.Message, null),
            _ => ((int)HttpStatusCode.InternalServerError, "internal_error", "An unexpected error occurred.", null)
        };

        context.Response.StatusCode = statusCode;

        var error = new ApiErrorDto(code, message, context.TraceIdentifier, validationErrors);
        await context.Response.WriteAsync(JsonSerializer.Serialize(error, SerializerOptions));
    }
}
