using System.Data;
using System.Security.Claims;
using AtithiSuite.API.Auth;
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
    [Authorize]
    [RequirePermission(ProductionPermissions.ReportView)]
    public async Task<IActionResult> OwnerDashboard()
    {
        using var conn = _db.CreateConnection();
        var stats = await conn.QueryAsync<HotelStatsDto>(new CommandDefinition(
            "dbo.sp_Dashboard_OwnerHotels",
            new { OwnerId = CurrentUserId, Since = DateTime.UtcNow.AddDays(-30) },
            commandType: CommandType.StoredProcedure));
        return Ok(stats);
    }

    [HttpGet("admin")]
    [Authorize]
    [RequirePermission(ProductionPermissions.AdminManage)]
    public async Task<IActionResult> AdminStats()
    {
        using var conn = _db.CreateConnection();
        var stats = await conn.QuerySingleOrDefaultAsync<AdminStatsDto>(new CommandDefinition(
            "dbo.sp_Dashboard_AdminStats",
            commandType: CommandType.StoredProcedure))
            ?? new AdminStatsDto();
        return Ok(stats);
    }
}
