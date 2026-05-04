using System.Security.Claims;
using AtithiSuite.Application.DTOs.Hotel;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/property")]
[Authorize(Roles = "Admin,Owner,Manager")]
public sealed class PropertyHotelsController : ControllerBase
{
    private readonly IHotelPropertyManagementService _hotels;

    public PropertyHotelsController(IHotelPropertyManagementService hotels) => _hotels = hotels;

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
            var updated = await _hotels.UpdateHotelAsync(hotelId, request, CurrentUserId, CanManageAll, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (HotelPropertyConflictException ex)
        {
            return Conflict(ToError(ex));
        }
    }

    [HttpPost("hotels/{hotelId:guid}/activate")]
    public async Task<IActionResult> Activate(Guid hotelId, CancellationToken cancellationToken)
    {
        var updated = await _hotels.ActivateAsync(hotelId, CurrentUserId, CanManageAll, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [HttpPost("hotels/{hotelId:guid}/inactivate")]
    public async Task<IActionResult> Inactivate(Guid hotelId, CancellationToken cancellationToken)
    {
        var updated = await _hotels.InactivateAsync(hotelId, CurrentUserId, CanManageAll, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [HttpPost("hotels/{hotelId:guid}/set-default")]
    public async Task<IActionResult> SetDefault(Guid hotelId, CancellationToken cancellationToken)
    {
        var updated = await _hotels.SetDefaultAsync(hotelId, CurrentUserId, CanManageAll, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [HttpDelete("hotels/{hotelId:guid}")]
    public async Task<IActionResult> SoftDelete(Guid hotelId, CancellationToken cancellationToken)
    {
        var updated = await _hotels.SoftDeleteAsync(hotelId, CurrentUserId, CanManageAll, cancellationToken);
        return updated ? NoContent() : NotFound();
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

    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    private bool CanManageAll => User.IsInRole("Admin");

    private static HotelPropertyErrorResponse ToError(HotelPropertyConflictException ex) => new()
    {
        Message = ex.Message,
        Errors = new Dictionary<string, string[]> { [ex.Field] = [ex.Message] }
    };
}
