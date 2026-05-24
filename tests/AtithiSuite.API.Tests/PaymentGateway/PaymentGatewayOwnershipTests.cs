using AtithiSuite.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewayOwnershipTests
{
    [Fact]
    public async Task GetPaymentSessionAsync_DeniesCustomersWhoDoNotOwnBooking()
    {
        var service = new PaymentGatewayApplicationService(
            new RecordingPaymentGatewayRepository(),
            new RecordingPaymentGatewayFactory(new RecordingPaymentGatewayService()),
            new RecordingNotifications(),
            NullLogger<PaymentGatewayApplicationService>.Instance);

        await Assert.ThrowsAsync<PaymentGatewayForbiddenException>(() =>
            service.GetPaymentSessionAsync(
                RecordingPaymentGatewayRepository.SessionId,
                Guid.NewGuid(),
                (_, _, _) => Task.FromResult(false)));
    }

    [Fact]
    public async Task GetPaymentSessionAsync_ReturnsOnlyOwnedSession()
    {
        var service = new PaymentGatewayApplicationService(
            new RecordingPaymentGatewayRepository(),
            new RecordingPaymentGatewayFactory(new RecordingPaymentGatewayService()),
            new RecordingNotifications(),
            NullLogger<PaymentGatewayApplicationService>.Instance);

        var session = await service.GetPaymentSessionAsync(
            RecordingPaymentGatewayRepository.SessionId,
            Guid.NewGuid(),
            (_, _, _) => Task.FromResult(true));

        Assert.Equal(RecordingPaymentGatewayRepository.SessionId, session.PaymentSessionId);
        Assert.Equal(RecordingPaymentGatewayRepository.BookingId, session.BookingId);
    }
}
