using System.Security.Claims;
using System.Text.Json;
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
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.Claims.Any(c => c.Type == "permission" && string.Equals(c.Value, requirement.PermissionCode, StringComparison.OrdinalIgnoreCase)) ||
            OtaPermissionRules.RoleAllows(context.User, requirement.PermissionCode))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public static class OtaPermissionRules
{
    private static readonly string[] ViewRoles = ["Admin", "Owner", "Manager", "Staff", "Front Desk", "Reservation Staff"];
    private static readonly string[] ManageRoles = ["Admin", "Owner", "Manager"];

    public static bool RoleAllows(ClaimsPrincipal user, string permissionCode)
    {
        if (!permissionCode.StartsWith("ota.", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (permissionCode.Equals(ProductionPermissions.OtaRawPayloadView, StringComparison.OrdinalIgnoreCase))
        {
            return user.IsInRole("Admin") || HasPermission(user, ProductionPermissions.AdminManage);
        }

        if (permissionCode.EndsWith(".manage", StringComparison.OrdinalIgnoreCase))
        {
            return ManageRoles.Any(user.IsInRole);
        }

        return ViewRoles.Any(user.IsInRole);
    }

    private static bool HasPermission(ClaimsPrincipal user, string permissionCode) =>
        user.Claims.Any(claim => claim.Type == "permission" && string.Equals(claim.Value, permissionCode, StringComparison.OrdinalIgnoreCase));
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
