using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.Application.Tests.BookingOperations;

public sealed class BookingModificationQuoteServiceTests
{
    private static readonly Guid BookingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid RoomTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid RatePlanId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid ActorId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly byte[] RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];

    [Fact]
    public async Task QuoteModification_RequiresMatchingRowVersionAndReturnsPaymentImpact()
    {
        var repository = new FakeBookingOperationsRepository();
        var service = Service(repository);

        var quote = await service.QuoteModificationAsync(BookingId, ValidRequest(), ActorId);

        Assert.Equal(BookingId, quote.BookingId);
        Assert.Equal(2, quote.OldStay.TotalNights);
        Assert.Equal(3, quote.NewStay.TotalNights);
        Assert.Equal(10000m, quote.OldTotalAmount);
        Assert.Equal(15000m, quote.NewTotalAmount);
        Assert.Equal(5000m, quote.DifferenceAmount);
        Assert.Equal(5000m, quote.BalanceDifferenceAmount);
        Assert.Equal(0m, quote.RefundDueAmount);
        Assert.Equal("PreviewOnly", quote.AvailabilityStatus);
        Assert.DoesNotContain(quote.Warnings, warning => warning.Contains("Apply is disabled", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ApplyModification_UsesRepositoryWorkflowAndReturnsAppliedImpact()
    {
        var repository = new FakeBookingOperationsRepository();
        var service = Service(repository);

        var result = await service.ApplyModificationAsync(BookingId, ValidRequest(), ActorId);

        Assert.Equal(BookingId, result.BookingId);
        Assert.Equal("BK-1001", result.BookingNumber);
        Assert.Equal("Applied", result.AvailabilityStatus);
        Assert.Equal("PartiallyPaid", result.PaymentStatus);
        Assert.Equal(15000m, result.NewTotalAmount);
        Assert.Equal(5000m, result.DifferenceAmount);
        Assert.Equal(Convert.ToBase64String([8, 7, 6, 5, 4, 3, 2, 1]), result.BookingRowVersion);
        Assert.NotNull(repository.LastApplyCommand);
        Assert.Equal(RoomTypeId, repository.LastApplyCommand.RoomTypeId);
        Assert.Equal("Guest requested one extra night.", repository.LastApplyCommand.Reason);
    }

    [Fact]
    public async Task ApplyModification_MapsRepositoryConflict()
    {
        var repository = new FakeBookingOperationsRepository
        {
            ApplyRecord = new BookingOperationsModificationApplyRecord
            {
                Conflict = true,
                Message = "Inventory is not available."
            }
        };
        var service = Service(repository);

        var ex = await Assert.ThrowsAsync<BookingOperationsConflictException>(() =>
            service.ApplyModificationAsync(BookingId, ValidRequest(), ActorId));

        Assert.Contains("Inventory", ex.Message);
    }

    [Fact]
    public async Task QuoteModification_RejectsStaleRowVersion()
    {
        var service = Service(new FakeBookingOperationsRepository());
        var request = ValidRequest();
        request.BookingRowVersion = Convert.ToBase64String([9, 9, 9]);

        var ex = await Assert.ThrowsAsync<BookingOperationsConflictException>(() =>
            service.QuoteModificationAsync(BookingId, request, ActorId));

        Assert.Contains("Refresh", ex.Message);
    }

    [Theory]
    [InlineData("CheckedOut")]
    [InlineData("Cancelled")]
    [InlineData("NoShow")]
    public async Task QuoteModification_BlocksClosedStatuses(string status)
    {
        var repository = new FakeBookingOperationsRepository
        {
            QuoteRecord = QuoteRecord(status)
        };
        var service = Service(repository);

        var ex = await Assert.ThrowsAsync<BookingOperationsValidationException>(() =>
            service.QuoteModificationAsync(BookingId, ValidRequest(), ActorId));

        Assert.Contains("does not allow stay modification preview", ex.Message);
    }

    [Fact]
    public async Task QuoteModification_RequiresReason()
    {
        var service = Service(new FakeBookingOperationsRepository());
        var request = ValidRequest();
        request.Reason = "";

        var ex = await Assert.ThrowsAsync<BookingOperationsValidationException>(() =>
            service.QuoteModificationAsync(BookingId, request, ActorId));

        Assert.Contains("reason", ex.Errors.Keys);
    }

    private static BookingOperationsService Service(IBookingOperationsRepository repository) =>
        new(repository, NullLogger<BookingOperationsService>.Instance);

    private static BookingModificationQuoteRequest ValidRequest() => new()
    {
        BookingRowVersion = Convert.ToBase64String(RowVersion),
        CheckInDate = new DateOnly(2026, 6, 10),
        CheckoutDate = new DateOnly(2026, 6, 13),
        RoomTypeId = RoomTypeId,
        RatePlanId = RatePlanId,
        NumberOfRooms = 1,
        Adults = 2,
        Children = 0,
        Reason = "Guest requested one extra night."
    };

    private static BookingOperationsModificationQuoteRecord QuoteRecord(string status = "Confirmed") => new()
    {
        BookingId = BookingId,
        CheckInDate = new DateOnly(2026, 6, 10),
        CheckoutDate = new DateOnly(2026, 6, 12),
        TotalRooms = 1,
        BookingStatus = status,
        GrandTotalAmount = 10000m,
        TaxAmount = 1200m,
        PaidAmount = 6000m,
        BalanceAmount = 4000m,
        RoomSummary = "1 Deluxe Room",
        RowVersion = RowVersion
    };

    private sealed class FakeBookingOperationsRepository : IBookingOperationsRepository
    {
        public BookingOperationsModificationQuoteRecord? QuoteRecord { get; init; } = BookingModificationQuoteServiceTests.QuoteRecord();
        public BookingOperationsStayModificationCommand? LastApplyCommand { get; private set; }
        public BookingOperationsModificationApplyRecord ApplyRecord { get; init; } = new()
        {
            Updated = true,
            BookingId = BookingId,
            BookingNumber = "BK-1001",
            OldCheckInDate = new DateOnly(2026, 6, 10),
            OldCheckoutDate = new DateOnly(2026, 6, 12),
            NewCheckInDate = new DateOnly(2026, 6, 10),
            NewCheckoutDate = new DateOnly(2026, 6, 13),
            OldRoomSummary = "1 Deluxe Room",
            NewRoomSummary = "1 Deluxe Room",
            OldTotalAmount = 10000m,
            NewTotalAmount = 15000m,
            OldTaxAmount = 1200m,
            NewTaxAmount = 1800m,
            OldBalanceAmount = 4000m,
            NewBalanceAmount = 9000m,
            RefundDueAmount = 0m,
            PaymentStatus = "PartiallyPaid",
            AvailabilityStatus = "Applied",
            BookingRowVersion = [8, 7, 6, 5, 4, 3, 2, 1],
            AppliedOnUtc = new DateTime(2026, 6, 10, 8, 0, 0, DateTimeKind.Utc)
        };

        public Task<BookingOperationsListResult> SearchAsync(BookingOperationsListCommand command, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BookingOperationsDetailRecord?> GetDetailAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BookingOperationsUpdateResult> UpdateBasicAsync(Guid bookingId, BookingOperationsBasicUpdateCommand command, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BookingOperationsUpdateResult> UpdateCustomerAsync(Guid bookingId, BookingOperationsCustomerUpdateCommand command, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BookingOperationsUpdateResult> UpdateGuestsAsync(Guid bookingId, BookingOperationsGuestUpdateCommand command, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<BookingOperationsModificationQuoteRecord?> GetModificationQuoteBaseAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            Task.FromResult(QuoteRecord);

        public Task<BookingOperationsModificationApplyRecord> ApplyStayModificationAsync(Guid bookingId, BookingOperationsStayModificationCommand command, CancellationToken cancellationToken = default)
        {
            LastApplyCommand = command;
            return Task.FromResult(ApplyRecord);
        }
    }
}
