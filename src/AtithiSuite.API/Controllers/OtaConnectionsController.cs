using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/admin/ota")]
[Authorize]
public sealed class OtaConnectionsController : ControllerBase
{
    private readonly IOtaConnectionService _service;
    private readonly IAgodaIntegrationService? _agodaService;
    private readonly IExpediaIntegrationService? _expediaService;
    private readonly IGoMmtIntegrationService? _goMmtService;

    public OtaConnectionsController(IOtaConnectionService service) : this(service, null, null, null)
    {
    }

    public OtaConnectionsController(IOtaConnectionService service, IAgodaIntegrationService? agodaService) : this(service, agodaService, null, null)
    {
    }

    public OtaConnectionsController(IOtaConnectionService service, IAgodaIntegrationService? agodaService, IExpediaIntegrationService? expediaService)
        : this(service, agodaService, expediaService, null)
    {
    }

    public OtaConnectionsController(
        IOtaConnectionService service,
        IAgodaIntegrationService? agodaService,
        IExpediaIntegrationService? expediaService,
        IGoMmtIntegrationService? goMmtService)
    {
        _service = service;
        _agodaService = agodaService;
        _expediaService = expediaService;
        _goMmtService = goMmtService;
    }

    [HttpGet("channels")]
    [RequirePermission(ProductionPermissions.OtaConnectionView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(IReadOnlyList<OtaChannelDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Channels(CancellationToken cancellationToken) =>
        Ok(await _service.ListChannelsAsync(cancellationToken));

    [HttpGet("connections")]
    [RequirePermission(ProductionPermissions.OtaConnectionView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaPagedResult<OtaConnectionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Connections([FromQuery] OtaListQueryDto query, CancellationToken cancellationToken) =>
        Ok(await _service.ListConnectionsAsync(query, cancellationToken));

    [HttpPost("connections")]
    [RequirePermission(ProductionPermissions.OtaConnectionManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaConnectionDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateConnection([FromBody] OtaConnectionSaveRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.SaveConnectionAsync(null, request, CurrentUserId(), cancellationToken);
        if (!result.Success || result.Data is null)
        {
            return BadRequest(result);
        }

        return CreatedAtAction(nameof(Connection), new { connectionId = result.Data.OtaConnectionId }, result);
    }

    [HttpGet("connections/{connectionId:guid}")]
    [RequirePermission(ProductionPermissions.OtaConnectionView)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaConnectionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Connection(Guid connectionId, CancellationToken cancellationToken)
    {
        var result = await _service.GetConnectionAsync(connectionId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("connections/{connectionId:guid}")]
    [RequirePermission(ProductionPermissions.OtaConnectionManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaConnectionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateConnection(Guid connectionId, [FromBody] OtaConnectionSaveRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.SaveConnectionAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("connections/{connectionId:guid}/test")]
    [RequirePermission(ProductionPermissions.OtaConnectionManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaProviderTestConnectionResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> TestConnection(Guid connectionId, CancellationToken cancellationToken) =>
        Ok(await _service.TestConnectionAsync(connectionId, cancellationToken));

    [HttpGet("connections/{connectionId:guid}/agoda-settings")]
    [RequirePermission(ProductionPermissions.AgodaConnectionManage)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(AgodaConnectionSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AgodaSettings(Guid connectionId, CancellationToken cancellationToken)
    {
        if (_agodaService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _agodaService.GetSettingsAsync(connectionId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("connections/{connectionId:guid}/agoda-settings")]
    [RequirePermission(ProductionPermissions.AgodaConnectionManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<AgodaConnectionSettingsResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateAgodaSettings(Guid connectionId, [FromBody] AgodaConnectionSettingsRequest request, CancellationToken cancellationToken)
    {
        if (_agodaService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _agodaService.SaveSettingsAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("connections/{connectionId:guid}/agoda-token/refresh")]
    [RequirePermission(ProductionPermissions.AgodaTokenManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<AgodaTokenStatusResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RefreshAgodaToken(Guid connectionId, [FromBody] AgodaTokenRefreshRequest request, CancellationToken cancellationToken)
    {
        if (_agodaService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _agodaService.RefreshTokenAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("connections/{connectionId:guid}/agoda-products/fetch")]
    [RequirePermission(ProductionPermissions.AgodaProductView)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<AgodaProductFetchResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> FetchAgodaProducts(Guid connectionId, [FromBody] AgodaProductFetchRequest request, CancellationToken cancellationToken)
    {
        if (_agodaService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _agodaService.FetchProductsAsync(connectionId, request, cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("connections/{connectionId:guid}/agoda-bookings/pull")]
    [RequirePermission(ProductionPermissions.AgodaBookingPull)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<AgodaBookingPullResponse>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> PullAgodaBookings(Guid connectionId, [FromBody] AgodaBookingPullRequest request, CancellationToken cancellationToken)
    {
        if (_agodaService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _agodaService.PullBookingsAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : BadRequest(result);
    }

    [HttpGet("connections/{connectionId:guid}/expedia-settings")]
    [RequirePermission(ProductionPermissions.ExpediaConnectionManage)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(ExpediaConnectionSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExpediaSettings(Guid connectionId, CancellationToken cancellationToken)
    {
        if (_expediaService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _expediaService.GetSettingsAsync(connectionId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("connections/{connectionId:guid}/expedia-settings")]
    [RequirePermission(ProductionPermissions.ExpediaConnectionManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<ExpediaConnectionSettingsResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateExpediaSettings(Guid connectionId, [FromBody] ExpediaConnectionSettingsRequest request, CancellationToken cancellationToken)
    {
        if (_expediaService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _expediaService.SaveSettingsAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("connections/{connectionId:guid}/expedia-products/fetch")]
    [RequirePermission(ProductionPermissions.ExpediaProductView)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<ExpediaProductFetchResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> FetchExpediaProducts(Guid connectionId, [FromBody] ExpediaProductFetchRequest request, CancellationToken cancellationToken)
    {
        if (_expediaService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _expediaService.FetchProductsAsync(connectionId, request, cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("connections/{connectionId:guid}/expedia-reservations/pull")]
    [RequirePermission(ProductionPermissions.ExpediaReservationPull)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<ExpediaReservationPullResponse>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> PullExpediaReservations(Guid connectionId, [FromBody] ExpediaReservationPullRequest request, CancellationToken cancellationToken)
    {
        if (_expediaService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _expediaService.PullReservationsAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : BadRequest(result);
    }

    [HttpPost("reservation-imports/{importId:guid}/expedia-confirmation")]
    [RequirePermission(ProductionPermissions.ExpediaConfirmationManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<ExpediaReservationConfirmationResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ConfirmExpediaReservation(Guid importId, [FromBody] ExpediaReservationConfirmationRequest request, CancellationToken cancellationToken)
    {
        if (_expediaService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _expediaService.ConfirmReservationAsync(importId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("connections/{connectionId:guid}/go-mmt-settings")]
    [RequirePermission(ProductionPermissions.GoMmtConnectionManage)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(GoMmtConnectionSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GoMmtSettings(Guid connectionId, CancellationToken cancellationToken)
    {
        if (_goMmtService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _goMmtService.GetSettingsAsync(connectionId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("connections/{connectionId:guid}/go-mmt-settings")]
    [RequirePermission(ProductionPermissions.GoMmtConnectionManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<GoMmtConnectionSettingsResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateGoMmtSettings(Guid connectionId, [FromBody] GoMmtConnectionSettingsRequest request, CancellationToken cancellationToken)
    {
        if (_goMmtService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _goMmtService.SaveSettingsAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("connections/{connectionId:guid}/go-mmt-token/validate")]
    [RequirePermission(ProductionPermissions.GoMmtTokenValidate)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<GoMmtTokenValidationResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ValidateGoMmtToken(Guid connectionId, [FromBody] GoMmtTokenValidationRequest request, CancellationToken cancellationToken)
    {
        if (_goMmtService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _goMmtService.ValidateTokenAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("connections/{connectionId:guid}/go-mmt-products/fetch")]
    [RequirePermission(ProductionPermissions.GoMmtProductView)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<GoMmtProductFetchResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> FetchGoMmtProducts(Guid connectionId, [FromBody] GoMmtProductFetchRequest request, CancellationToken cancellationToken)
    {
        if (_goMmtService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _goMmtService.FetchProductsAsync(connectionId, request, cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("connections/{connectionId:guid}/go-mmt-bookings/pull")]
    [RequirePermission(ProductionPermissions.GoMmtBookingPull)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<GoMmtBookingPullResponse>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> PullGoMmtBookings(Guid connectionId, [FromBody] GoMmtBookingPullRequest request, CancellationToken cancellationToken)
    {
        if (_goMmtService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _goMmtService.PullBookingsAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : BadRequest(result);
    }

    [HttpPost("connections/{connectionId:guid}/go-mmt-payments/pull")]
    [RequirePermission(ProductionPermissions.GoMmtPaymentPull)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<GoMmtPaymentPullResponse>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> PullGoMmtPayments(Guid connectionId, [FromBody] GoMmtPaymentPullRequest request, CancellationToken cancellationToken)
    {
        if (_goMmtService is null) return StatusCode(StatusCodes.Status501NotImplemented);
        var result = await _goMmtService.PullPaymentsAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Accepted(result) : BadRequest(result);
    }

    [HttpGet("connections/{connectionId:guid}/ari-settings")]
    [RequirePermission(ProductionPermissions.OtaAriSettingsManage)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaAriSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AriSettings(Guid connectionId, CancellationToken cancellationToken)
    {
        var result = await _service.GetAriSettingsAsync(connectionId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("connections/{connectionId:guid}/ari-settings")]
    [RequirePermission(ProductionPermissions.OtaAriSettingsManage)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaAriSettingsResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateAriSettings(Guid connectionId, [FromBody] OtaAriSettingsRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.SaveAriSettingsAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("connections/{connectionId:guid}/modification-settings")]
    [RequirePermission(ProductionPermissions.OtaModificationApprove)]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(OtaModificationSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ModificationSettings(Guid connectionId, CancellationToken cancellationToken)
    {
        var result = await _service.GetModificationSettingsAsync(connectionId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("connections/{connectionId:guid}/modification-settings")]
    [RequirePermission(ProductionPermissions.OtaModificationApprove)]
    [EnableRateLimiting(ProductionRatePolicies.Booking)]
    [ProducesResponseType(typeof(OtaApiResponse<OtaModificationSettingsResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateModificationSettings(Guid connectionId, [FromBody] OtaModificationSettingsRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.SaveModificationSettingsAsync(connectionId, request, CurrentUserId(), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private Guid CurrentUserId()
    {
        var principal = HttpContext?.User;
        var value = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }
}
