using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.GuestCustomer;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/guest-customer")]
[Authorize]
public sealed class GuestCustomerController : ControllerBase
{
    private readonly IGuestCustomerService _service;

    public GuestCustomerController(IGuestCustomerService service) => _service = service;

    [HttpGet("lookups/hotels")]
    [RequirePermission(ProductionPermissions.GuestCustomerView)]
    public async Task<IActionResult> GetHotels(CancellationToken cancellationToken) =>
        Ok(await _service.GetHotelsAsync(CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken));

    [HttpGet("lookups/rate-plans")]
    [RequirePermission(ProductionPermissions.GuestCustomerView)]
    public async Task<IActionResult> GetRatePlans([FromQuery] Guid? hotelId, CancellationToken cancellationToken) =>
        Ok(await _service.GetRatePlansAsync(hotelId, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken));

    [HttpGet("customer-types")]
    [RequirePermission(ProductionPermissions.GuestCustomerView)]
    public async Task<IActionResult> GetCustomerTypes([FromQuery] GuestCustomerListQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetCustomerTypesAsync(query, cancellationToken));

    [HttpPost("customer-types")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> CreateCustomerType([FromBody] UpsertCustomerTypeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateCustomerTypeAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetCustomerTypes), new { id = created.Id }, created);
        }
        catch (GuestCustomerConflictException ex) { return Conflict(ToError(ex)); }
        catch (GuestCustomerValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPut("customer-types/{id:int}")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> UpdateCustomerType(int id, [FromBody] UpsertCustomerTypeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.UpdateCustomerTypeAsync(id, request, cancellationToken) ? NoContent() : NotFound();
        }
        catch (GuestCustomerConflictException ex) { return Conflict(ToError(ex)); }
        catch (GuestCustomerValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpDelete("customer-types/{id:int}")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> DeleteCustomerType(int id, CancellationToken cancellationToken) =>
        await _service.DeleteCustomerTypeAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("guest-types")]
    [RequirePermission(ProductionPermissions.GuestCustomerView)]
    public async Task<IActionResult> GetGuestTypes([FromQuery] GuestCustomerListQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetGuestTypesAsync(query, cancellationToken));

    [HttpPost("guest-types")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> CreateGuestType([FromBody] UpsertGuestTypeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateGuestTypeAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetGuestTypes), new { id = created.Id }, created);
        }
        catch (GuestCustomerConflictException ex) { return Conflict(ToError(ex)); }
        catch (GuestCustomerValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPut("guest-types/{id:int}")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> UpdateGuestType(int id, [FromBody] UpsertGuestTypeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.UpdateGuestTypeAsync(id, request, cancellationToken) ? NoContent() : NotFound();
        }
        catch (GuestCustomerConflictException ex) { return Conflict(ToError(ex)); }
        catch (GuestCustomerValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpDelete("guest-types/{id:int}")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> DeleteGuestType(int id, CancellationToken cancellationToken) =>
        await _service.DeleteGuestTypeAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("guest-categories")]
    [RequirePermission(ProductionPermissions.GuestCustomerView)]
    public async Task<IActionResult> GetGuestCategories([FromQuery] GuestCustomerListQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetGuestCategoriesAsync(query, cancellationToken));

    [HttpPost("guest-categories")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> CreateGuestCategory([FromBody] UpsertGuestCategoryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateGuestCategoryAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetGuestCategories), new { id = created.Id }, created);
        }
        catch (GuestCustomerConflictException ex) { return Conflict(ToError(ex)); }
        catch (GuestCustomerValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPut("guest-categories/{id:int}")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> UpdateGuestCategory(int id, [FromBody] UpsertGuestCategoryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.UpdateGuestCategoryAsync(id, request, cancellationToken) ? NoContent() : NotFound();
        }
        catch (GuestCustomerConflictException ex) { return Conflict(ToError(ex)); }
        catch (GuestCustomerValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpDelete("guest-categories/{id:int}")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> DeleteGuestCategory(int id, CancellationToken cancellationToken) =>
        await _service.DeleteGuestCategoryAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("document-types")]
    [RequirePermission(ProductionPermissions.GuestCustomerView)]
    public async Task<IActionResult> GetDocumentTypes([FromQuery] GuestCustomerListQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetDocumentTypesAsync(query, cancellationToken));

    [HttpPost("document-types")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> CreateDocumentType([FromBody] UpsertDocumentTypeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateDocumentTypeAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetDocumentTypes), new { id = created.Id }, created);
        }
        catch (GuestCustomerConflictException ex) { return Conflict(ToError(ex)); }
        catch (GuestCustomerValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPut("document-types/{id:int}")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> UpdateDocumentType(int id, [FromBody] UpsertDocumentTypeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.UpdateDocumentTypeAsync(id, request, cancellationToken) ? NoContent() : NotFound();
        }
        catch (GuestCustomerConflictException ex) { return Conflict(ToError(ex)); }
        catch (GuestCustomerValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpDelete("document-types/{id:int}")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> DeleteDocumentType(int id, CancellationToken cancellationToken) =>
        await _service.DeleteDocumentTypeAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("corporate-customers")]
    [RequirePermission(ProductionPermissions.GuestCustomerView)]
    public async Task<IActionResult> GetCorporateCustomers([FromQuery] GuestCustomerListQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetCorporateCustomersAsync(query, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken));

    [HttpPost("corporate-customers")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> CreateCorporateCustomer([FromBody] UpsertCorporateCustomerRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateCorporateCustomerAsync(request, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken);
            return CreatedAtAction(nameof(GetCorporateCustomers), new { id = created.Id }, created);
        }
        catch (GuestCustomerConflictException ex) { return Conflict(ToError(ex)); }
        catch (GuestCustomerValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPut("corporate-customers/{id:guid}")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> UpdateCorporateCustomer(Guid id, [FromBody] UpsertCorporateCustomerRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.UpdateCorporateCustomerAsync(id, request, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken) ? NoContent() : NotFound();
        }
        catch (GuestCustomerConflictException ex) { return Conflict(ToError(ex)); }
        catch (GuestCustomerValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpDelete("corporate-customers/{id:guid}")]
    [RequirePermission(ProductionPermissions.GuestCustomerManage)]
    public async Task<IActionResult> DeleteCorporateCustomer(Guid id, CancellationToken cancellationToken) =>
        await _service.DeleteCorporateCustomerAsync(id, CurrentUserId, CanManageAll, CurrentHotelAccessClaimIds(), cancellationToken) ? NoContent() : NotFound();

    private static GuestCustomerErrorResponse ToError(GuestCustomerValidationException exception) => new()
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
