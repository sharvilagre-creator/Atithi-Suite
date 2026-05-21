using AtithiSuite.Core.Entities;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.API.Tests.TestSupport;

public static class CustomerApiTestData
{
    public static readonly Guid CustomerUserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly Guid CustomerId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    public static readonly Guid BookingId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    public const string BookingNumber = "WEB-000123";

    public static void SeedCustomerUser(AppDbContext context)
    {
        var now = DateTime.UtcNow;
        context.Users.Add(new User
        {
            UserId = CustomerUserId,
            FirstName = "Asha",
            LastName = "Patel",
            Email = "asha@example.test",
            Phone = "+919876543210",
            PasswordHash = "not-used",
            IsActive = true,
            CreatedAt = now
        });
    }
}
