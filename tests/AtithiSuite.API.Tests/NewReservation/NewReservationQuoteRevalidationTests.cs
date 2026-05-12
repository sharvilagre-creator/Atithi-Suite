using AtithiSuite.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class NewReservationQuoteRevalidationTests
{
    [Fact]
    public async Task CreateAsync_RevalidatesQuoteBeforeCallingRepository()
    {
        var quoteService = new StubBookingQuoteService(NewReservationTestData.Quote());
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(repository, quoteService, NullLogger<NewReservationService>.Instance);

        var response = await service.CreateAsync(NewReservationTestData.Request(), Guid.NewGuid());

        Assert.Equal("BK-000123", response.BookingNumber);
        Assert.Equal(1, quoteService.Calls);
        Assert.Equal(1, repository.CreateCalls);
        Assert.Equal(3, repository.LastCreateCommand?.DailyRates.Count);
    }

    [Fact]
    public async Task CreateAsync_WhenQuoteNoLongerMatches_ThrowsConflict()
    {
        var quote = NewReservationTestData.Quote();
        quote.Rooms = 2;
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(repository, new StubBookingQuoteService(quote), NullLogger<NewReservationService>.Instance);

        var ex = await Assert.ThrowsAsync<NewReservationConflictException>(() =>
            service.CreateAsync(NewReservationTestData.Request(), Guid.NewGuid()));

        Assert.Contains("occupancy", ex.Errors.Keys);
        Assert.Equal(0, repository.CreateCalls);
    }

    [Fact]
    public async Task CreateAsync_WhenQuoteDatesNoLongerMatch_ThrowsConflict()
    {
        var quote = NewReservationTestData.Quote();
        quote.CheckoutDate = quote.CheckoutDate.AddDays(1);
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(repository, new StubBookingQuoteService(quote), NullLogger<NewReservationService>.Instance);

        var ex = await Assert.ThrowsAsync<NewReservationConflictException>(() =>
            service.CreateAsync(NewReservationTestData.Request(), Guid.NewGuid()));

        Assert.Contains("dates", ex.Errors.Keys);
        Assert.Equal(0, repository.CreateCalls);
    }

    [Fact]
    public async Task CreateAsync_WhenPaymentExceedsQuoteTotal_ThrowsConflict()
    {
        var request = NewReservationTestData.Request();
        request.Payment!.Amount = NewReservationTestData.Quote().GrandTotalAmount + 1;
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(repository, new StubBookingQuoteService(NewReservationTestData.Quote()), NullLogger<NewReservationService>.Instance);

        var ex = await Assert.ThrowsAsync<NewReservationConflictException>(() =>
            service.CreateAsync(request, Guid.NewGuid()));

        Assert.Contains("payment.amount", ex.Errors.Keys);
        Assert.Equal(0, repository.CreateCalls);
    }

    [Fact]
    public async Task CreateAsync_WhenConfirmingWithoutRequiredAdvance_ThrowsConflict()
    {
        var request = NewReservationTestData.Request();
        request.Payment!.Amount = 0;
        request.Payment.PaymentAmount = 0;
        var repository = new RecordingNewReservationRepository();
        var service = new NewReservationService(repository, new StubBookingQuoteService(NewReservationTestData.Quote()), NullLogger<NewReservationService>.Instance);

        var ex = await Assert.ThrowsAsync<NewReservationConflictException>(() =>
            service.CreateAsync(request, Guid.NewGuid()));

        Assert.Contains("payment.amount", ex.Errors.Keys);
        Assert.Contains("Advance payment", ex.Errors["payment.amount"][0]);
        Assert.Equal(0, repository.CreateCalls);
    }
}
