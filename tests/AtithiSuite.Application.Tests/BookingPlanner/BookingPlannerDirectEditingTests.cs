using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.BookingPlanner;

public sealed class BookingPlannerDirectEditingTests
{
    private static readonly Guid BookingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ActorId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly byte[] RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];

    [Fact]
    public async Task QuickView_ValidatesBookingId()
    {
        var service = new BookingPlannerService(new RecordingBookingPlannerRepository());

        var ex = await Assert.ThrowsAsync<BookingPlannerValidationException>(() =>
            service.GetQuickViewAsync(Guid.Empty, HotelId, ActorId));

        Assert.Contains("bookingId", ex.Errors.Keys);
    }

    [Fact]
    public async Task QuickView_MapsAllowedActionsAndRowVersionFromBackend()
    {
        var repository = new RecordingBookingPlannerRepository
        {
            QuickViewRecord = new BookingPlannerQuickViewRecord
            {
                BookingId = BookingId,
                BookingNumber = "BK-2026-000101",
                GuestName = "Raj Patel",
                BookingStatus = "Confirmed",
                PaymentStatus = "Paid",
                CheckInDate = new DateOnly(2026, 5, 10),
                CheckoutDate = new DateOnly(2026, 5, 13),
                BalanceAmount = 0,
                BookingRowVersion = RowVersion,
                AllowedActions = ["QuickView", "EditBooking", "CollectPayment", "CheckIn"]
            }
        };
        var service = new BookingPlannerService(repository);

        var response = await service.GetQuickViewAsync(BookingId, HotelId, ActorId);

        Assert.NotNull(response);
        Assert.Equal("BK-2026-000101", response!.BookingNumber);
        Assert.Contains("CollectPayment", response.AllowedActions);
        Assert.Equal(Convert.ToBase64String(RowVersion), response.BookingRowVersion);
    }
}
