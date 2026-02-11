using System.Net;
using System.Text.Json;
using Application.Common.Exceptions;

namespace WebAPI.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        _logger.LogError(exception, "An error occurred: {Message}", exception.Message);

        HttpStatusCode statusCode;
        object response;
        switch (exception)
        {
            case Application.Common.Exceptions.ValidationException validation:
                statusCode = HttpStatusCode.BadRequest;
                response = new { type = "https://tools.ietf.org/html/rfc7231#section-6.5.1", title = "Validation Error", status = (int)HttpStatusCode.BadRequest, errors = validation.Errors };
                break;
            case NotFoundException:
                statusCode = HttpStatusCode.NotFound;
                response = new { type = "https://tools.ietf.org/html/rfc7231#section-6.5.4", title = "Not Found", status = (int)HttpStatusCode.NotFound, detail = exception.Message };
                break;
            case UnauthorizedAccessException:
                statusCode = HttpStatusCode.Unauthorized;
                response = new { type = "https://tools.ietf.org/html/rfc7235#section-3.1", title = "Unauthorized", status = (int)HttpStatusCode.Unauthorized, detail = exception.Message };
                break;
            default:
                statusCode = HttpStatusCode.InternalServerError;
                response = new { type = "https://tools.ietf.org/html/rfc7231#section-6.6.1", title = "Internal Server Error", status = (int)HttpStatusCode.InternalServerError, detail = "An unexpected error occurred." };
                break;
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }
}
