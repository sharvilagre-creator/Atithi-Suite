using AtithiSuite.API.Auth;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize]
[RequirePermission(ProductionPermissions.AdminManage)]
public class AdminController : ControllerBase
{
    private readonly IHotelService _hotelService;
    private readonly IUserRepository _userRepo;

    public AdminController(IHotelService hotelService, IUserRepository userRepo)
    {
        _hotelService = hotelService;
        _userRepo     = userRepo;
    }

    [HttpDelete("hotels/{id:guid}")]
    public async Task<IActionResult> DeactivateHotel(Guid id)
    {
        var ok = await _hotelService.AdminDeactivateAsync(id);
        return ok ? NoContent() : NotFound();
    }

    [HttpDelete("users/{id:guid}")]
    public async Task<IActionResult> DeactivateUser(Guid id)
    {
        var ok = await _userRepo.DeactivateAsync(id);
        return ok ? NoContent() : NotFound();
    }
}
