using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using AtithiSuite.Application.DTOs.SystemAdministration;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AtithiSuite.API.Middleware;

public static class ApiErrorResponseFactory
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static ApiErrorResponse FromModelState(ModelStateDictionary modelState, string traceId)
    {
        var errors = modelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Select(entry => new ApiErrorDetail
            {
                Code = ProductionErrorCodes.ValidationError,
                Field = string.IsNullOrWhiteSpace(entry.Key) ? null : entry.Key
            })
            .ToList();

        return new ApiErrorResponse
        {
            Success = false,
            Message = "Validation failed.",
            Errors = errors,
            TraceId = traceId
        };
    }

    public static ApiErrorDescriptor FromException(Exception exception, string traceId, bool includeDiagnostics = false)
    {
        var statusCode = GetStatusCode(exception);
        var code = GetErrorCode(exception);
        var errors = ExtractValidationDetails(exception, code);
        var message = includeDiagnostics && statusCode >= StatusCodes.Status500InternalServerError
            ? exception.ToString()
            : exception.Message;

        if (string.IsNullOrWhiteSpace(message) || statusCode >= StatusCodes.Status500InternalServerError && !includeDiagnostics)
        {
            message = "An unexpected error occurred.";
        }

        return new ApiErrorDescriptor(
            statusCode,
            code,
            new ApiErrorResponse
            {
                Success = false,
                Message = message,
                Errors = errors.Count == 0 ? [new ApiErrorDetail { Code = code }] : errors,
                TraceId = traceId
            });
    }

    public static int GetStatusCode(Exception exception)
    {
        var typeName = exception.GetType().Name;
        if (exception is UnauthorizedAccessException || typeName.Contains("Forbidden", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCodes.Status403Forbidden;
        }

        if (exception is KeyNotFoundException || typeName.Contains("NotFound", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCodes.Status404NotFound;
        }

        if (typeName.Contains("Validation", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCodes.Status400BadRequest;
        }

        if (IsBusinessValidation(exception))
        {
            return StatusCodes.Status400BadRequest;
        }

        if (typeName.Contains("Conflict", StringComparison.OrdinalIgnoreCase) ||
            typeName.Contains("Concurrency", StringComparison.OrdinalIgnoreCase) ||
            IsSqlConcurrencyException(exception) ||
            IsIdempotencyConflict(exception) ||
            IsDuplicateSqlException(exception) ||
            IsDuplicateMessage(exception) ||
            IsBusinessConflict(exception))
        {
            return StatusCodes.Status409Conflict;
        }

        return StatusCodes.Status500InternalServerError;
    }

    public static string GetErrorCode(Exception exception)
    {
        var name = exception.GetType().Name;
        var message = exception.Message;
        var joined = $"{name} {message}";

        if (exception is UnauthorizedAccessException || name.Contains("Forbidden", StringComparison.OrdinalIgnoreCase))
        {
            return ProductionErrorCodes.Forbidden;
        }

        if (exception is KeyNotFoundException || name.Contains("NotFound", StringComparison.OrdinalIgnoreCase))
        {
            return ProductionErrorCodes.NotFound;
        }

        if (IsDuplicateSqlException(exception) || IsDuplicateMessage(exception))
        {
            return ProductionErrorCodes.DuplicateRecord;
        }

        if (name.Contains("Conflict", StringComparison.OrdinalIgnoreCase) ||
            joined.Contains("rowversion", StringComparison.OrdinalIgnoreCase) ||
            joined.Contains("updated by another user", StringComparison.OrdinalIgnoreCase) ||
            joined.Contains("idempotency", StringComparison.OrdinalIgnoreCase) ||
            IsSqlConcurrencyException(exception) ||
            IsIdempotencyConflict(exception) ||
            joined.Contains("concurrency", StringComparison.OrdinalIgnoreCase))
        {
            return ProductionErrorCodes.ConcurrencyConflict;
        }

        if (joined.Contains("room", StringComparison.OrdinalIgnoreCase) &&
            (joined.Contains("available", StringComparison.OrdinalIgnoreCase) || joined.Contains("assign", StringComparison.OrdinalIgnoreCase)))
        {
            return ProductionErrorCodes.RoomNotAvailable;
        }

        if (joined.Contains("payment", StringComparison.OrdinalIgnoreCase))
        {
            return ProductionErrorCodes.PaymentFailed;
        }

        if (joined.Contains("not cancellable", StringComparison.OrdinalIgnoreCase) || joined.Contains("does not allow cancellation", StringComparison.OrdinalIgnoreCase))
        {
            return ProductionErrorCodes.BookingNotCancellable;
        }

        if (joined.Contains("status", StringComparison.OrdinalIgnoreCase) && joined.Contains("cannot", StringComparison.OrdinalIgnoreCase))
        {
            return ProductionErrorCodes.InvalidStatusTransition;
        }

        if (joined.Contains("rate", StringComparison.OrdinalIgnoreCase) && joined.Contains("not", StringComparison.OrdinalIgnoreCase))
        {
            return ProductionErrorCodes.RateNotConfigured;
        }

        if (joined.Contains("inventory", StringComparison.OrdinalIgnoreCase) && joined.Contains("not", StringComparison.OrdinalIgnoreCase))
        {
            return ProductionErrorCodes.InventoryNotConfigured;
        }

        return name.Contains("Validation", StringComparison.OrdinalIgnoreCase)
            ? ProductionErrorCodes.ValidationError
            : ProductionErrorCodes.UnexpectedError;
    }

    public static Task WriteAsync(HttpContext context, int statusCode, string message, string code)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var response = new ApiErrorResponse
        {
            Success = false,
            Message = message,
            Errors = [new ApiErrorDetail { Code = code }],
            TraceId = CurrentTraceId(context)
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }

    public static string CurrentTraceId(HttpContext context) =>
        Activity.Current?.Id ?? context.TraceIdentifier;

    private static List<ApiErrorDetail> ExtractValidationDetails(Exception exception, string fallbackCode)
    {
        var errorsProperty = exception.GetType().GetProperty("Errors", BindingFlags.Instance | BindingFlags.Public);
        if (errorsProperty?.GetValue(exception) is not System.Collections.IEnumerable values)
        {
            return [];
        }

        var details = new List<ApiErrorDetail>();
        foreach (var item in values)
        {
            if (item is KeyValuePair<string, string[]> typed)
            {
                details.Add(new ApiErrorDetail { Code = fallbackCode, Field = typed.Key });
                continue;
            }

            var key = item.GetType().GetProperty("Key")?.GetValue(item)?.ToString();
            if (!string.IsNullOrWhiteSpace(key))
            {
                details.Add(new ApiErrorDetail { Code = fallbackCode, Field = key });
            }
        }

        return details;
    }

    private static bool IsDuplicateSqlException(Exception exception)
    {
        if (exception.GetType().FullName?.Contains("SqlException", StringComparison.OrdinalIgnoreCase) != true)
        {
            return false;
        }

        var number = exception.GetType().GetProperty("Number")?.GetValue(exception);
        return number is 2601 or 2627;
    }

    private static bool IsSqlConcurrencyException(Exception exception)
    {
        if (exception.GetType().FullName?.Contains("SqlException", StringComparison.OrdinalIgnoreCase) != true)
        {
            return false;
        }

        var number = exception.GetType().GetProperty("Number")?.GetValue(exception);
        return number is 1205 or -2 or 51070 or 51071 or 51072 or 51073 or 51080;
    }

    private static bool IsIdempotencyConflict(Exception exception)
    {
        var joined = $"{exception.GetType().Name} {exception.Message}";
        return joined.Contains("idempotency key", StringComparison.OrdinalIgnoreCase) ||
            joined.Contains("idempotent replay", StringComparison.OrdinalIgnoreCase) ||
            joined.Contains("IdempotencyRecords", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsDuplicateMessage(Exception exception)
    {
        var joined = $"{exception.GetType().Name} {exception.Message}";
        return joined.Contains("duplicate", StringComparison.OrdinalIgnoreCase) ||
            joined.Contains("already exists", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsBusinessConflict(Exception exception)
    {
        var joined = $"{exception.GetType().Name} {exception.Message}";
        return joined.Contains("room", StringComparison.OrdinalIgnoreCase) && joined.Contains("available", StringComparison.OrdinalIgnoreCase) ||
            joined.Contains("not cancellable", StringComparison.OrdinalIgnoreCase) ||
            joined.Contains("does not allow cancellation", StringComparison.OrdinalIgnoreCase) ||
            joined.Contains("status", StringComparison.OrdinalIgnoreCase) && joined.Contains("cannot", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsBusinessValidation(Exception exception)
    {
        var joined = $"{exception.GetType().Name} {exception.Message}";
        return joined.Contains("payment", StringComparison.OrdinalIgnoreCase) ||
            joined.Contains("rate", StringComparison.OrdinalIgnoreCase) && joined.Contains("not", StringComparison.OrdinalIgnoreCase) ||
            joined.Contains("inventory", StringComparison.OrdinalIgnoreCase) && joined.Contains("not", StringComparison.OrdinalIgnoreCase);
    }
}

public sealed record ApiErrorDescriptor(int StatusCode, string ErrorCode, ApiErrorResponse Response);
