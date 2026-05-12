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
}
