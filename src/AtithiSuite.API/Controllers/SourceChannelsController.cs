using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.SourceChannels;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
[RequirePermission(ProductionPermissions.AdminManage)]
public sealed class SourceChannelsController : ControllerBase
{
    private readonly ISourceChannelService _service;

    public SourceChannelsController(ISourceChannelService service) => _service = service;

    [HttpGet("source-channels/lookups")]
    public async Task<IActionResult> GetLookups(CancellationToken cancellationToken) =>
        Ok(await _service.GetLookupsAsync(CurrentUserId, CanManageAll, cancellationToken));

    [HttpGet("booking-sources")]
    public async Task<IActionResult> GetBookingSources([FromQuery] SourceChannelListQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.GetBookingSourcesAsync(query, cancellationToken));

    [HttpPost("booking-sources")]
    public async Task<IActionResult> CreateBookingSource([FromBody] UpsertBookingSourceRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateBookingSourceAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetBookingSources), new { id = created.Id }, created);
        }
        catch (SourceChannelConflictException ex) { return Conflict(ToError(ex)); }
        catch (SourceChannelValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPut("booking-sources/{id:int}")]
    public async Task<IActionResult> UpdateBookingSource(int id, [FromBody] UpsertBookingSourceRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.UpdateBookingSourceAsync(id, request, cancellationToken) ? NoContent() : NotFound();
        }
        catch (SourceChannelConflictException ex) { return Conflict(ToError(ex)); }
        catch (SourceChannelValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpDelete("booking-sources/{id:int}")]
    public async Task<IActionResult> DeleteBookingSource(int id, CancellationToken cancellationToken) =>
        await _service.DeleteBookingSourceAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("hotels/{hotelId:guid}/travel-agents")]
    public async Task<IActionResult> GetTravelAgents(Guid hotelId, [FromQuery] SourceChannelListQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetTravelAgentsAsync(hotelId, query, cancellationToken));
        }
        catch (SourceChannelValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPost("hotels/{hotelId:guid}/travel-agents")]
    public async Task<IActionResult> CreateTravelAgent(Guid hotelId, [FromBody] UpsertTravelAgentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateTravelAgentAsync(hotelId, request, cancellationToken);
            return CreatedAtAction(nameof(GetTravelAgents), new { hotelId, id = created.Id }, created);
        }
        catch (SourceChannelConflictException ex) { return Conflict(ToError(ex)); }
        catch (SourceChannelValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPut("hotels/{hotelId:guid}/travel-agents/{id:guid}")]
    public async Task<IActionResult> UpdateTravelAgent(Guid hotelId, Guid id, [FromBody] UpsertTravelAgentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.UpdateTravelAgentAsync(hotelId, id, request, cancellationToken) ? NoContent() : NotFound();
        }
        catch (SourceChannelConflictException ex) { return Conflict(ToError(ex)); }
        catch (SourceChannelValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpDelete("hotels/{hotelId:guid}/travel-agents/{id:guid}")]
    public async Task<IActionResult> DeleteTravelAgent(Guid hotelId, Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.DeleteTravelAgentAsync(hotelId, id, cancellationToken) ? NoContent() : NotFound();
        }
        catch (SourceChannelValidationException ex) { return BadRequest(ToError(ex)); }
    }

    private static SourceChannelErrorResponse ToError(SourceChannelValidationException exception) => new()
    {
        Message = exception.Message,
        Errors = exception.Errors
    };

    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;

    private bool CanManageAll => User.IsInRole("Admin");
}
