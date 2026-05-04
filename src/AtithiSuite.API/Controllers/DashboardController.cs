using System.Security.Claims;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDbConnectionFactory _db;

    public DashboardController(IDbConnectionFactory db) => _db = db;

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("owner")]
    [Authorize(Roles = "Owner")]
    public async Task<IActionResult> OwnerDashboard()
    {
        var sql = SqlLoader.Load("Bookings.GetOwnerDashboard");
        using var conn = _db.CreateConnection();
        var stats = await conn.QueryAsync<HotelStatsDto>(sql,
            new { OwnerId = CurrentUserId, Since = DateTime.UtcNow.AddDays(-30) });
        return Ok(stats);
    }

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AdminStats()
    {
        var sql = SqlLoader.Load("Bookings.GetAdminStats");
        using var conn = _db.CreateConnection();
        var stats = await conn.QueryFirstOrDefaultAsync<AdminStatsDto>(sql)
            ?? new AdminStatsDto();
        return Ok(stats);
    }
}
