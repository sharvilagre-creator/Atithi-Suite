using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.SystemAdministration;

namespace AtithiSuite.API.Middleware;

public static class CustomerApiEnvelopeFactory
{
    public static bool Applies(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/api/v1/public") ||
        context.Request.Path.StartsWithSegments("/api/v1/customer") ||
        context.Request.Path.StartsWithSegments("/api/v1/mobile");

    public static CustomerApiResponse<object?> Success(HttpContext context, object? data) => new()
    {
        Success = true,
        MessageCode = "OK",
        Data = data,
        TraceId = ApiErrorResponseFactory.CurrentTraceId(context)
    };

    public static CustomerApiErrorResponse Error(HttpContext context, string message, string messageCode, IDictionary<string, string[]>? errors = null) => new()
    {
        Success = false,
        Message = string.IsNullOrWhiteSpace(message) ? "Request failed." : message,
        MessageCode = messageCode,
        Errors = errors?.ToDictionary(x => x.Key, x => x.Value) ?? new(),
        TraceId = ApiErrorResponseFactory.CurrentTraceId(context)
    };

    public static CustomerApiErrorResponse FromException(HttpContext context, Exception exception, bool includeDiagnostics)
    {
        var descriptor = ApiErrorResponseFactory.FromException(exception, ApiErrorResponseFactory.CurrentTraceId(context), includeDiagnostics);
        return FromApiError(context, descriptor.Response, descriptor.ErrorCode);
    }

    public static CustomerApiErrorResponse FromApiError(HttpContext context, ApiErrorResponse response, string messageCode)
    {
        var errors = response.Errors
            .Where(error => !string.IsNullOrWhiteSpace(error.Field))
            .GroupBy(error => error.Field!)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => string.IsNullOrWhiteSpace(error.Code) ? response.Message : error.Code).ToArray());

        return new CustomerApiErrorResponse
        {
            Success = false,
            Message = response.Message,
            MessageCode = messageCode,
            Errors = errors,
            TraceId = string.IsNullOrWhiteSpace(response.TraceId) ? ApiErrorResponseFactory.CurrentTraceId(context) : response.TraceId
        };
    }

    public static CustomerApiErrorResponse FromStatusCode(HttpContext context, int statusCode)
    {
        var descriptor = StatusCodeEnvelopeMiddleware.FromStatusCode(statusCode, ApiErrorResponseFactory.CurrentTraceId(context));
        return FromApiError(context, descriptor.Response, descriptor.ErrorCode);
    }

    public static CustomerApiErrorResponse FillError(HttpContext context, CustomerApiErrorResponse response, int? statusCode)
    {
        response.Success = false;
        response.TraceId ??= ApiErrorResponseFactory.CurrentTraceId(context);
        if (string.IsNullOrWhiteSpace(response.MessageCode))
        {
            response.MessageCode = MessageCodeForStatus(statusCode);
        }

        return response;
    }

    public static string MessageCodeForStatus(int? statusCode) =>
        statusCode switch
        {
            StatusCodes.Status400BadRequest => ProductionErrorCodes.ValidationError,
            StatusCodes.Status401Unauthorized => ProductionErrorCodes.Unauthorized,
            StatusCodes.Status403Forbidden => ProductionErrorCodes.Forbidden,
            StatusCodes.Status404NotFound => ProductionErrorCodes.NotFound,
            StatusCodes.Status409Conflict => ProductionErrorCodes.ConcurrencyConflict,
            StatusCodes.Status413PayloadTooLarge => ProductionErrorCodes.ValidationError,
            StatusCodes.Status415UnsupportedMediaType => ProductionErrorCodes.ValidationError,
            StatusCodes.Status422UnprocessableEntity => ProductionErrorCodes.ValidationError,
            StatusCodes.Status429TooManyRequests => ProductionErrorCodes.RateLimited,
            >= StatusCodes.Status500InternalServerError => ProductionErrorCodes.UnexpectedError,
            _ => ProductionErrorCodes.ValidationError
        };
}
