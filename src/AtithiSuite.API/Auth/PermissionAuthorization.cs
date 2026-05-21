using System.Security.Claims;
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
        if (context.User.IsInRole("Admin") ||
            context.User.HasClaim("permission", requirement.PermissionCode) ||
            context.User.Claims.Any(c => c.Type == "permission" && string.Equals(c.Value, requirement.PermissionCode, StringComparison.OrdinalIgnoreCase)))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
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

        if (!TryResolveHotelId(httpContext, out var hotelId)) return;

        if (await _repository.HasHotelAccessAsync(userId, hotelId, httpContext.RequestAborted))
        {
            context.Succeed(requirement);
        }
    }

    private static bool TryResolveHotelId(HttpContext context, out Guid hotelId)
    {
        hotelId = Guid.Empty;
        if (context.Request.RouteValues.TryGetValue("hotelId", out var routeValue) &&
            Guid.TryParse(Convert.ToString(routeValue), out hotelId))
        {
            return true;
        }

        if (context.Request.Query.TryGetValue("hotelId", out var queryValue) &&
            Guid.TryParse(queryValue.ToString(), out hotelId))
        {
            return true;
        }

        return false;
    }
}
