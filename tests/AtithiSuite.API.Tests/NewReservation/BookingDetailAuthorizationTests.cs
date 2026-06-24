using System.Reflection;
using AtithiSuite.API.Auth;
using AtithiSuite.API.Controllers;
using AtithiSuite.Application.DTOs.Booking;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public sealed class BookingDetailAuthorizationTests
{
    [Fact]
    public void BookingIdOnlyOperations_RequirePermissionAndPostLoadHotelAccess()
    {
        AssertActionPermission(nameof(BookingsV1Controller.GetDetail), ProductionPermissions.BookingView);
        AssertActionPermission(nameof(BookingsV1Controller.QuoteModification), ProductionPermissions.BookingEdit);
        AssertActionPermission(nameof(BookingsV1Controller.ApplyModification), ProductionPermissions.BookingModifyStay);

        var source = File.ReadAllText(Path.Combine(
            FindRepositoryRoot(),
            "src",
            "AtithiSuite.API",
            "Controllers",
            "BookingsV1Controller.cs"));

        Assert.True(CountOccurrences(source, "FinanceControllerAccess.HasHotelAccessAsync(User, _identityAccess, detail.Booking.HotelId") >= 3);
        Assert.Contains("return Forbid();", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DetailResponse_ExposesStatusAwarePermissionsAndActions()
    {
        Assert.NotNull(typeof(BookingOperationsDetailResponse).GetProperty(nameof(BookingOperationsDetailResponse.Permissions)));
        Assert.NotNull(typeof(BookingOperationsDetailResponse).GetProperty(nameof(BookingOperationsDetailResponse.Actions)));

        var actionProperties = typeof(BookingOperationsAction).GetProperties().Select(property => property.Name).ToHashSet();
        Assert.Contains(nameof(BookingOperationsAction.Key), actionProperties);
        Assert.Contains(nameof(BookingOperationsAction.Label), actionProperties);
        Assert.Contains(nameof(BookingOperationsAction.Visible), actionProperties);
        Assert.Contains(nameof(BookingOperationsAction.Enabled), actionProperties);
        Assert.Contains(nameof(BookingOperationsAction.Reason), actionProperties);
        Assert.Contains(nameof(BookingOperationsAction.PermissionCode), actionProperties);
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (Directory.Exists(Path.Combine(current.FullName, "src")) &&
                Directory.Exists(Path.Combine(current.FullName, "tests")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Repository root could not be located from test output path.");
    }

    private static void AssertActionPermission(string actionName, string permission)
    {
        var method = typeof(BookingsV1Controller).GetMethod(actionName)!;
        var authorizePolicies = method.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .Concat(typeof(BookingsV1Controller).GetCustomAttributes<AuthorizeAttribute>(inherit: true))
            .Select(attribute => attribute.Policy)
            .ToArray();

        Assert.Contains(PermissionPolicyProvider.PolicyPrefix + permission, authorizePolicies);
    }

    private static int CountOccurrences(string source, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = source.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }
}
