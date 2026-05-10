using AtithiSuite.Application.DTOs.BillingPromotions;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/billing-promotions")]
[Authorize(Roles = RoomSetupAuthorization.SetupRoles)]
public sealed class BillingPromotionsController : ControllerBase
{
    private readonly IBillingPromotionsService _service;

    public BillingPromotionsController(IBillingPromotionsService service) => _service = service;

    [HttpGet("lookups")]
    public async Task<IActionResult> GetLookups(CancellationToken cancellationToken) =>
        Ok(await _service.GetLookupsAsync(cancellationToken));

    [HttpGet("payment-methods")]
    public async Task<IActionResult> GetPaymentMethods([FromQuery] BillingPromotionsListQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetPaymentMethodsAsync(query, cancellationToken));

    [HttpPost("payment-methods")]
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
    public async Task<IActionResult> DeletePaymentMethod(int id, CancellationToken cancellationToken) =>
        await _service.DeletePaymentMethodAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("promo-codes")]
    public async Task<IActionResult> GetPromoCodes([FromQuery] BillingPromotionsListQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetPromoCodesAsync(query, cancellationToken));

    [HttpPost("promo-codes")]
    public async Task<IActionResult> CreatePromoCode([FromBody] UpsertPromoCodeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreatePromoCodeAsync(request, cancellationToken);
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
    public async Task<IActionResult> UpdatePromoCode(Guid id, [FromBody] UpsertPromoCodeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdatePromoCodeAsync(id, request, cancellationToken);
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
    public async Task<IActionResult> DeletePromoCode(Guid id, CancellationToken cancellationToken) =>
        await _service.DeletePromoCodeAsync(id, cancellationToken) ? NoContent() : NotFound();

    private static BillingPromotionsErrorResponse ToError(BillingPromotionsValidationException exception) => new()
    {
        Message = exception.Message,
        Errors = exception.Errors
    };
}
