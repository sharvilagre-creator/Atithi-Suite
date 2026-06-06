using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Application.DTOs.BillingPromotions;
using AtithiSuite.Application.Services;
using AtithiSuite.Application.Services.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/billing-promotions")]
[Authorize]
public sealed class BillingPromotionsController : ControllerBase
{
    private readonly IBillingPromotionsService _service;
    private readonly ILocalizationService _localizationService;

    public BillingPromotionsController(IBillingPromotionsService service, ILocalizationService localizationService)
    {
        _service = service;
        _localizationService = localizationService;
    }

    [HttpGet("lookups")]
    [RequirePermission(ProductionPermissions.BillingPromotionsView)]
    public async Task<IActionResult> GetLookups(CancellationToken cancellationToken) =>
        Ok(await _service.GetLookupsAsync(CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken));

    [HttpGet("payment-methods")]
    [RequirePermission(ProductionPermissions.BillingPromotionsView)]
    public async Task<IActionResult> GetPaymentMethods([FromQuery] BillingPromotionsListQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetPaymentMethodsAsync(query, cancellationToken));

    [HttpPost("payment-methods")]
    [RequirePermission(ProductionPermissions.BillingPromotionsManage)]
    public async Task<IActionResult> CreatePaymentMethod([FromBody] UpsertPaymentMethodRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreatePaymentMethodAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetPaymentMethods), new { id = created.Id }, created);
        }
        catch (BillingPromotionsConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (BillingPromotionsValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("payment-methods/{id:int}")]
    [RequirePermission(ProductionPermissions.BillingPromotionsManage)]
    public async Task<IActionResult> UpdatePaymentMethod(int id, [FromBody] UpsertPaymentMethodRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdatePaymentMethodAsync(id, request, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (BillingPromotionsConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (BillingPromotionsValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("payment-methods/{id:int}")]
    [RequirePermission(ProductionPermissions.BillingPromotionsManage)]
    public async Task<IActionResult> DeletePaymentMethod(int id, CancellationToken cancellationToken) =>
        await _service.DeletePaymentMethodAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("/api/v1/charge-types/{id:int}/translations")]
    [RequirePermission(ProductionPermissions.BillingPromotionsView)]
    [ProducesResponseType(typeof(ChargeTypeTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetChargeTypeTranslation(int id, [FromQuery] string languageCode = "en-IN", CancellationToken cancellationToken = default)
    {
        var result = await _localizationService.GetChargeTypeTranslationAsync(id, languageCode, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("/api/v1/charge-types/{id:int}/translations")]
    [RequirePermission(ProductionPermissions.BillingPromotionsManage)]
    [ProducesResponseType(typeof(ChargeTypeTranslationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveChargeTypeTranslation(int id, [FromBody] ChargeTypeTranslationUpsertRequest request, CancellationToken cancellationToken)
    {
        var result = await _localizationService.SaveChargeTypeTranslationAsync(id, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("promo-codes")]
    [RequirePermission(ProductionPermissions.BillingPromotionsView)]
    public async Task<IActionResult> GetPromoCodes([FromQuery] BillingPromotionsListQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetPromoCodesAsync(query, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken));

    [HttpPost("promo-codes")]
    [RequirePermission(ProductionPermissions.BillingPromotionsManage)]
    public async Task<IActionResult> CreatePromoCode([FromBody] UpsertPromoCodeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreatePromoCodeAsync(request, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken);
            return CreatedAtAction(nameof(GetPromoCodes), new { id = created.Id }, created);
        }
        catch (BillingPromotionsConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (BillingPromotionsValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpPut("promo-codes/{id:guid}")]
    [RequirePermission(ProductionPermissions.BillingPromotionsManage)]
    public async Task<IActionResult> UpdatePromoCode(Guid id, [FromBody] UpsertPromoCodeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdatePromoCodeAsync(id, request, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (BillingPromotionsConflictException ex)
        {
            return Conflict(ToError(ex));
        }
        catch (BillingPromotionsValidationException ex)
        {
            return BadRequest(ToError(ex));
        }
    }

    [HttpDelete("promo-codes/{id:guid}")]
    [RequirePermission(ProductionPermissions.BillingPromotionsManage)]
    public async Task<IActionResult> DeletePromoCode(Guid id, CancellationToken cancellationToken) =>
        await _service.DeletePromoCodeAsync(id, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken) ? NoContent() : NotFound();

    private static BillingPromotionsErrorResponse ToError(BillingPromotionsValidationException exception) => new()
    {
        Message = exception.Message,
        Errors = exception.Errors
    };

    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;

    private bool CanManageAll => User.IsInRole("Admin");

    private Guid[] CurrentHotelAccessClaimIds() =>
        User.Claims
            .Where(claim => claim.Type is "hotel_id" or "hotel_access" or "hotel")
            .SelectMany(claim => claim.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(value => Guid.TryParse(value, out var hotelId) ? hotelId : Guid.Empty)
            .Where(hotelId => hotelId != Guid.Empty)
            .Distinct()
            .ToArray();
}
