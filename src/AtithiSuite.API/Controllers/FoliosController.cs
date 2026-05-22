using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager,Staff")]
[Route("api/v1")]
public sealed class FoliosController : ControllerBase
{
    private readonly IGuestFolioService _guestFolioService;

    public FoliosController(IGuestFolioService guestFolioService) => _guestFolioService = guestFolioService;

    [HttpGet("hotels/{hotelId:guid}/charge-types")]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [RequireHotelAccess]
    [ProducesResponseType(typeof(ChargeTypeListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ChargeTypeListResponse>> GetChargeTypes(Guid hotelId, [FromQuery] ChargeTypeListQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _guestFolioService.GetChargeTypesAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpPost("hotels/{hotelId:guid}/charge-types")]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [RequireHotelAccess]
    [ProducesResponseType(typeof(GuestFolioApiResponse<ChargeTypeDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<GuestFolioApiResponse<ChargeTypeDto>>> CreateChargeType(Guid hotelId, [FromBody] UpsertChargeTypeRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _guestFolioService.CreateChargeTypeAsync(hotelId, request, CurrentUserId(), cancellationToken));

    [HttpPut("charge-types/{chargeTypeId:int}")]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [ProducesResponseType(typeof(GuestFolioApiResponse<ChargeTypeDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<GuestFolioApiResponse<ChargeTypeDto>>> UpdateChargeType(int chargeTypeId, [FromBody] UpsertChargeTypeRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _guestFolioService.UpdateChargeTypeAsync(chargeTypeId, request, CurrentUserId(), cancellationToken));

    [HttpDelete("charge-types/{chargeTypeId:int}")]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [ProducesResponseType(typeof(GuestFolioApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<GuestFolioApiResponse<object>>> DeactivateChargeType(int chargeTypeId, CancellationToken cancellationToken) =>
        await Execute(() => _guestFolioService.DeactivateChargeTypeAsync(chargeTypeId, CurrentUserId(), cancellationToken));

    [HttpGet("hotels/{hotelId:guid}/folios")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [RequireHotelAccess]
    [ProducesResponseType(typeof(GuestFolioListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<GuestFolioListResponse>> GetFolios(Guid hotelId, [FromQuery] GuestFolioListQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _guestFolioService.GetFoliosAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpGet("bookings/{bookingId:guid}/folio")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [ProducesResponseType(typeof(GuestFolioDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<GuestFolioDetailResponse>> GetBookingFolio(Guid bookingId, CancellationToken cancellationToken) =>
        await Execute(() => _guestFolioService.GetFolioByBookingAsync(bookingId, CurrentUserId(), cancellationToken));

    [HttpPost("folios/{folioId:guid}/charges")]
    [RequirePermission(ProductionPermissions.FolioPostCharge)]
    [ProducesResponseType(typeof(GuestFolioApiResponse<PostFolioChargeResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<GuestFolioApiResponse<PostFolioChargeResponse>>> PostCharge(Guid folioId, [FromBody] PostFolioChargeRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _guestFolioService.PostChargeAsync(folioId, request, CurrentUserId(), cancellationToken));

    [HttpPost("folio-charges/{chargeId:guid}/void")]
    [RequirePermission(ProductionPermissions.FolioVoidCharge)]
    [ProducesResponseType(typeof(GuestFolioApiResponse<VoidFolioChargeResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<GuestFolioApiResponse<VoidFolioChargeResponse>>> VoidCharge(Guid chargeId, [FromBody] VoidFolioChargeRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _guestFolioService.VoidChargeAsync(chargeId, request, CurrentUserId(), cancellationToken));

    [HttpGet("bookings/{bookingId:guid}/folio/statement")]
    [RequirePermission(ProductionPermissions.BookingView)]
    [ProducesResponseType(typeof(FolioStatementResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<FolioStatementResponse>> GetStatement(Guid bookingId, CancellationToken cancellationToken) =>
        await Execute(() => _guestFolioService.GetStatementAsync(bookingId, CurrentUserId(), cancellationToken));

    private async Task<ActionResult<T>> Execute<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (GuestFolioValidationException ex)
        {
            return BadRequest(new { message = ex.Message, errors = ex.Errors });
        }
        catch (GuestFolioNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (GuestFolioConflictException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : Guid.Empty;
    }
}
