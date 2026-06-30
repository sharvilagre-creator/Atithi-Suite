using System.Diagnostics;
using System.Security.Claims;
using AtithiSuite.API.Middleware;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Middleware;

public sealed class RequestTelemetryMiddleware
{
    private const int ClientClosedRequestStatusCode = 499;

    private readonly RequestDelegate _next;
    private readonly ILogger<RequestTelemetryMiddleware> _logger;
    private readonly int _slowRequestThresholdMs;

    public RequestTelemetryMiddleware(RequestDelegate next, ILogger<RequestTelemetryMiddleware> logger, IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _slowRequestThresholdMs = int.TryParse(configuration["Monitoring:SlowRequestThresholdMs"], out var threshold) ? threshold : 1000;
    }

    public async Task InvokeAsync(HttpContext context, IProductionReadinessRepository repository)
    {
        var stopwatch = Stopwatch.StartNew();
        var persisted = false;

        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            stopwatch.Stop();
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = ClientClosedRequestStatusCode;
            }

            _logger.LogDebug(
                "API request cancelled by client {Method} {Path} TraceId={TraceId}",
                context.Request.Method,
                context.Request.Path,
                ApiErrorResponseFactory.CurrentTraceId(context));
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            await PersistErrorAsync(context, repository, stopwatch.ElapsedMilliseconds, StatusCodes.Status500InternalServerError, ApiErrorResponseFactory.GetErrorCode(ex), ex.Message, ex);
            persisted = true;
            throw;
        }
        finally
        {
            stopwatch.Stop();
            var elapsedMs = ToInt(stopwatch.ElapsedMilliseconds);
            var statusCode = context.Response.StatusCode;

            if (elapsedMs >= _slowRequestThresholdMs)
            {
                _logger.LogWarning(
                    "Slow API request {Method} {Path} responded {StatusCode} in {ElapsedMs}ms TraceId={TraceId}",
                    context.Request.Method,
                    context.Request.Path,
                    statusCode,
                    elapsedMs,
                    ApiErrorResponseFactory.CurrentTraceId(context));
            }

            if (!persisted && statusCode >= StatusCodes.Status400BadRequest && !IsClientClosedRequest(statusCode) && !ShouldSkip(context))
            {
                await PersistErrorAsync(
                    context,
                    repository,
                    stopwatch.ElapsedMilliseconds,
                    statusCode,
                    CodeForStatus(statusCode),
                    ReasonPhrases(statusCode),
                    exception: null);
            }
        }
    }

    private async Task PersistErrorAsync(HttpContext context, IProductionReadinessRepository repository, long elapsedMs, int statusCode, string errorCode, string message, Exception? exception)
    {
        if (ShouldSkip(context))
        {
            return;
        }

        try
        {
            await repository.InsertApiErrorLogAsync(new ApiErrorLogRecord
            {
                TraceId = ApiErrorResponseFactory.CurrentTraceId(context),
                UserId = ReadGuidClaim(context.User, ClaimTypes.NameIdentifier) ?? ReadGuidClaim(context.User, "sub"),
                CustomerAccountId = ReadGuidClaim(context.User, "customer_account_id"),
                HotelId = ReadHotelId(context),
                RequestPath = context.Request.Path.Value ?? string.Empty,
                HttpMethod = context.Request.Method,
                StatusCode = statusCode,
                ElapsedMs = ToInt(elapsedMs),
                ErrorCode = errorCode,
                ErrorMessage = message,
                ExceptionType = exception?.GetType().FullName,
                Exception = exception?.ToString()
            }, context.RequestAborted);
        }
        catch (Exception logException)
        {
            _logger.LogWarning(logException, "API error telemetry could not be persisted for {Method} {Path}", context.Request.Method, context.Request.Path);
        }
    }

    private static bool ShouldSkip(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/api/health") ||
        context.Request.Path.StartsWithSegments("/swagger") ||
        context.Request.Path.StartsWithSegments("/theme-assets");

    private static bool IsClientClosedRequest(int statusCode) => statusCode == ClientClosedRequestStatusCode;

    private static Guid? ReadHotelId(HttpContext context)
    {
        foreach (var key in new[] { "hotelId", "HotelId" })
        {
            if (context.Request.RouteValues.TryGetValue(key, out var routeValue) && Guid.TryParse(routeValue?.ToString(), out var routeHotelId))
            {
                return routeHotelId;
            }

            if (context.Request.Query.TryGetValue(key, out var queryValue) && Guid.TryParse(queryValue.ToString(), out var queryHotelId))
            {
                return queryHotelId;
            }
        }

        return ReadGuidClaim(context.User, "hotel_id");
    }

    private static Guid? ReadGuidClaim(ClaimsPrincipal user, string claimType)
    {
        var raw = user.FindFirstValue(claimType);
        return Guid.TryParse(raw, out var value) ? value : null;
    }

    private static int ToInt(long value) => value > int.MaxValue ? int.MaxValue : (int)value;

    private static string CodeForStatus(int statusCode) =>
        statusCode switch
        {
            StatusCodes.Status401Unauthorized => AtithiSuite.Application.DTOs.SystemAdministration.ProductionErrorCodes.Unauthorized,
            StatusCodes.Status403Forbidden => AtithiSuite.Application.DTOs.SystemAdministration.ProductionErrorCodes.Forbidden,
            StatusCodes.Status404NotFound => AtithiSuite.Application.DTOs.SystemAdministration.ProductionErrorCodes.NotFound,
            StatusCodes.Status409Conflict => AtithiSuite.Application.DTOs.SystemAdministration.ProductionErrorCodes.ConcurrencyConflict,
            StatusCodes.Status422UnprocessableEntity => AtithiSuite.Application.DTOs.SystemAdministration.ProductionErrorCodes.ValidationError,
            StatusCodes.Status429TooManyRequests => AtithiSuite.Application.DTOs.SystemAdministration.ProductionErrorCodes.RateLimited,
            _ => statusCode >= 500
                ? AtithiSuite.Application.DTOs.SystemAdministration.ProductionErrorCodes.UnexpectedError
                : AtithiSuite.Application.DTOs.SystemAdministration.ProductionErrorCodes.ValidationError
        };

    private static string ReasonPhrases(int statusCode) =>
        statusCode switch
        {
            StatusCodes.Status401Unauthorized => "Unauthorized.",
            StatusCodes.Status403Forbidden => "Forbidden.",
            StatusCodes.Status404NotFound => "Not found.",
            StatusCodes.Status409Conflict => "Conflict.",
            StatusCodes.Status422UnprocessableEntity => "Validation failed.",
            StatusCodes.Status429TooManyRequests => "Too many requests.",
            _ => statusCode >= 500 ? "An unexpected error occurred." : "Request failed."
        };
}
