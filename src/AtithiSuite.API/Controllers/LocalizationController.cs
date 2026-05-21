using System.Security.Claims;
using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Services.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class LocalizationController : ControllerBase
{
    private readonly ILocalizationService _service;

    public LocalizationController(ILocalizationService service) => _service = service;

    [HttpGet("localization/languages")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<SupportedLanguageDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLanguages(CancellationToken cancellationToken) =>
        Ok(await _service.GetSupportedLanguagesAsync(cancellationToken: cancellationToken));

    [HttpGet("localization/menus")]
    [Authorize]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<MenuTranslationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMenus([FromQuery] string languageCode = "en-IN", CancellationToken cancellationToken = default) =>
        Ok(await _service.GetMenuTranslationsAsync(languageCode, cancellationToken));

    [HttpPut("localization/menus/{menuId:guid}")]
    [Authorize(Roles = RoomSetupAuthorization.SetupRoles)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<MenuTranslationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveMenuTranslation(Guid menuId, [FromBody] MenuTranslationUpsertRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.SaveMenuTranslationAsync(menuId, request, cancellationToken));

    [HttpGet("users/me/language")]
    [Authorize]
    [ProducesResponseType(typeof(LanguagePreferenceResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyUserLanguage(CancellationToken cancellationToken) =>
        Ok(await _service.GetUserLanguagePreferenceAsync(CurrentUserId(), cancellationToken));

    [HttpPut("users/me/language")]
    [Authorize]
    [ProducesResponseType(typeof(LanguagePreferenceResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveMyUserLanguage([FromBody] UpdateLanguagePreferenceRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.SaveUserLanguagePreferenceAsync(CurrentUserId(), request.LanguageCode, cancellationToken));

    [HttpGet("customer/me/language")]
    [Authorize(Policy = "customer.self-service")]
    [ProducesResponseType(typeof(LanguagePreferenceResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyCustomerLanguage(CancellationToken cancellationToken)
    {
        var customerAccountId = CurrentCustomerAccountId();
        if (customerAccountId == Guid.Empty)
        {
            return BadRequest(new ApiMessageResponse<object>
            {
                Success = false,
                MessageCode = "CUSTOMER_ACCOUNT_MISSING",
                Message = "Customer account identity is missing."
            });
        }

        return Ok(await _service.GetCustomerLanguagePreferenceAsync(customerAccountId, cancellationToken));
    }

    [HttpPut("customer/me/language")]
    [Authorize(Policy = "customer.self-service")]
    [ProducesResponseType(typeof(LanguagePreferenceResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveMyCustomerLanguage([FromBody] UpdateLanguagePreferenceRequest request, CancellationToken cancellationToken)
    {
        var customerAccountId = CurrentCustomerAccountId();
        if (customerAccountId == Guid.Empty)
        {
            return BadRequest(new ApiMessageResponse<object>
            {
                Success = false,
                MessageCode = "CUSTOMER_ACCOUNT_MISSING",
                Message = "Customer account identity is missing."
            });
        }

        return Ok(await _service.SaveCustomerLanguagePreferenceAsync(customerAccountId, request.LanguageCode, cancellationToken));
    }

    [HttpGet("localization/missing-translations")]
    [Authorize(Roles = RoomSetupAuthorization.SetupRoles)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(LocalizationPagedResult<MissingTranslationLogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMissingTranslations([FromQuery] MissingTranslationLogQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetMissingTranslationLogsAsync(query, cancellationToken));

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
}
