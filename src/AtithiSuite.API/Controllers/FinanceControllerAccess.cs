using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Controllers;

internal static class FinanceControllerAccess
{
    internal static async Task<bool> HasHotelAccessAsync(ClaimsPrincipal user, IIdentityAccessRepository repository, Guid hotelId, CancellationToken cancellationToken)
    {
        if (user.IsInRole("Admin"))
        {
            return true;
        }

        if (HasHotelAccessClaim(user, hotelId))
        {
            return true;
        }

        var value = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) &&
            await repository.HasHotelAccessAsync(userId, hotelId, cancellationToken);
    }

    internal static bool CanUseGlobalScope(ClaimsPrincipal user) =>
        user.IsInRole("Admin") || user.Claims.Any(claim =>
            claim.Type == "permission" &&
            string.Equals(claim.Value, ProductionPermissions.AdminManage, StringComparison.OrdinalIgnoreCase));

    private static bool HasHotelAccessClaim(ClaimsPrincipal user, Guid hotelId) =>
        user.Claims
            .Where(claim => claim.Type is "hotel_id" or "hotel_access" or "hotel")
            .SelectMany(claim => claim.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Any(value => Guid.TryParse(value, out var claimHotelId) && claimHotelId == hotelId);
}
