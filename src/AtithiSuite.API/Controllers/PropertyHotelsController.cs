using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Application.DTOs.Hotel;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/property")]
[Authorize]
[RequirePermission(ProductionPermissions.HotelView)]
public sealed class PropertyHotelsController : ControllerBase
{
    private readonly IHotelPropertyManagementService _hotels;
    private readonly IHotelOperationalSettingsService _operationalSettings;
    private readonly IHotelBookingPolicySettingsService _bookingPolicySettings;
    private readonly ILocalizationService _localizationService;
    private readonly IIdentityAccessRepository _identityAccess;

    public PropertyHotelsController(
        IHotelPropertyManagementService hotels,
        IHotelOperationalSettingsService operationalSettings,
        IHotelBookingPolicySettingsService bookingPolicySettings,
        ILocalizationService localizationService,
        IIdentityAccessRepository identityAccess)
    {
        _hotels = hotels;
        _operationalSettings = operationalSettings;
        _bookingPolicySettings = bookingPolicySettings;
        _localizationService = localizationService;
        _identityAccess = identityAccess;
    }

    [HttpGet("hotels")]
    public async Task<IActionResult> GetHotels([FromQuery] HotelPropertyListQuery query, CancellationToken cancellationToken)
    {
        var result = await _hotels.GetHotelsAsync(query, CurrentUserId, CanManageAll, cancellationToken);
        return Ok(result);
    }

    [HttpGet("hotels/{hotelId:guid}")]
    public async Task<IActionResult> GetHotel(Guid hotelId, CancellationToken cancellationToken)
    {
        var result = await _hotels.GetHotelAsync(hotelId, CurrentUserId, CanManageAll, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("hotels")]
    [RequirePermission(ProductionPermissions.HotelCreate)]
    public async Task<IActionResult> CreateHotel([FromBody] CreateHotelWizardRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _hotels.CreateHotelAsync(request, CurrentUserId, cancellationToken);
            return CreatedAtAction(nameof(GetHotels), new { id = created.HotelId }, created);
        }
        catch (HotelPropertyConflictException ex)
        {
            return Conflict(ToError(ex));
        }
    }

    [HttpPut("hotels/{hotelId:guid}")]
    public async Task<IActionResult> UpdateHotel(Guid hotelId, [FromBody] CreateHotelWizardRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var access = await BuildHotelUpdateAccessAsync(cancellationToken);
            if (!access.CanEditAny)
            {
                return Forbid();
            }

            var updated = await _hotels.UpdateHotelAsync(hotelId, request, CurrentUserId, access, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (HotelPropertyConflictException ex)
        {
            return Conflict(ToError(ex));
        }
    }

    [HttpPost("hotels/{hotelId:guid}/activate")]
    [RequirePermission(ProductionPermissions.HotelLifecycleManage)]
    public async Task<IActionResult> Activate(Guid hotelId, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _hotels.ActivateAsync(hotelId, CurrentUserId, CanManageAll, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (HotelPropertyValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPost("hotels/{hotelId:guid}/inactivate")]
    [RequirePermission(ProductionPermissions.HotelLifecycleManage)]
    public async Task<IActionResult> Inactivate(Guid hotelId, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _hotels.InactivateAsync(hotelId, CurrentUserId, CanManageAll, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (HotelPropertyValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPost("hotels/{hotelId:guid}/set-default")]
    [RequirePermission(ProductionPermissions.HotelLifecycleManage)]
    public async Task<IActionResult> SetDefault(Guid hotelId, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _hotels.SetDefaultAsync(hotelId, CurrentUserId, CanManageAll, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (HotelPropertyValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("hotels/{hotelId:guid}")]
    [RequirePermission(ProductionPermissions.HotelDelete)]
    public async Task<IActionResult> SoftDelete(Guid hotelId, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _hotels.SoftDeleteAsync(hotelId, CurrentUserId, CanManageAll, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (HotelPropertyValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpGet("/api/v1/hotels/{hotelId:guid}/content-translations")]
    [HttpGet("hotels/{hotelId:guid}/content-translations")]
    [ProducesResponseType(typeof(HotelContentTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHotelContentTranslation(Guid hotelId, [FromQuery] string languageCode = "en-IN", CancellationToken cancellationToken = default)
    {
        var result = await _localizationService.GetHotelContentTranslationAsync(hotelId, languageCode, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("/api/v1/hotels/{hotelId:guid}/content-translations")]
    [HttpPut("hotels/{hotelId:guid}/content-translations")]
    [RequirePermission(ProductionPermissions.HotelMediaEdit)]
    [ProducesResponseType(typeof(HotelContentTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveHotelContentTranslation(Guid hotelId, [FromBody] HotelContentTranslationUpsertRequest request, CancellationToken cancellationToken)
    {
        var result = await _localizationService.SaveHotelContentTranslationAsync(hotelId, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("hotel-operational-settings")]
    public async Task<IActionResult> GetOperationalSettings([FromQuery] HotelOperationalSettingsListQuery query, CancellationToken cancellationToken)
    {
        var result = await _operationalSettings.GetSettingsAsync(query, CurrentUserId, CanManageAll, cancellationToken);
        return Ok(result);
    }

    [HttpGet("hotel-operational-settings/{id:guid}")]
    public async Task<IActionResult> GetOperationalSetting(Guid id, CancellationToken cancellationToken)
    {
        var result = await _operationalSettings.GetSettingAsync(id, CurrentUserId, CanManageAll, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("hotel-operational-settings")]
    [RequirePermission(ProductionPermissions.HotelOperationsEdit)]
    public async Task<IActionResult> CreateOperationalSetting([FromBody] UpsertHotelOperationalSettingsRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _operationalSettings.CreateSettingAsync(request, CurrentUserId, CanManageAll, cancellationToken);
            return created is null ? NotFound() : CreatedAtAction(nameof(GetOperationalSetting), new { id = created.Id }, created);
        }
        catch (HotelPropertyConflictException ex)
        {
            return Conflict(ToError(ex));
        }
    }

    [HttpPut("hotel-operational-settings/{id:guid}")]
    [RequirePermission(ProductionPermissions.HotelOperationsEdit)]
    public async Task<IActionResult> UpdateOperationalSetting(Guid id, [FromBody] UpsertHotelOperationalSettingsRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _operationalSettings.UpdateSettingAsync(id, request, CurrentUserId, CanManageAll, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (HotelPropertyConflictException ex)
        {
            return Conflict(ToError(ex));
        }
    }

    [HttpDelete("hotel-operational-settings/{id:guid}")]
    [RequirePermission(ProductionPermissions.HotelLifecycleManage)]
    public async Task<IActionResult> DeleteOperationalSetting(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await _operationalSettings.DeleteSettingAsync(id, CurrentUserId, CanManageAll, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("hotel-booking-policy-settings")]
    public async Task<IActionResult> GetBookingPolicySettings([FromQuery] HotelBookingPolicySettingsListQuery query, CancellationToken cancellationToken)
    {
        var result = await _bookingPolicySettings.GetSettingsAsync(query, CurrentUserId, CanManageAll, cancellationToken);
        return Ok(result);
    }

    [HttpGet("hotel-booking-policy-settings/{id:guid}")]
    public async Task<IActionResult> GetBookingPolicySetting(Guid id, CancellationToken cancellationToken)
    {
        var result = await _bookingPolicySettings.GetSettingAsync(id, CurrentUserId, CanManageAll, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("hotel-booking-policy-settings")]
    [RequirePermission(ProductionPermissions.HotelPolicyEdit)]
    public async Task<IActionResult> CreateBookingPolicySetting([FromBody] UpsertHotelBookingPolicySettingsRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _bookingPolicySettings.CreateSettingAsync(request, CurrentUserId, CanManageAll, cancellationToken);
            return created is null ? NotFound() : CreatedAtAction(nameof(GetBookingPolicySetting), new { id = created.Id }, created);
        }
        catch (HotelPropertyConflictException ex)
        {
            return Conflict(ToError(ex));
        }
    }

    [HttpPut("hotel-booking-policy-settings/{id:guid}")]
    [RequirePermission(ProductionPermissions.HotelPolicyEdit)]
    public async Task<IActionResult> UpdateBookingPolicySetting(Guid id, [FromBody] UpsertHotelBookingPolicySettingsRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _bookingPolicySettings.UpdateSettingAsync(id, request, CurrentUserId, CanManageAll, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (HotelPropertyConflictException ex)
        {
            return Conflict(ToError(ex));
        }
    }

    [HttpDelete("hotel-booking-policy-settings/{id:guid}")]
    [RequirePermission(ProductionPermissions.HotelLifecycleManage)]
    public async Task<IActionResult> DeleteBookingPolicySetting(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await _bookingPolicySettings.DeleteSettingAsync(id, CurrentUserId, CanManageAll, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("lookups/property-types")]
    public async Task<IActionResult> GetPropertyTypes(CancellationToken cancellationToken) =>
        Ok(await _hotels.GetPropertyTypesAsync(cancellationToken));

    [HttpGet("lookups/currencies")]
    public async Task<IActionResult> GetCurrencies(CancellationToken cancellationToken) =>
        Ok(await _hotels.GetCurrenciesAsync(cancellationToken));

    [HttpGet("lookups/time-zones")]
    public async Task<IActionResult> GetTimeZones(CancellationToken cancellationToken) =>
        Ok(await _hotels.GetTimeZonesAsync(cancellationToken));

    [HttpGet("lookups/payment-methods")]
    public async Task<IActionResult> GetPaymentMethods(CancellationToken cancellationToken) =>
        Ok(await _hotels.GetPaymentMethodsAsync(cancellationToken));

    [HttpGet("lookups/tax-profiles")]
    public async Task<IActionResult> GetTaxProfiles(CancellationToken cancellationToken) =>
        Ok(await _hotels.GetTaxProfilesAsync(cancellationToken));

    [HttpGet("lookups/cancellation-policies")]
    public async Task<IActionResult> GetCancellationPolicies(CancellationToken cancellationToken) =>
        Ok(await _hotels.GetCancellationPoliciesAsync(cancellationToken));

    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;

    private bool CanManageAll => User.IsInRole("Admin");

    private async Task<HotelPropertyUpdateAccess> BuildHotelUpdateAccessAsync(CancellationToken cancellationToken)
    {
        if (CanManageAll)
        {
            return HotelPropertyUpdateAccess.Full;
        }

        return new HotelPropertyUpdateAccess(
            CanManageAll: false,
            CanEditStandard: await HasPermissionAsync(ProductionPermissions.HotelStandardEdit, cancellationToken),
            CanEditOperations: await HasPermissionAsync(ProductionPermissions.HotelOperationsEdit, cancellationToken),
            CanEditPolicy: await HasPermissionAsync(ProductionPermissions.HotelPolicyEdit, cancellationToken),
            CanEditBilling: await HasPermissionAsync(ProductionPermissions.HotelBillingEdit, cancellationToken),
            CanManageSequences: await HasPermissionAsync(ProductionPermissions.HotelSequenceManage, cancellationToken),
            CanEditMedia: await HasPermissionAsync(ProductionPermissions.HotelMediaEdit, cancellationToken),
            CanManageStructure: await HasPermissionAsync(ProductionPermissions.HotelStructureManage, cancellationToken),
            CanManageLifecycle: await HasPermissionAsync(ProductionPermissions.HotelLifecycleManage, cancellationToken));
    }

    private async Task<bool> HasPermissionAsync(string permission, CancellationToken cancellationToken)
    {
        if (User.HasClaim(claim => claim.Type == "permission" && string.Equals(claim.Value, permission, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return CurrentUserId != Guid.Empty &&
            await _identityAccess.HasPermissionAsync(CurrentUserId, permission, cancellationToken);
    }

    private static HotelPropertyErrorResponse ToError(HotelPropertyConflictException ex) => new()
    {
        Message = ex.Message,
        Errors = new Dictionary<string, string[]> { [ex.Field] = [ex.Message] }
    };

    private static HotelPropertyErrorResponse ToError(HotelPropertyValidationException ex) => new()
    {
        Message = ex.Message,
        Errors = ex.Errors
    };
}
