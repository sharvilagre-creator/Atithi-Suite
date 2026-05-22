using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/customer/profile")]
[Authorize(Policy = "customer.self-service")]
public sealed class CustomerProfileController : ControllerBase
{
    private readonly ICustomerProfileService _service;

    public CustomerProfileController(ICustomerProfileService service) => _service = service;

    [HttpGet]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        Ok(await _service.GetProfileAsync(CurrentUserId(), cancellationToken));

    [HttpPut]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(CustomerProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CustomerApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update([FromBody] CustomerProfileUpdateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.UpdateProfileAsync(request, CurrentUserId(), cancellationToken));
        }
        catch (CustomerApiValidationException ex)
        {
            return BadRequest(new CustomerApiErrorResponse { Message = ex.Message, Errors = ex.Errors });
        }
    }

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }
}
