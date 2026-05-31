using System.Text.Json;
using AtithiSuite.Application.DTOs.SystemAdministration;

namespace AtithiSuite.API.Middleware;

public sealed class StatusCodeEnvelopeMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly RequestDelegate _next;

    public StatusCodeEnvelopeMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        await _next(context);

        if (context.Response.HasStarted ||
            !ShouldWriteEnvelope(context.Response.StatusCode) ||
            !string.IsNullOrWhiteSpace(context.Response.ContentType) ||
            ShouldSkip(context))
        {
            return;
        }

        var descriptor = FromStatusCode(context.Response.StatusCode, ApiErrorResponseFactory.CurrentTraceId(context));
        object response = CustomerApiEnvelopeFactory.Applies(context)
            ? CustomerApiEnvelopeFactory.FromApiError(context, descriptor.Response, descriptor.ErrorCode)
            : descriptor.Response;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions), context.RequestAborted);
    }

    public static ApiErrorDescriptor FromStatusCode(int statusCode, string traceId)
    {
        var (message, code) = statusCode switch
        {
            StatusCodes.Status401Unauthorized => ("Unauthorized.", ProductionErrorCodes.Unauthorized),
            StatusCodes.Status403Forbidden => ("Forbidden.", ProductionErrorCodes.Forbidden),
            StatusCodes.Status404NotFound => ("Not found.", ProductionErrorCodes.NotFound),
            StatusCodes.Status409Conflict => ("Conflict.", ProductionErrorCodes.ConcurrencyConflict),
            StatusCodes.Status422UnprocessableEntity => ("Validation failed.", ProductionErrorCodes.ValidationError),
            StatusCodes.Status429TooManyRequests => ("Too many requests.", ProductionErrorCodes.RateLimited),
            _ => ("Request failed.", ProductionErrorCodes.ValidationError)
        };

        return new ApiErrorDescriptor(
            statusCode,
            code,
            new ApiErrorResponse
            {
                Success = false,
                Message = message,
                Errors = [new ApiErrorDetail { Code = code }],
                TraceId = traceId
            });
    }

    private static bool ShouldWriteEnvelope(int statusCode) =>
        statusCode is StatusCodes.Status401Unauthorized
            or StatusCodes.Status403Forbidden
            or StatusCodes.Status404NotFound
            or StatusCodes.Status409Conflict
            or StatusCodes.Status422UnprocessableEntity
            or StatusCodes.Status429TooManyRequests;

    private static bool ShouldSkip(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/api/health") ||
        context.Request.Path.StartsWithSegments("/swagger") ||
        context.Request.Path.StartsWithSegments("/theme-assets");
}
