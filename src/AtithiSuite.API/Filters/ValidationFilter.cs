using System.Globalization;
using System.Resources;
using System.Text.Json;
using AtithiSuite.API.Middleware;
using AtithiSuite.API.Resources;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services.Localization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AtithiSuite.API.Filters;

public class ValidationFilter : IActionFilter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly ResourceManager ResourceManager = new(
        "AtithiSuite.API.Resources.ValidationMessages",
        typeof(ValidationMessages).Assembly);
    private static readonly IReadOnlyDictionary<string, string> MarathiFallbacks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["ValidationFailed"] = "\u092A\u0921\u0924\u093E\u0933\u0923\u0940 \u0905\u092F\u0936\u0938\u094D\u0935\u0940 \u091D\u093E\u0932\u0940.",
        ["Required"] = "\u0939\u0947 \u092B\u0940\u0932\u094D\u0921 \u0906\u0935\u0936\u094D\u092F\u0915 \u0906\u0939\u0947.",
        ["InvalidEmail"] = "\u092F\u094B\u0917\u094D\u092F \u0908\u092E\u0947\u0932 \u092A\u0924\u094D\u0924\u093E \u092A\u094D\u0930\u0935\u093F\u0937\u094D\u091F \u0915\u0930\u093E.",
        ["InvalidValue"] = "\u0905\u0935\u0948\u0927 \u092E\u0942\u0932\u094D\u092F.",
        ["PasswordTooShort"] = "\u092A\u093E\u0938\u0935\u0930\u094D\u0921 \u0916\u0942\u092A \u0932\u0939\u093E\u0928 \u0906\u0939\u0947."
    };

    private readonly ILocalizedMessageService _localizedMessages;

    public ValidationFilter(ILocalizedMessageService localizedMessages) => _localizedMessages = localizedMessages;

    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            var culture = ResolveRequestCulture(context.HttpContext);
            var validationMessage = Localize(_localizedMessages.ResolveMessageCode(ProductionErrorCodes.ValidationError), culture);
            var validationErrors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .SelectMany(entry => entry.Value!.Errors.Select(error => ToErrorDetail(entry.Key, error.ErrorMessage, culture)))
                .ToList();

            object response = CustomerApiEnvelopeFactory.Applies(context.HttpContext)
                ? CustomerApiEnvelopeFactory.Error(
                    context.HttpContext,
                    validationMessage,
                    ProductionErrorCodes.ValidationError,
                    validationErrors
                        .GroupBy(error => string.IsNullOrWhiteSpace(error.Field) ? "request" : error.Field!)
                        .ToDictionary(
                            group => group.Key,
                            group => group.Select(error => string.IsNullOrWhiteSpace(error.Message) ? validationMessage : error.Message!).ToArray()))
                : new ApiErrorResponse
                {
                    Success = false,
                    Message = validationMessage,
                    Errors = validationErrors.Count == 0
                        ? [new ApiErrorDetail { Code = ProductionErrorCodes.ValidationError, Message = validationMessage }]
                        : validationErrors,
                    TraceId = ApiErrorResponseFactory.CurrentTraceId(context.HttpContext)
                };
            var json = JsonSerializer.Serialize(response, JsonOptions);

            context.Result = new ContentResult
            {
                Content = json,
                ContentType = "application/json",
                StatusCode = ValidationStatusCode(context.HttpContext)
            };
        }
    }

    public void OnActionExecuted(ActionExecutedContext context) { }

    private static int ValidationStatusCode(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/api/v1/property", StringComparison.OrdinalIgnoreCase)
            ? StatusCodes.Status400BadRequest
            : StatusCodes.Status422UnprocessableEntity;

    private ApiErrorDetail ToErrorDetail(string fieldName, string? message, CultureInfo culture)
    {
        var descriptor = _localizedMessages.ResolveValidationMessage(fieldName, message);
        return new ApiErrorDetail
        {
            Code = descriptor.MessageCode,
            Field = string.IsNullOrWhiteSpace(fieldName) ? null : fieldName,
            Message = Localize(descriptor, culture)
        };
    }

    private static CultureInfo ResolveRequestCulture(HttpContext context) =>
        NormalizeHeaderCulture(context.Request.Headers.AcceptLanguage.ToString()) ??
        context.Features.Get<IRequestCultureFeature>()?.RequestCulture.UICulture ??
        CultureInfo.CurrentUICulture;

    private static CultureInfo? NormalizeHeaderCulture(string? acceptLanguage)
    {
        if (string.IsNullOrWhiteSpace(acceptLanguage))
        {
            return null;
        }

        var normalized = acceptLanguage.Trim().ToLowerInvariant();
        return normalized.StartsWith("mr", StringComparison.OrdinalIgnoreCase) || normalized.Contains(",mr", StringComparison.OrdinalIgnoreCase)
            ? CultureInfo.GetCultureInfo("mr-IN")
            : normalized.StartsWith("en", StringComparison.OrdinalIgnoreCase) || normalized.Contains(",en", StringComparison.OrdinalIgnoreCase)
                ? CultureInfo.GetCultureInfo("en-IN")
                : null;
    }

    private static string Localize(LocalizedMessageDescriptor descriptor, CultureInfo culture)
    {
        var localized = ResourceManager.GetString(descriptor.ResourceKey, culture);
        if (culture.Name.Equals("mr-IN", StringComparison.OrdinalIgnoreCase) &&
            (string.IsNullOrWhiteSpace(localized) || localized.Equals(descriptor.DefaultMessage, StringComparison.Ordinal)))
        {
            return MarathiFallbacks.TryGetValue(descriptor.ResourceKey, out var fallback) ? fallback : descriptor.DefaultMessage;
        }

        return string.IsNullOrWhiteSpace(localized) ? descriptor.DefaultMessage : localized;
    }
}
