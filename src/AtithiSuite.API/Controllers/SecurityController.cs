using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.IdentityAccess;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Authorize]
[RequirePermission(ProductionPermissions.AdminManage)]
[Route("api/v1/security")]
public sealed class SecurityController : ControllerBase
{
    private readonly IIdentityAccessService _service;

    public SecurityController(IIdentityAccessService service) => _service = service;

    [HttpGet("users")]
    [RequirePermission("user.view")]
    [EnableRateLimiting("SearchPolicy")]
    public async Task<IActionResult> Users([FromQuery] SecurityUserListQuery query, CancellationToken cancellationToken) =>
        Ok(await _service.ListUsersAsync(query, CurrentUserId(), cancellationToken));

    [HttpGet("users/{userId:guid}")]
    [RequirePermission("user.view")]
    public async Task<IActionResult> GetUser(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _service.GetUserAsync(userId, CurrentUserId(), cancellationToken);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpPost("users")]
    [RequirePermission("user.manage")]
    public async Task<IActionResult> CreateUser([FromBody] SecurityUserSaveRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var userId = await _service.SaveUserAsync(null, request, CurrentUserId(), cancellationToken);
            return CreatedAtAction(nameof(GetUser), new { userId }, new { userId });
        }
        catch (IdentityAccessValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("users/{userId:guid}")]
    [RequirePermission("user.manage")]
    public async Task<IActionResult> UpdateUser(Guid userId, [FromBody] SecurityUserSaveRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _service.SaveUserAsync(userId, request, CurrentUserId(), cancellationToken);
            return NoContent();
        }
        catch (IdentityAccessValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("users/{userId:guid}/lock")]
    [RequirePermission("user.lock")]
    public async Task<IActionResult> Lock(Guid userId, [FromBody] UserLockRequest? request, CancellationToken cancellationToken)
    {
        await _service.LockUserAsync(userId, request?.Reason, CurrentUserId(), cancellationToken);
        return NoContent();
    }

    [HttpPost("users/{userId:guid}/unlock")]
    [RequirePermission("user.lock")]
    public async Task<IActionResult> Unlock(Guid userId, CancellationToken cancellationToken)
    {
        await _service.UnlockUserAsync(userId, CurrentUserId(), cancellationToken);
        return NoContent();
    }

    [HttpPost("users/{userId:guid}/reset-password")]
    [RequirePermission("user.manage")]
    public async Task<IActionResult> ResetPassword(Guid userId, [FromBody] AdminResetPasswordRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _service.ResetUserPasswordAsync(userId, request, CurrentUserId(), cancellationToken);
            return NoContent();
        }
        catch (IdentityAccessValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("users/{userId:guid}/roles")]
    [RequirePermission("user.manage")]
    public async Task<IActionResult> SetUserRoles(Guid userId, [FromBody] IReadOnlyList<int> roleIds, CancellationToken cancellationToken)
    {
        await _service.SetUserRolesAsync(userId, roleIds, CurrentUserId(), cancellationToken);
        return NoContent();
    }

    [HttpGet("users/{userId:guid}/hotel-access")]
    [RequirePermission("hotel-access.manage")]
    public async Task<IActionResult> GetHotelAccess(Guid userId, CancellationToken cancellationToken) =>
        Ok(await _service.GetHotelAccessAsync(userId, CurrentUserId(), cancellationToken));

    [HttpPut("users/{userId:guid}/hotel-access")]
    [RequirePermission("hotel-access.manage")]
    public async Task<IActionResult> SetHotelAccess(Guid userId, [FromBody] HotelAccessSaveRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _service.SetHotelAccessAsync(userId, request, CurrentUserId(), cancellationToken);
            return NoContent();
        }
        catch (Exception ex) when (ex is IdentityAccessValidationException or Microsoft.Data.SqlClient.SqlException)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("roles")]
    [RequirePermission("role.manage")]
    public async Task<IActionResult> Roles(CancellationToken cancellationToken) =>
        Ok(await _service.ListRolesAsync(CurrentUserId(), cancellationToken));

    [HttpPost("roles")]
    [RequirePermission("role.manage")]
    public async Task<IActionResult> CreateRole([FromBody] SecurityRoleSaveRequest request, CancellationToken cancellationToken)
    {
        var roleId = await _service.SaveRoleAsync(null, request, CurrentUserId(), cancellationToken);
        return CreatedAtAction(nameof(Roles), new { roleId }, new { roleId });
    }

    [HttpPut("roles/{roleId:int}")]
    [RequirePermission("role.manage")]
    public async Task<IActionResult> UpdateRole(int roleId, [FromBody] SecurityRoleSaveRequest request, CancellationToken cancellationToken)
    {
        await _service.SaveRoleAsync(roleId, request, CurrentUserId(), cancellationToken);
        return NoContent();
    }

    [HttpGet("permissions")]
    [RequirePermission("permission.manage")]
    public async Task<IActionResult> Permissions(CancellationToken cancellationToken) =>
        Ok(await _service.ListPermissionsAsync(cancellationToken));

    [HttpGet("roles/{roleId:int}/permissions")]
    [RequirePermission("permission.manage")]
    public async Task<IActionResult> RolePermissions(int roleId, CancellationToken cancellationToken) =>
        Ok(await _service.GetRolePermissionsAsync(roleId, CurrentUserId(), cancellationToken));

    [HttpPut("roles/{roleId:int}/permissions")]
    [RequirePermission("permission.manage")]
    public async Task<IActionResult> SetRolePermissions(int roleId, [FromBody] RolePermissionSaveRequest request, CancellationToken cancellationToken)
    {
        await _service.SetRolePermissionsAsync(roleId, request, CurrentUserId(), cancellationToken);
        return NoContent();
    }

    [HttpGet("menus")]
    [RequirePermission("menu-access.manage")]
    public async Task<IActionResult> Menus(CancellationToken cancellationToken) =>
        Ok(await _service.ListMenusAsync(cancellationToken));

    [HttpGet("roles/{roleId:int}/menus")]
    [RequirePermission("menu-access.manage")]
    public async Task<IActionResult> RoleMenus(int roleId, CancellationToken cancellationToken) =>
        Ok(await _service.GetRoleMenusAsync(roleId, CurrentUserId(), cancellationToken));

    [HttpPut("roles/{roleId:int}/menus")]
    [RequirePermission("menu-access.manage")]
    public async Task<IActionResult> SetRoleMenus(int roleId, [FromBody] RoleMenuPermissionSaveRequest request, CancellationToken cancellationToken)
    {
        await _service.SetRoleMenusAsync(roleId, request, CurrentUserId(), cancellationToken);
        return NoContent();
    }

    [HttpGet("customer-accounts")]
    [RequirePermission("customer.account.view")]
    public async Task<IActionResult> CustomerAccounts([FromQuery] SecurityListCommand query, CancellationToken cancellationToken) =>
        Ok(await _service.ListCustomerAccountsAsync(query, cancellationToken));

    [HttpGet("login-activity")]
    [RequirePermission("audit.view")]
    public async Task<IActionResult> LoginActivity([FromQuery] LoginActivityListCommand query, CancellationToken cancellationToken) =>
        Ok(await _service.ListLoginActivityAsync(query, cancellationToken));

    [HttpGet("active-sessions")]
    [RequirePermission("session.manage")]
    public async Task<IActionResult> ActiveSessions([FromQuery] SecurityListCommand query, CancellationToken cancellationToken) =>
        Ok(await _service.ListSessionsAsync(query, CurrentUserId(), cancellationToken));

    [HttpPost("sessions/{sessionId:guid}/revoke")]
    [RequirePermission("session.manage")]
    public async Task<IActionResult> RevokeSession(Guid sessionId, [FromBody] RevokeSessionRequest request, CancellationToken cancellationToken)
    {
        await _service.RevokeSessionAsync(sessionId, request, CurrentUserId(), cancellationToken);
        return NoContent();
    }

    [HttpGet("audit-logs")]
    [RequirePermission("audit.view")]
    public async Task<IActionResult> AuditLogs([FromQuery] AuditLogListCommand query, CancellationToken cancellationToken) =>
        Ok(await _service.ListAuditLogsAsync(query, cancellationToken));

    [HttpGet("permission-change-log")]
    [RequirePermission("audit.view")]
    public async Task<IActionResult> PermissionChangeLog([FromQuery] AuditLogListCommand query, CancellationToken cancellationToken)
    {
        query.Action ??= "RolePermissionsChanged";
        return Ok(await _service.ListAuditLogsAsync(query, cancellationToken));
    }

    private Guid? CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : null;
    }
}
