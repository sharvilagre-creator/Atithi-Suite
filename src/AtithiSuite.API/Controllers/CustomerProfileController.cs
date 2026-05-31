using System.Security.Claims;
using System.Globalization;
using System.Resources;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Resources;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Services.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/customer/profile")]
[Authorize(Policy = "customer.self-service")]
public sealed class CustomerProfileController : ControllerBase
{
    private static readonly ResourceManager SharedResourceManager = new(
        "AtithiSuite.API.Resources.SharedResource",
        typeof(SharedResource).Assembly);
    private static readonly IReadOnlyDictionary<string, string> MarathiFallbacks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["CustomerAccountMissing"] = "\u0917\u094D\u0930\u093E\u0939\u0915 \u0913\u0933\u0916 \u0909\u092A\u0932\u092C\u094D\u0927 \u0928\u093E\u0939\u0940."
    };

    private readonly ICustomerProfileService _service;
    private readonly ILocalizationService _localization;
    private readonly ILocalizedMessageService _localizedMessages;

    public CustomerProfileController(
        ICustomerProfileService service,
        ILocalizationService localization,
        ILocalizedMessageService localizedMessages)
    {
        _service = service;
        _localization = localization;
        _localizedMessages = localizedMessages;
    }

    [HttpGet]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        Ok(await _service.GetProfileAsync(CurrentUserId(), cancellationToken));

    [HttpPut]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update([FromBody] CustomerProfileUpdateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.UpdateProfileAsync(request, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpPut("/api/v1/customer/language")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateLanguage([FromBody] CustomerLanguageUpdateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.UpdateLanguageAsync(request, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    [HttpGet("/api/v1/customer/me/language")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerApiResponse<LanguagePreferenceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetLanguagePreference(CancellationToken cancellationToken)
    {
        var customerAccountId = CurrentCustomerAccountId();
        if (customerAccountId == Guid.Empty)
        {
            return MissingCustomerAccount();
        }

        return Ok(await _localization.GetCustomerLanguagePreferenceAsync(customerAccountId, cancellationToken));
    }

    [HttpPut("/api/v1/customer/me/language")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerApiResponse<LanguagePreferenceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateLanguagePreference([FromBody] UpdateLanguagePreferenceRequest request, CancellationToken cancellationToken)
    {
        var customerAccountId = CurrentCustomerAccountId();
        if (customerAccountId == Guid.Empty)
        {
            return MissingCustomerAccount();
        }

        return Ok(await _localization.SaveCustomerLanguagePreferenceAsync(customerAccountId, request.LanguageCode, cancellationToken));
    }

    [HttpGet("/api/v1/customer/notification-preferences")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerNotificationPreferencesDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> NotificationPreferences(CancellationToken cancellationToken) =>
        Ok(await _service.GetNotificationPreferencesAsync(CurrentUserId(), cancellationToken));

    [HttpPut("/api/v1/customer/notification-preferences")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerNotificationPreferencesDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateNotificationPreferences([FromBody] CustomerNotificationPreferencesDto request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.UpdateNotificationPreferencesAsync(request, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }

    private Guid CurrentCustomerAccountId()
    {
        var value = User.FindFirstValue("customer_account_id");
        return Guid.TryParse(value, out var customerAccountId) ? customerAccountId : Guid.Empty;
    }

    private IActionResult MissingCustomerAccount()
    {
        var descriptor = _localizedMessages.ResolveMessageCode("CUSTOMER_ACCOUNT_MISSING");
        var culture = ResolveRequestCulture();
        var localized = SharedResourceManager.GetString(descriptor.ResourceKey, culture);
        return BadRequest(new CustomerApiErrorResponse
        {
            Success = false,
            MessageCode = descriptor.MessageCode,
            Message = Localize(descriptor, localized, culture)
        });
    }

    private static string Localize(LocalizedMessageDescriptor descriptor, string? localized, CultureInfo culture)
    {
        if (culture.Name.Equals("mr-IN", StringComparison.OrdinalIgnoreCase) &&
            (string.IsNullOrWhiteSpace(localized) || localized.Equals(descriptor.DefaultMessage, StringComparison.Ordinal)))
        {
            return MarathiFallbacks.TryGetValue(descriptor.ResourceKey, out var fallback) ? fallback : descriptor.DefaultMessage;
        }

        return string.IsNullOrWhiteSpace(localized) ? descriptor.DefaultMessage : localized;
    }

    private CultureInfo ResolveRequestCulture()
    {
        var acceptLanguage = Request.Headers.AcceptLanguage.ToString();
        if (!string.IsNullOrWhiteSpace(acceptLanguage))
        {
            var normalized = acceptLanguage.Trim().ToLowerInvariant();
            if (normalized.StartsWith("mr", StringComparison.OrdinalIgnoreCase) || normalized.Contains(",mr", StringComparison.OrdinalIgnoreCase))
            {
                return CultureInfo.GetCultureInfo("mr-IN");
            }

            if (normalized.StartsWith("en", StringComparison.OrdinalIgnoreCase) || normalized.Contains(",en", StringComparison.OrdinalIgnoreCase))
            {
                return CultureInfo.GetCultureInfo("en-IN");
            }
        }

        return HttpContext.Features.Get<IRequestCultureFeature>()?.RequestCulture.UICulture ?? CultureInfo.CurrentUICulture;
    }
}
