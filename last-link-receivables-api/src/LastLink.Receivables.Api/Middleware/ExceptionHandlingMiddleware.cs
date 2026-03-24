using System.Net;
using System.Text.Json;
using FluentValidation;
using LastLink.Receivables.Domain.Exceptions;

namespace LastLink.Receivables.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ValidationException ex)
        {
            logger.LogWarning(ex, "Erro de validação: {Message}", ex.Message);
            var errors = ex.Errors.Select(e => e.ErrorMessage).ToList();
            await WriteValidationResponseAsync(context, errors);
        }
        catch (DomainException ex)
        {
            logger.LogWarning(ex, "Erro de domínio: {Message}", ex.Message);
            await WriteResponseAsync(context, HttpStatusCode.BadRequest, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erro inesperado: {Message}", ex.Message);
            await WriteResponseAsync(context, HttpStatusCode.InternalServerError, "Ocorreu um erro inesperado.");
        }
    }

    private static async Task WriteResponseAsync(HttpContext context, HttpStatusCode statusCode, string message)
    {
        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/problem+json";

        var problemDetails = new
        {
            Status = (int)statusCode,
            Title = statusCode.ToString(),
            Detail = message,
            Instance = context.Request.Path.Value
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problemDetails, JsonOptions));
    }

    private static async Task WriteValidationResponseAsync(HttpContext context, List<string> errors)
    {
        context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
        context.Response.ContentType = "application/problem+json";

        var problemDetails = new
        {
            Status = (int)HttpStatusCode.BadRequest,
            Title = "Erro de validação",
            Errors = errors,
            Instance = context.Request.Path.Value
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problemDetails, JsonOptions));
    }
}
