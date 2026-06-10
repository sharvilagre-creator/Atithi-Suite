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
}
