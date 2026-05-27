using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class PaymentGatewayRefundTests
{
    [Fact]
    public async Task CreateRefundAsync_CreatesProviderRefundAndCompletesAuditRecord()
    {
        var repo = new FakePaymentGatewayRepository();
        var gateway = new FakePaymentGatewayService();
        var notifications = new FakeNotifications();
        var service = new PaymentGatewayApplicationService(
            repo,
            new FakePaymentGatewayFactory(gateway),
            notifications,
            NullLogger<PaymentGatewayApplicationService>.Instance);

        var result = await service.CreateRefundAsync(repo.Candidate.BookingId, new CreatePaymentGatewayRefundRequest
        {
            RefundAmount = 1500m,
            CurrencyCode = "INR",
            RefundReason = "Cancellation refund"
        }, Guid.NewGuid());

        Assert.Equal("Processing", result.RefundStatus);
        Assert.Equal("rfnd_test_1", result.GatewayRefundId);
        Assert.Equal(150000, repo.CreatedRefund?.RefundAmountInSubUnits);
        Assert.Equal("pay_test_1", gateway.LastRefundRequest?.GatewayPaymentId);
        Assert.Equal("KeyVault:RazorpayKeyId", gateway.LastRefundRequest?.ApiKeyReference);
        Assert.Empty(notifications.Published);
    }

    [Fact]
    public async Task CreateRefundAsync_RejectsAmountAboveRefundDue()
    {
        var service = new PaymentGatewayApplicationService(
            new FakePaymentGatewayRepository(),
            new FakePaymentGatewayFactory(new FakePaymentGatewayService()),
            new FakeNotifications(),
            NullLogger<PaymentGatewayApplicationService>.Instance);

        await Assert.ThrowsAsync<PaymentGatewayValidationException>(() =>
            service.CreateRefundAsync(FakePaymentGatewayRepository.BookingId, new CreatePaymentGatewayRefundRequest
            {
                RefundAmount = 9999m,
                CurrencyCode = "INR"
            }, Guid.NewGuid()));
    }

    private sealed class FakePaymentGatewayRepository : IPaymentGatewayRepository
    {
        public static readonly Guid BookingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        public GatewayRefundCandidateRecord Candidate { get; } = new()
        {
            BookingId = BookingId,
            BookingNumber = "BK-1",
            HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            PaymentStatus = "RefundDue",
            RefundDueAmount = 1500m,
            CurrencyCode = "INR",
            PaymentSessionId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            ProviderId = 1,
            ProviderCode = "RAZORPAY",
            ProviderName = "Razorpay",
            GatewayPaymentId = "pay_test_1",
            ApiKeyReference = "KeyVault:RazorpayKeyId",
            PaidAmount = 5000m,
            GrandTotalAmount = 5000m
        };

        public CreateGatewayRefundCommand? CreatedRefund { get; private set; }

        public Task<GatewayRefundCandidateRecord?> GetRefundCandidateAsync(Guid bookingId, Guid? paymentSessionId, CancellationToken cancellationToken = default) =>
            Task.FromResult<GatewayRefundCandidateRecord?>(bookingId == Candidate.BookingId ? Candidate : null);

        public Task<PaymentGatewayRefundRecord> CreateGatewayRefundAsync(CreateGatewayRefundCommand command, CancellationToken cancellationToken = default)
        {
            CreatedRefund = command;
            return Task.FromResult(ToRecord(command, "Requested"));
        }

        public Task<PaymentGatewayRefundRecord> CompleteGatewayRefundAsync(CompleteGatewayRefundCommand command, CancellationToken cancellationToken = default)
        {
            Assert.NotNull(CreatedRefund);
            var record = ToRecord(CreatedRefund!, command.RefundStatus);
            record.GatewayRefundId = command.GatewayRefundId;
            if (command.RefundStatus.Equals("Processed", StringComparison.OrdinalIgnoreCase))
            {
                record.BookingPaymentId = Guid.Parse("44444444-4444-4444-4444-444444444444");
                record.RefundReceiptNumber = "RCT-1";
                record.RefundDueAmount = 0m;
                record.PaymentStatus = "Refunded";
            }
            return Task.FromResult(record);
        }

        private PaymentGatewayRefundRecord ToRecord(CreateGatewayRefundCommand command, string status) => new()
        {
            PaymentGatewayRefundId = command.PaymentGatewayRefundId,
            HotelId = command.HotelId,
            BookingId = command.BookingId,
            BookingNumber = Candidate.BookingNumber,
            PaymentSessionId = command.PaymentSessionId,
            ProviderId = command.ProviderId,
            ProviderCode = Candidate.ProviderCode,
            ProviderName = Candidate.ProviderName,
            GatewayPaymentId = command.GatewayPaymentId,
            RefundAmount = command.RefundAmount,
            RefundAmountInSubUnits = command.RefundAmountInSubUnits,
            CurrencyCode = command.CurrencyCode,
            RefundReason = command.RefundReason,
            RefundStatus = status,
            RequestedOnUtc = DateTime.UtcNow,
            RefundDueAmount = Candidate.RefundDueAmount,
            PaymentStatus = Candidate.PaymentStatus
        };

        public Task<IReadOnlyList<PaymentGatewayProviderRecord>> ListProvidersAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentGatewayProviderRecord?> GetProviderAsync(string providerCode, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<PaymentGatewaySettingRecord>> ListSettingsAsync(Guid? hotelId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentGatewaySettingRecord?> GetDefaultSettingAsync(Guid hotelId, string? providerCode, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentGatewaySettingRecord> SaveSettingAsync(SavePaymentGatewaySettingCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentSessionRecord> CreatePaymentSessionAsync(CreatePaymentSessionCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task UpdatePaymentSessionProviderAsync(UpdatePaymentSessionProviderCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentSessionRecord?> GetPaymentSessionAsync(Guid paymentSessionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentSessionRecord?> GetLatestPaymentSessionForBookingAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentSessionRecord?> GetPaymentSessionByGatewayOrderAsync(int providerId, string gatewayOrderId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentSessionRecord?> GetPaymentSessionByGatewayPaymentAsync(int providerId, string gatewayPaymentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PagedResult<PaymentSessionListRecord>> ListPaymentSessionsAsync(PaymentSessionListQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentGatewayEventRecord> InsertGatewayEventAsync(RecordPaymentGatewayEventCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task MarkGatewayEventAsync(Guid eventId, string processingStatus, string? errorMessage, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PagedResult<PaymentGatewayEventRecord>> ListGatewayEventsAsync(PaymentGatewayEventListQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentGatewayEventRecord?> GetGatewayEventAsync(Guid eventId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentSuccessProcessingResult> ProcessSuccessfulPaymentAsync(ProcessGatewayPaymentSuccessCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task MarkPaymentFailedAsync(MarkGatewayPaymentFailedCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> ExpirePaymentHoldsAsync(DateTime utcNow, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentGatewayRefundRecord?> GetGatewayRefundAsync(Guid paymentGatewayRefundId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PaymentGatewayRefundRecord?> GetGatewayRefundByGatewayRefundIdAsync(int providerId, string gatewayRefundId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class FakePaymentGatewayFactory(IPaymentGatewayService gateway) : IPaymentGatewayFactory
    {
        public IPaymentGatewayService GetService(string providerCode) => gateway;
    }

    private sealed class FakePaymentGatewayService : IPaymentGatewayService
    {
        public CreateRefundRequest? LastRefundRequest { get; private set; }

        public Task<RefundResult> CreateRefundAsync(CreateRefundRequest request, CancellationToken cancellationToken = default)
        {
            LastRefundRequest = request;
            return Task.FromResult(new RefundResult
            {
                GatewayRefundId = "rfnd_test_1",
                Status = "Processing",
                RawResponseJson = """{"id":"rfnd_test_1","status":"processing"}"""
            });
        }

        public Task<CreateGatewayOrderResult> CreateOrderAsync(CreateGatewayOrderRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<VerifyPaymentResult> VerifyPaymentAsync(VerifyPaymentRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<VerifyWebhookResult> VerifyWebhookAsync(VerifyWebhookRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GatewayPaymentStatusResult> GetPaymentStatusAsync(string gatewayPaymentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class FakeNotifications : INotificationEventPublisher
    {
        public List<NotificationEventPayload> Published { get; } = [];

        public Task PublishAsync(NotificationEventPayload payload, CancellationToken cancellationToken = default)
        {
            Published.Add(payload);
            return Task.CompletedTask;
        }
    }
}
