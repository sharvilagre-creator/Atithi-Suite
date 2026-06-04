using System.Security.Claims;
using AtithiSuite.API.Auth;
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
    [Authorize]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<MenuTranslationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveMenuTranslation(Guid menuId, [FromBody] MenuTranslationUpsertRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.SaveMenuTranslationAsync(menuId, request, cancellationToken));

    [HttpGet("localization/entity-translations")]
    [Authorize]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(EntityTranslationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEntityTranslation([FromQuery] EntityTranslationQuery query, CancellationToken cancellationToken)
    {
        var result = await _service.GetEntityTranslationAsync(query, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("localization/entity-translations")]
    [Authorize]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<EntityTranslationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveEntityTranslations([FromBody] EntityTranslationBatchUpsertRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.SaveEntityTranslationsAsync(request, cancellationToken));

    [HttpGet("localization/missing-translations")]
    [Authorize]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [EnableRateLimiting("SearchPolicy")]
    [ProducesResponseType(typeof(LocalizationPagedResult<MissingTranslationLogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMissingTranslations([FromQuery] MissingTranslationLogQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetMissingTranslationLogsAsync(query, cancellationToken));

    [HttpPost("localization/cache/invalidate")]
    [Authorize]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [EnableRateLimiting("BookingPolicy")]
    [ProducesResponseType(typeof(TranslationCacheInvalidationResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> InvalidateTranslationCache([FromBody] TranslationCacheInvalidationRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.InvalidateTranslationCacheAsync(request, CurrentUserId(), cancellationToken));

    private Guid? CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : null;
    }
}
