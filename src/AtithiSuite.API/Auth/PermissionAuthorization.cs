using System.Security.Claims;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace AtithiSuite.API.Auth;

public sealed class RequirePermissionAttribute : AuthorizeAttribute
{
    public RequirePermissionAttribute(string permissionCode) => Policy = PermissionPolicyProvider.PolicyPrefix + permissionCode;
}

public sealed class PermissionRequirement : IAuthorizationRequirement
{
    public PermissionRequirement(string permissionCode) => PermissionCode = permissionCode;
    public string PermissionCode { get; }
}

public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IIdentityAccessRepository? _repository;

    public PermissionAuthorizationHandler(IIdentityAccessRepository? repository = null)
    {
        _repository = repository;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (OtaPermissionRules.RoleAllows(context.User, requirement.PermissionCode))
        {
            context.Succeed(requirement);
            return;
        }

        if (HasPermissionClaim(context.User, requirement.PermissionCode))
        {
            context.Succeed(requirement);
            return;
        }

        if (_repository is not null && TryGetUserId(context.User, out var userId))
        {
            if (await _repository.HasPermissionAsync(userId, requirement.PermissionCode))
            {
                context.Succeed(requirement);
            }

            return;
        }
    }

    private static bool TryGetUserId(ClaimsPrincipal user, out Guid userId)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(raw, out userId);
    }

    private static bool HasPermissionClaim(ClaimsPrincipal user, string permissionCode) =>
        user.Claims.Any(claim => claim.Type == "permission" && string.Equals(claim.Value, permissionCode, StringComparison.OrdinalIgnoreCase));
}

public static class OtaPermissionRules
{
    private static readonly string[] ViewRoles = ["Admin", "Owner", "Manager", "Staff", "Front Desk", "Reservation Staff"];
    private static readonly string[] ManageRoles = ["Admin", "Owner", "Manager"];
    private static readonly string[] HousekeepingRoles = ["Admin", "Owner", "Hotel Admin", "Manager", "Staff", "Housekeeping Staff", "Housekeeping Supervisor"];
    private static readonly string[] HousekeepingExecutionRoles = ["Admin", "Hotel Admin", "Manager", "Staff", "Housekeeping Staff", "Housekeeping Supervisor"];
    private static readonly string[] HousekeepingSupervisorRoles = ["Admin", "Hotel Admin", "Manager", "Housekeeping Supervisor"];
    private static readonly string[] MaintenanceRoles = ["Admin", "Owner", "Hotel Admin", "Manager", "Staff", "Maintenance Staff", "Maintenance Supervisor", "Housekeeping Staff", "Housekeeping Supervisor"];
    private static readonly string[] MaintenanceExecutionRoles = ["Admin", "Hotel Admin", "Manager", "Staff", "Maintenance Staff", "Maintenance Supervisor"];
    private static readonly string[] MaintenanceSupervisorRoles = ["Admin", "Hotel Admin", "Manager", "Maintenance Supervisor"];
    private static readonly string[] RoomBlockRoles = ["Admin", "Hotel Admin", "Manager", "Housekeeping Supervisor", "Maintenance Supervisor"];
    private static readonly string[] RoomStatusHistoryRoles = ["Admin", "Owner", "Hotel Admin", "Manager", "Housekeeping Supervisor", "Maintenance Supervisor"];
    private static readonly string[] FinanceViewRoles = ["Admin", "Owner", "Manager", "Accounts", "Accountant"];
    private static readonly string[] FinanceManageRoles = ["Admin", "Owner", "Manager", "Accounts", "Accountant"];
    private static readonly string[] FinanceCashierRoles = ["Admin", "Owner", "Manager", "Staff", "Front Desk", "Accounts", "Accountant"];
    private static readonly string[] LinenViewRoles = ["Admin", "Owner", "Hotel Admin", "Manager", "Staff", "Housekeeping Staff", "Housekeeping Supervisor", "Accounts", "Accountant"];
    private static readonly string[] LinenCreateRoles = ["Admin", "Owner", "Hotel Admin", "Manager", "Staff", "Housekeeping Staff", "Housekeeping Supervisor"];
    private static readonly string[] LinenPostRoles = ["Admin", "Owner", "Hotel Admin", "Manager", "Housekeeping Supervisor"];
    private static readonly string[] LinenFinanceRoles = ["Admin", "Owner", "Manager", "Accounts", "Accountant"];

    public static bool RoleAllows(ClaimsPrincipal user, string permissionCode)
    {
        if (permissionCode.StartsWith("housekeeping.", StringComparison.OrdinalIgnoreCase))
        {
            return HousekeepingRoleAllows(user, permissionCode);
        }

        if (permissionCode.StartsWith("maintenance.", StringComparison.OrdinalIgnoreCase))
        {
            return MaintenanceRoleAllows(user, permissionCode);
        }

        if (permissionCode.StartsWith("room.block.", StringComparison.OrdinalIgnoreCase))
        {
            return RoomBlockRoleAllows(user, permissionCode);
        }

        if (permissionCode.StartsWith("room.status.", StringComparison.OrdinalIgnoreCase))
        {
            return RoomStatusRoleAllows(user, permissionCode);
        }

        if (permissionCode.StartsWith("finance.", StringComparison.OrdinalIgnoreCase))
        {
            return FinanceRoleAllows(user, permissionCode);
        }

        if (permissionCode.StartsWith("linen.", StringComparison.OrdinalIgnoreCase))
        {
            return LinenRoleAllows(user, permissionCode);
        }

        if (!permissionCode.StartsWith("ota.", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (IsRawPayloadPermission(permissionCode))
        {
            return user.IsInRole("Admin") || HasPermission(user, ProductionPermissions.AdminManage);
        }

        if (permissionCode.EndsWith(".manage", StringComparison.OrdinalIgnoreCase))
        {
            return ManageRoles.Any(user.IsInRole);
        }

        return ViewRoles.Any(user.IsInRole);
    }

    private static bool HousekeepingRoleAllows(ClaimsPrincipal user, string permissionCode)
    {
        if (permissionCode.Equals("housekeeping.task.view", StringComparison.OrdinalIgnoreCase))
        {
            return HousekeepingRoles.Any(user.IsInRole);
        }

        if (permissionCode is "housekeeping.task.start" or "housekeeping.task.complete")
        {
            return HousekeepingExecutionRoles.Any(user.IsInRole);
        }

        return HousekeepingSupervisorRoles.Any(user.IsInRole);
    }

    private static bool MaintenanceRoleAllows(ClaimsPrincipal user, string permissionCode)
    {
        if (permissionCode is "maintenance.request.view" or "maintenance.request.create")
        {
            return MaintenanceRoles.Any(user.IsInRole);
        }

        if (permissionCode is "maintenance.request.start" or "maintenance.request.complete")
        {
            return MaintenanceExecutionRoles.Any(user.IsInRole);
        }

        return MaintenanceSupervisorRoles.Any(user.IsInRole);
    }

    private static bool RoomBlockRoleAllows(ClaimsPrincipal user, string permissionCode)
    {
        if (permissionCode.Equals("room.block.view", StringComparison.OrdinalIgnoreCase))
        {
            return HousekeepingRoles.Any(user.IsInRole) || MaintenanceRoles.Any(user.IsInRole);
        }

        return RoomBlockRoles.Any(user.IsInRole);
    }

    private static bool RoomStatusRoleAllows(ClaimsPrincipal user, string permissionCode)
    {
        if (permissionCode.Equals("room.status.history.view", StringComparison.OrdinalIgnoreCase))
        {
            return RoomStatusHistoryRoles.Any(user.IsInRole);
        }

        return RoomBlockRoles.Any(user.IsInRole);
    }

    private static bool FinanceRoleAllows(ClaimsPrincipal user, string permissionCode)
    {
        if (permissionCode is ProductionPermissions.FinanceCashierOpen or ProductionPermissions.FinanceCashierClose)
        {
            return FinanceCashierRoles.Any(user.IsInRole);
        }

        if (permissionCode.StartsWith("finance.report.", StringComparison.OrdinalIgnoreCase) ||
            permissionCode.EndsWith(".view", StringComparison.OrdinalIgnoreCase))
        {
            return FinanceViewRoles.Any(user.IsInRole);
        }

        return FinanceManageRoles.Any(user.IsInRole) || HasPermission(user, ProductionPermissions.AdminManage);
    }

    private static bool LinenRoleAllows(ClaimsPrincipal user, string permissionCode)
    {
        if (permissionCode.Equals(LinenPermissions.DamageLossCreateGuestCharge, StringComparison.OrdinalIgnoreCase))
        {
            return LinenFinanceRoles.Any(user.IsInRole) || HasPermission(user, ProductionPermissions.AdminManage);
        }

        if (permissionCode.EndsWith(".view", StringComparison.OrdinalIgnoreCase) ||
            permissionCode.Equals(LinenPermissions.DashboardView, StringComparison.OrdinalIgnoreCase) ||
            permissionCode.Equals(LinenPermissions.ReportView, StringComparison.OrdinalIgnoreCase))
        {
            return LinenViewRoles.Any(user.IsInRole);
        }

        if (permissionCode.EndsWith(".create", StringComparison.OrdinalIgnoreCase))
        {
            return LinenCreateRoles.Any(user.IsInRole);
        }

        return LinenPostRoles.Any(user.IsInRole) || HasPermission(user, ProductionPermissions.AdminManage);
    }

    private static bool HasPermission(ClaimsPrincipal user, string permissionCode) =>
        user.Claims.Any(claim => claim.Type == "permission" && string.Equals(claim.Value, permissionCode, StringComparison.OrdinalIgnoreCase));

    private static bool IsRawPayloadPermission(string permissionCode) =>
        permissionCode.Equals(ProductionPermissions.OtaRawPayloadView, StringComparison.OrdinalIgnoreCase) ||
        permissionCode.Equals(ProductionPermissions.OtaAriRawPayloadView, StringComparison.OrdinalIgnoreCase) ||
        permissionCode.Equals(ProductionPermissions.OtaModificationRawPayloadView, StringComparison.OrdinalIgnoreCase) ||
        permissionCode.Equals(ProductionPermissions.OtaSettlementRawPayloadView, StringComparison.OrdinalIgnoreCase) ||
        permissionCode.Equals(ProductionPermissions.ExpediaRawPayloadView, StringComparison.OrdinalIgnoreCase) ||
        permissionCode.Equals(ProductionPermissions.GoMmtRawPayloadView, StringComparison.OrdinalIgnoreCase);
}

public sealed class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
{
    public const string PolicyPrefix = "Permission:";

    public PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : base(options)
    {
    }

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(PolicyPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var permission = policyName[PolicyPrefix.Length..];
            return new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(permission))
                .Build();
        }

        return await base.GetPolicyAsync(policyName);
    }
}

public sealed class RequireHotelAccessAttribute : AuthorizeAttribute
{
    public RequireHotelAccessAttribute() => Policy = HotelAccessRequirement.PolicyName;
}

public sealed class HotelAccessRequirement : IAuthorizationRequirement
{
    public const string PolicyName = "hotel.access";
}

public sealed class HotelAccessAuthorizationHandler : AuthorizationHandler<HotelAccessRequirement>
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IIdentityAccessRepository _repository;

    public HotelAccessAuthorizationHandler(IHttpContextAccessor httpContextAccessor, IIdentityAccessRepository repository)
    {
        _httpContextAccessor = httpContextAccessor;
        _repository = repository;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, HotelAccessRequirement requirement)
    {
        if (context.User.IsInRole("Admin"))
        {
            context.Succeed(requirement);
            return;
        }

        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null) return;

        var userIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdValue, out var userId)) return;

        var hotelId = await TryResolveHotelIdAsync(httpContext);
        if (hotelId is null) return;

        if (HasHotelAccessClaim(context.User, hotelId.Value) ||
            await _repository.HasHotelAccessAsync(userId, hotelId.Value, httpContext.RequestAborted))
        {
            context.Succeed(requirement);
        }
    }

    private static async Task<Guid?> TryResolveHotelIdAsync(HttpContext context)
    {
        if (context.Request.RouteValues.TryGetValue("hotelId", out var routeValue) &&
            Guid.TryParse(Convert.ToString(routeValue), out var routeHotelId))
        {
            return routeHotelId;
        }

        if (context.Request.Query.TryGetValue("hotelId", out var queryValue) &&
            Guid.TryParse(queryValue.ToString(), out var queryHotelId))
        {
            return queryHotelId;
        }

        if (context.Request.ContentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true &&
            context.Request.Body.CanRead)
        {
            try
            {
                context.Request.EnableBuffering();
                using var document = await JsonDocument.ParseAsync(context.Request.Body, cancellationToken: context.RequestAborted);
                context.Request.Body.Position = 0;
                if (document.RootElement.ValueKind == JsonValueKind.Object &&
                    document.RootElement.TryGetProperty("hotelId", out var hotelProperty) &&
                    Guid.TryParse(hotelProperty.GetString(), out var bodyHotelId))
                {
                    return bodyHotelId;
                }
            }
            catch (JsonException)
            {
                context.Request.Body.Position = 0;
            }
        }

        return null;
    }

    private static bool HasHotelAccessClaim(ClaimsPrincipal user, Guid hotelId) =>
        user.Claims
            .Where(claim => claim.Type is "hotel_id" or "hotel_access" or "hotel")
            .SelectMany(claim => claim.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Any(value => Guid.TryParse(value, out var claimHotelId) && claimHotelId == hotelId);
}
