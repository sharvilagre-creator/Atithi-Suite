using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Configuration;

namespace AtithiSuite.Application.Services;

internal static class RefreshTokenLifetimePolicy
{
    private static readonly string[] HighRiskPermissions =
    [
        "admin.manage",
        "permission.manage",
        "role.manage",
        "user.manage",
        "hotel-access.manage",
        "session.manage",
        "finance.export",
        "finance.period.lock",
        "finance.period.reopen",
        "finance.cashier.approve",
        "payment.refund"
    ];

    public static DateTime ResolveExpiresOnUtc(
        IdentityContextRecord context,
        IConfiguration configuration,
        string sessionType,
        DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        return now.Add(ResolveLifetime(context, configuration, sessionType));
    }

    public static bool IsIdleExpired(
        IdentityRefreshTokenRecord token,
        IdentityContextRecord context,
        IConfiguration configuration,
        string sessionType,
        DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        return token.CreatedOnUtc.Add(ResolveIdleTimeout(context, configuration, sessionType)) <= now;
    }

    private static TimeSpan ResolveLifetime(IdentityContextRecord context, IConfiguration configuration, string sessionType)
    {
        if (sessionType.Equals("CustomerWeb", StringComparison.OrdinalIgnoreCase) ||
            context.User.UserType.Equals("Customer", StringComparison.OrdinalIgnoreCase))
        {
            return TimeSpan.FromDays(ReadInt(configuration, "Jwt:RefreshTokenPolicy:CustomerDays", 30));
        }

        if (IsHighRisk(context))
        {
            return TimeSpan.FromHours(ReadInt(configuration, "Jwt:RefreshTokenPolicy:HighRiskHours", 8));
        }

        if (IsOwner(context))
        {
            return TimeSpan.FromDays(ReadInt(configuration, "Jwt:RefreshTokenPolicy:OwnerDays", 3));
        }

        if (IsStaffOrAdmin(context))
        {
            return TimeSpan.FromHours(ReadInt(configuration, "Jwt:RefreshTokenPolicy:StaffAdminHours", 12));
        }

        return TimeSpan.FromDays(ReadInt(configuration, "Jwt:RefreshTokenPolicy:DefaultDays", ReadInt(configuration, "Jwt:RefreshTokenDays", 1)));
    }

    private static TimeSpan ResolveIdleTimeout(IdentityContextRecord context, IConfiguration configuration, string sessionType)
    {
        if (sessionType.Equals("CustomerWeb", StringComparison.OrdinalIgnoreCase) ||
            context.User.UserType.Equals("Customer", StringComparison.OrdinalIgnoreCase))
        {
            return TimeSpan.FromMinutes(ReadInt(configuration, "Jwt:IdleTimeoutMinutes:Customer", 1440));
        }

        if (IsHighRisk(context))
        {
            return TimeSpan.FromMinutes(ReadInt(configuration, "Jwt:IdleTimeoutMinutes:HighRisk", 30));
        }

        if (IsOwner(context))
        {
            return TimeSpan.FromMinutes(ReadInt(configuration, "Jwt:IdleTimeoutMinutes:Owner", 180));
        }

        if (IsStaffOrAdmin(context))
        {
            return TimeSpan.FromMinutes(ReadInt(configuration, "Jwt:IdleTimeoutMinutes:StaffAdmin", 60));
        }

        return TimeSpan.FromMinutes(ReadInt(configuration, "Jwt:IdleTimeoutMinutes:Default", 60));
    }

    private static bool IsHighRisk(IdentityContextRecord context)
    {
        if (context.User.UserType.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)) return true;
        if (context.Roles.Any(role =>
                role.RoleName.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                role.RoleCode.Equals("SUPER_ADMIN", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return context.Permissions.Any(permission =>
            HighRiskPermissions.Any(highRisk =>
                permission.PermissionCode.Equals(highRisk, StringComparison.OrdinalIgnoreCase)));
    }

    private static bool IsOwner(IdentityContextRecord context) =>
        context.User.UserType.Equals("Owner", StringComparison.OrdinalIgnoreCase) ||
        context.Roles.Any(role =>
            role.RoleName.Equals("Owner", StringComparison.OrdinalIgnoreCase) ||
            role.RoleCode.Equals("OWNER", StringComparison.OrdinalIgnoreCase));

    private static bool IsStaffOrAdmin(IdentityContextRecord context)
    {
        var userType = context.User.UserType;
        if (userType.Equals("HotelAdmin", StringComparison.OrdinalIgnoreCase) ||
            userType.Equals("Manager", StringComparison.OrdinalIgnoreCase) ||
            userType.Equals("Staff", StringComparison.OrdinalIgnoreCase) ||
            userType.Equals("ApiClient", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return context.Roles.Any(role =>
            role.RoleName.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
            role.RoleName.Contains("Manager", StringComparison.OrdinalIgnoreCase) ||
            role.RoleName.Contains("Staff", StringComparison.OrdinalIgnoreCase));
    }

    private static int ReadInt(IConfiguration configuration, string key, int fallback) =>
        int.TryParse(configuration[key], out var value) && value > 0 ? value : fallback;
}
