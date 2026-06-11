using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class NewReservationValidationTests
{
    [Fact]
    public async Task CreateAsync_RejectsInvalidDatesBeforeQuoteOrRepository()
    {
        var request = NewReservationTestData.Request();
        request.CheckoutDate = request.CheckInDate;
        var quoteService = new StubBookingQuoteService(NewReservationTestData.Quote());
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(repository, quoteService, NullLogger<NewReservationService>.Instance);

        var ex = await Assert.ThrowsAsync<NewReservationValidationException>(() =>
            service.CreateAsync(request, Guid.NewGuid()));

        Assert.Contains("checkoutDate", ex.Errors.Keys);
        Assert.Equal(0, quoteService.Calls);
        Assert.Equal(0, repository.CreateCalls);
    }

    [Fact]
    public async Task CreateAsync_RejectsInvalidPartyAndRoomCountsBeforeQuoteOrRepository()
    {
        var request = NewReservationTestData.Request();
        request.Adults = 0;
        request.Children = -1;
        request.Infants = -1;
        request.Rooms = 0;
        request.TotalRooms = 0;
        var quoteService = new StubBookingQuoteService(NewReservationTestData.Quote());
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(repository, quoteService, NullLogger<NewReservationService>.Instance);

        var ex = await Assert.ThrowsAsync<NewReservationValidationException>(() =>
            service.CreateAsync(request, Guid.NewGuid()));

        Assert.Contains("adults", ex.Errors.Keys);
        Assert.Contains("children", ex.Errors.Keys);
        Assert.Contains("infants", ex.Errors.Keys);
        Assert.Contains("rooms", ex.Errors.Keys);
        Assert.Contains("totalRooms", ex.Errors.Keys);
        Assert.Equal(0, quoteService.Calls);
        Assert.Equal(0, repository.CreateCalls);
    }

    [Fact]
    public async Task CreateAsync_RejectsMissingPrimaryGuest()
    {
        var request = NewReservationTestData.Request();
        request.Guests[0].IsPrimary = false;
        var service = new NewReservationService(
            new RecordingNewReservationRepository(),
            new StubBookingQuoteService(NewReservationTestData.Quote()),
            NullLogger<NewReservationService>.Instance);

        var ex = await Assert.ThrowsAsync<NewReservationValidationException>(() =>
            service.CreateAsync(request, Guid.NewGuid()));

        Assert.Contains("guests", ex.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_BuildsDailyRatesForStayedDatesOnly()
    {
        var request = NewReservationTestData.Request();
        var quote = NewReservationTestData.Quote();
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(
            repository,
            new StubBookingQuoteService(quote),
            NullLogger<NewReservationService>.Instance);

        await service.CreateAsync(request, Guid.NewGuid());

        Assert.NotNull(repository.LastCreateCommand);
        Assert.Equal(3, repository.LastCreateCommand.DailyRates.Count);
        Assert.Contains(repository.LastCreateCommand.DailyRates, x => x.StayDate == request.CheckInDate);
        Assert.DoesNotContain(repository.LastCreateCommand.DailyRates, x => x.StayDate == request.CheckoutDate);
        Assert.All(repository.LastCreateCommand.DailyRates, x =>
            Assert.True(x.StayDate >= request.CheckInDate && x.StayDate < request.CheckoutDate));
    }

    [Fact]
    public async Task CreateAsync_WithMultipleAssignedRoomLines_BuildsDistinctRoomCommands()
    {
        var request = TwoRoomRequest();
        request.BookingAction = "ConfirmAndCheckIn";
        request.ConfirmBooking = true;
        var quote = TwoRoomQuote();
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(
            repository,
            new StubBookingQuoteService(quote),
            NullLogger<NewReservationService>.Instance);

        await service.CreateAsync(request, Guid.NewGuid());

        Assert.NotNull(repository.LastCreateCommand);
        Assert.Equal(2, repository.LastCreateCommand.Rooms);
        Assert.Equal(2, repository.LastCreateCommand.TotalRooms);
        Assert.Null(repository.LastCreateCommand.AssignedRoomId);
        Assert.Collection(
            repository.LastCreateCommand.RoomLines,
            line =>
            {
                Assert.Equal(1, line.LineNumber);
                Assert.Equal(NewReservationTestData.RoomId, line.RoomId);
                Assert.Equal(1, line.NumberOfRooms);
            },
            line =>
            {
                Assert.Equal(2, line.LineNumber);
                Assert.Equal(NewReservationTestData.SecondRoomId, line.RoomId);
                Assert.Equal(1, line.NumberOfRooms);
            });
    }

    [Fact]
    public async Task CreateAsync_WithPartiallyAssignedMultipleRoomLines_DoesNotPromoteFirstRoomToTopLevelFallback()
    {
        var request = TwoRoomRequest();
        request.BookingAction = "ConfirmBooking";
        request.ConfirmBooking = true;
        request.RoomLines[1].RoomId = null;
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(
            repository,
            new StubBookingQuoteService(TwoRoomQuote()),
            NullLogger<NewReservationService>.Instance);

        await service.CreateAsync(request, Guid.NewGuid());

        Assert.NotNull(repository.LastCreateCommand);
        Assert.Null(repository.LastCreateCommand.AssignedRoomId);
        Assert.Collection(
            repository.LastCreateCommand.RoomLines,
            line => Assert.Equal(NewReservationTestData.RoomId, line.RoomId),
            line => Assert.Null(line.RoomId));
    }

    [Fact]
    public async Task CreateAsync_WithMixedRoomTypes_BuildsLinePricedRoomCommands()
    {
        var request = TwoRoomRequest();
        request.RoomLines[1].RoomTypeId = NewReservationTestData.SecondRoomTypeId;
        request.RoomLines[1].RatePlanId = NewReservationTestData.SecondRatePlanId;
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(
            repository,
            new StubBookingQuoteService(MixedRoomQuote),
            NullLogger<NewReservationService>.Instance);

        await service.CreateAsync(request, Guid.NewGuid());

        Assert.NotNull(repository.LastCreateCommand);
        Assert.Equal(NewReservationTestData.RoomTypeId, repository.LastCreateCommand.RoomTypeId);
        Assert.Equal(NewReservationTestData.RatePlanId, repository.LastCreateCommand.RatePlanId);
        Assert.Collection(
            repository.LastCreateCommand.RoomLines,
            line =>
            {
                Assert.Equal(NewReservationTestData.RoomTypeId, line.RoomTypeId);
                Assert.Equal(NewReservationTestData.RatePlanId, line.RatePlanId);
                Assert.Equal(10640m, line.LineTotalAmount);
            },
            line =>
            {
                Assert.Equal(NewReservationTestData.SecondRoomTypeId, line.RoomTypeId);
                Assert.Equal(NewReservationTestData.SecondRatePlanId, line.RatePlanId);
                Assert.Equal(3920m, line.LineTotalAmount);
            });
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateAssignedRoomsBeforeQuoteOrRepository()
    {
        var request = TwoRoomRequest();
        request.BookingAction = "ConfirmAndCheckIn";
        request.RoomLines[1].RoomId = NewReservationTestData.RoomId;
        var quoteService = new StubBookingQuoteService(TwoRoomQuote());
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(repository, quoteService, NullLogger<NewReservationService>.Instance);

        var ex = await Assert.ThrowsAsync<NewReservationValidationException>(() =>
            service.CreateAsync(request, Guid.NewGuid()));

        Assert.Contains("roomLines", ex.Errors.Keys);
        Assert.Contains(ex.Errors["roomLines"], message => message.Contains("different physical room"));
        Assert.Equal(0, quoteService.Calls);
        Assert.Equal(0, repository.CreateCalls);
    }

    [Fact]
    public async Task CreateAsync_RejectsConfirmAndCheckInWhenAnyRoomLineIsUnassigned()
    {
        var request = TwoRoomRequest();
        request.BookingAction = "ConfirmAndCheckIn";
        request.RoomLines[1].RoomId = null;
        var quoteService = new StubBookingQuoteService(TwoRoomQuote());
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(repository, quoteService, NullLogger<NewReservationService>.Instance);

        var ex = await Assert.ThrowsAsync<NewReservationValidationException>(() =>
            service.CreateAsync(request, Guid.NewGuid()));

        Assert.Contains("roomLines", ex.Errors.Keys);
        Assert.Contains(ex.Errors["roomLines"], message => message.Contains("unique physical room"));
        Assert.Equal(0, quoteService.Calls);
        Assert.Equal(0, repository.CreateCalls);
    }

    [Fact]
    public async Task CreateAsync_RejectsRoomLineOccupancyMismatchBeforeQuoteOrRepository()
    {
        var request = TwoRoomRequest();
        request.Adults = 1;
        var quoteService = new StubBookingQuoteService(TwoRoomQuote());
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(repository, quoteService, NullLogger<NewReservationService>.Instance);

        var ex = await Assert.ThrowsAsync<NewReservationValidationException>(() =>
            service.CreateAsync(request, Guid.NewGuid()));

        Assert.Contains("adults", ex.Errors.Keys);
        Assert.Equal(0, quoteService.Calls);
        Assert.Equal(0, repository.CreateCalls);
    }

    private static NewReservationRequest TwoRoomRequest()
    {
        var request = NewReservationTestData.Request();
        request.Rooms = 2;
        request.TotalRooms = 2;
        request.ExtraBeds = 0;
        request.AssignedRoomId = null;
        request.RoomLines =
        [
            new NewReservationRoomLineInput
            {
                LineNumber = 1,
                RoomTypeId = NewReservationTestData.RoomTypeId,
                RatePlanId = NewReservationTestData.RatePlanId,
                RoomId = NewReservationTestData.RoomId,
                NumberOfRooms = 1,
                Adults = 1,
                Children = 1
            },
            new NewReservationRoomLineInput
            {
                LineNumber = 2,
                RoomTypeId = NewReservationTestData.RoomTypeId,
                RatePlanId = NewReservationTestData.RatePlanId,
                RoomId = NewReservationTestData.SecondRoomId,
                NumberOfRooms = 1,
                Adults = 1,
                Children = 0
            }
        ];

        return request;
    }

    private static BookingQuoteResponse TwoRoomQuote()
    {
        var quote = NewReservationTestData.Quote();
        quote.Rooms = 2;
        quote.ExtraBeds = 0;
        quote.QuoteId = $"{NewReservationTestData.RoomTypeId}:{NewReservationTestData.RatePlanId}:2026-06-01:2026-06-04:2";
        return quote;
    }

    private static BookingQuoteResponse MixedRoomQuote(BookingQuoteRequest request) => new()
    {
        QuoteId = "multi:test-suite-standard",
        HotelId = request.HotelId,
        RoomTypeId = request.RoomLines[0].RoomTypeId,
        RatePlanId = request.RoomLines[0].RatePlanId,
        CheckInDate = request.CheckInDate,
        CheckoutDate = request.CheckoutDate,
        Nights = 3,
        Rooms = 2,
        Adults = 2,
        Children = 1,
        ExtraBeds = 0,
        CurrencyCode = "INR",
        RoomCharges = 13000,
        TaxAmount = 1560,
        GrandTotalAmount = 14560,
        BalanceAmount = 14560,
        RoomLines =
        [
            new BookingQuoteRoomLineResponse
            {
                LineIndex = 0,
                LineNumber = 1,
                RoomTypeId = request.RoomLines[0].RoomTypeId,
                RatePlanId = request.RoomLines[0].RatePlanId,
                Rooms = 1,
                NumberOfRooms = 1,
                Adults = 1,
                Children = 1,
                CurrencyCode = "INR",
                RoomCharges = 9500,
                TaxAmount = 1140,
                LineTotalAmount = 10640
            },
            new BookingQuoteRoomLineResponse
            {
                LineIndex = 1,
                LineNumber = 2,
                RoomTypeId = request.RoomLines[1].RoomTypeId,
                RatePlanId = request.RoomLines[1].RatePlanId,
                Rooms = 1,
                NumberOfRooms = 1,
                Adults = 1,
                Children = 0,
                CurrencyCode = "INR",
                RoomCharges = 3500,
                TaxAmount = 420,
                LineTotalAmount = 3920
            }
        ]
    };
}
