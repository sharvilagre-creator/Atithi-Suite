using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.Application.Tests.BookingOperations;

public sealed class BookingEditStatusMatrixTests
{
    private static readonly Guid BookingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ActorId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public static IEnumerable<object[]> StatusActions =>
    [
        ["Draft", new[] { "editBooking", "collectPayment", "cancel", "addNote", "viewHistory" }, new[] { "modifyStay", "checkIn", "checkout" }],
        ["Hold", new[] { "editBooking", "collectPayment", "cancel", "addNote", "viewHistory" }, new[] { "modifyStay", "checkIn", "checkout" }],
        ["PendingPayment", new[] { "editBooking", "collectPayment", "cancel", "addNote", "viewHistory" }, new[] { "modifyStay", "checkIn", "checkout" }],
        ["Confirmed", new[] { "editBooking", "modifyStay", "assignRoom", "collectPayment", "checkIn", "cancel", "markNoShow", "addNote", "viewHistory" }, new[] { "checkout", "changeRoom" }],
        ["CheckedIn", new[] { "editBooking", "modifyStay", "changeRoom", "collectPayment", "checkout", "viewFolio", "addNote", "viewHistory" }, new[] { "checkIn", "cancel", "markNoShow" }],
        ["CheckedOut", new[] { "viewFolio", "viewInvoice", "addNote", "viewHistory" }, new[] { "editBooking", "modifyStay", "collectPayment", "checkIn", "checkout", "cancel" }],
        ["Cancelled", new[] { "addNote", "viewHistory" }, new[] { "editBooking", "modifyStay", "collectPayment", "checkIn", "checkout", "cancel" }],
        ["NoShow", new[] { "addNote", "viewHistory" }, new[] { "editBooking", "modifyStay", "collectPayment", "checkIn", "checkout", "cancel" }],
        ["Expired", new[] { "viewHistory" }, new[] { "editBooking", "modifyStay", "collectPayment", "checkIn", "checkout", "cancel", "addNote" }]
    ];

    [Theory]
    [MemberData(nameof(StatusActions))]
    public async Task GetDetail_ReturnsStatusAwareActionMatrix(string status, string[] expectedEnabled, string[] expectedDisabled)
    {
        var service = new BookingOperationsService(
            new FakeBookingOperationsRepository(status),
            NullLogger<BookingOperationsService>.Instance);

        var detail = await service.GetDetailAsync(BookingId, ActorId);

        var enabledKeys = detail.Actions.Where(action => action.Enabled).Select(action => action.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var key in expectedEnabled)
        {
            Assert.Contains(key, enabledKeys);
        }

        foreach (var key in expectedDisabled)
        {
            Assert.DoesNotContain(key, enabledKeys);
        }

        Assert.Equal(status, detail.Booking.BookingStatus);
        Assert.NotEmpty(detail.Actions);
        Assert.All(detail.Actions, action => Assert.False(string.IsNullOrWhiteSpace(action.Label)));
    }

    [Fact]
    public async Task GetDetail_IncludesHeaderStateUsedByActionMatrix()
    {
        var service = new BookingOperationsService(
            new FakeBookingOperationsRepository("CheckedOut"),
            NullLogger<BookingOperationsService>.Instance);

        var detail = await service.GetDetailAsync(BookingId, ActorId);

        Assert.Equal("Closed", detail.Booking.FolioStatus);
        Assert.Equal("Generated", detail.Booking.InvoiceStatus);
        Assert.Equal("109", detail.Booking.RoomNumberSummary);
        Assert.True(detail.Booking.HasOtaSource);
        Assert.True(detail.Permissions.CanViewInvoice);
    }

    private sealed class FakeBookingOperationsRepository(string status) : IBookingOperationsRepository
    {
        public Task<BookingOperationsListResult> SearchAsync(BookingOperationsListCommand command, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BookingOperationsDetailRecord?> GetDetailAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult<BookingOperationsDetailRecord?>(Detail(status));

        public Task<BookingOperationsUpdateResult> UpdateBasicAsync(Guid bookingId, BookingOperationsBasicUpdateCommand command, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BookingOperationsUpdateResult> UpdateCustomerAsync(Guid bookingId, BookingOperationsCustomerUpdateCommand command, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BookingOperationsUpdateResult> UpdateGuestsAsync(Guid bookingId, BookingOperationsGuestUpdateCommand command, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BookingOperationsModificationQuoteRecord?> GetModificationQuoteBaseAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BookingOperationsModificationApplyRecord> ApplyStayModificationAsync(Guid bookingId, BookingOperationsStayModificationCommand command, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private static BookingOperationsDetailRecord Detail(string status) => new()
    {
        Booking = new BookingOperationsHeaderRecord
        {
            BookingId = BookingId,
            BookingNumber = "BK-2026-000777",
            HotelId = HotelId,
            HotelName = "Sunshine Grand Hotel",
            BookingType = "OTA",
            BookingSourceName = "Go-MMT",
            SourceReferenceNumber = "GOMMT-123",
            BookingStatus = status,
            PaymentStatus = "PartiallyPaid",
            PrimaryGuestName = "Sham Kanse",
            MobileNumber = "9028139490",
            Email = "guest@example.com",
            CheckInDate = new DateOnly(2026, 6, 19),
            CheckoutDate = new DateOnly(2026, 6, 21),
            TotalNights = 2,
            RoomSummary = "1 Suite Room",
            RoomTypeSummary = "Suite Room",
            RoomNumberSummary = "109",
            BedTypeSummary = "King",
            Rooms = 1,
            Adults = 2,
            Children = 0,
            Infants = 0,
            GrandTotalAmount = 12000m,
            PaidAmount = 5000m,
            BalanceAmount = status is "CheckedOut" or "Cancelled" or "NoShow" or "Expired" ? 0m : 7000m,
            RefundDueAmount = 0m,
            FolioStatus = status == "CheckedOut" ? "Closed" : "Open",
            InvoiceStatus = status == "CheckedOut" ? "Generated" : null,
            CreatedOnUtc = new DateTime(2026, 6, 10, 8, 0, 0, DateTimeKind.Utc),
            LastModifiedOnUtc = new DateTime(2026, 6, 11, 8, 0, 0, DateTimeKind.Utc),
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        }
    };
}
