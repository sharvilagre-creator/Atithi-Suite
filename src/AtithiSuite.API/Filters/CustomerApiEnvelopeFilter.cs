using AtithiSuite.API.Middleware;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.SystemAdministration;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AtithiSuite.API.Filters;

public sealed class CustomerApiEnvelopeFilter : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (!CustomerApiEnvelopeFactory.Applies(context.HttpContext))
        {
            await next();
            return;
        }

        if (context.Result is ObjectResult objectResult)
        {
            objectResult.Value = Wrap(context.HttpContext, objectResult.Value, objectResult.StatusCode);
        }

        await next();
    }

    private static object? Wrap(HttpContext context, object? value, int? statusCode)
    {
        if (IsSuccessful(statusCode))
        {
            return IsAlreadySuccessEnvelope(value)
                ? value
                : CustomerApiEnvelopeFactory.Success(context, value);
        }

        return value switch
        {
            CustomerApiErrorResponse customerError => CustomerApiEnvelopeFactory.FillError(context, customerError, statusCode),
            ApiErrorResponse apiError => CustomerApiEnvelopeFactory.FromApiError(
                context,
                apiError,
                apiError.Errors.FirstOrDefault()?.Code ?? CustomerApiEnvelopeFactory.MessageCodeForStatus(statusCode)),
            _ => CustomerApiEnvelopeFactory.Error(
                context,
                ExtractMessage(value) ?? "Request failed.",
                CustomerApiEnvelopeFactory.MessageCodeForStatus(statusCode))
        };
    }

    private static bool IsSuccessful(int? statusCode) =>
        statusCode is null || statusCode < StatusCodes.Status400BadRequest;

    private static bool IsAlreadySuccessEnvelope(object? value) =>
        value is not null &&
        value.GetType().IsGenericType &&
        value.GetType().GetGenericTypeDefinition() == typeof(CustomerApiResponse<>);

    private static string? ExtractMessage(object? value)
    {
        if (value is null)
        {
            return null;
        }

        foreach (var propertyName in new[] { "Message", "message", "Error", "error" })
        {
            var property = value.GetType().GetProperty(propertyName);
            var message = property?.GetValue(value)?.ToString();
            if (!string.IsNullOrWhiteSpace(message))
            {
                return message;
            }
        }

        return null;
    }
}
