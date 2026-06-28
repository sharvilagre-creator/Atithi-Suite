using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.BackgroundJobs;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.PaymentGateway;

public sealed class BookingPaymentHoldExpiryJobTests
{
    [Fact]
    public async Task ExecuteAsync_ExpiresUnpaidGatewayHoldsAndRecordsHeartbeat()
    {
        var repo = new RecordingPaymentGatewayRepository { ExpireResult = 3 };
        var customerHoldExpiry = new RecordingCustomerHoldExpiryRepository { ExpireResult = 2 };
        var utcNow = new DateTimeOffset(2026, 06, 07, 10, 30, 00, TimeSpan.Zero);
        var paymentGateway = new PaymentGatewayApplicationService(
            repo,
            new RecordingPaymentGatewayFactory(new RecordingPaymentGatewayService()),
            new RecordingNotifications(),
            NullLogger<PaymentGatewayApplicationService>.Instance,
            customerHoldExpiry);
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var job = new BookingHoldExpiryJob(backgroundJobs, paymentGateway, new FixedTimeProvider(utcNow), NullLogger<BookingHoldExpiryJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal("BookingHoldExpiryJob", job.JobName);
        Assert.Equal(utcNow.UtcDateTime, repo.LastExpireUtcNow);
        Assert.Equal(utcNow.UtcDateTime, customerHoldExpiry.LastExpireUtcNow);
        Assert.Equal(Guid.Empty, repo.LastExpireActorId);
        Assert.Equal(Guid.Empty, customerHoldExpiry.LastExpireActorId);
        Assert.Equal("BookingHoldExpiryJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Expired 5 unpaid booking payment holds", backgroundJobs.LastMessage);
    }

    [Fact]
    public async Task ExecuteAsync_WhenExpiryFails_RecordsUnhealthyHeartbeatAndRethrows()
    {
        var repo = new RecordingPaymentGatewayRepository
        {
            ExpireException = new InvalidOperationException("expiry failed")
        };
        var paymentGateway = new PaymentGatewayApplicationService(
            repo,
            new RecordingPaymentGatewayFactory(new RecordingPaymentGatewayService()),
            new RecordingNotifications(),
            NullLogger<PaymentGatewayApplicationService>.Instance);
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var job = new BookingHoldExpiryJob(backgroundJobs, paymentGateway, TimeProvider.System, NullLogger<BookingHoldExpiryJob>.Instance);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => job.ExecuteAsync());

        Assert.Equal("expiry failed", exception.Message);
        Assert.Equal("BookingHoldExpiryJob", backgroundJobs.LastJobName);
        Assert.Equal("Unhealthy", backgroundJobs.LastStatus);
        Assert.Contains("expiry failed", backgroundJobs.LastMessage);
    }

    [Fact]
    public void PaymentGatewayRepository_ExpiresOnlyUnpaidHoldsAndReleasesInventoryWithNotification()
    {
        var source = File.ReadAllText(SourcePath("src", "AtithiSuite.Infrastructure", "Repositories", "PaymentGatewayRepository.cs"));

        Assert.Contains("BookingStatus IN ('Hold','PendingPayment')", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("b.HoldExpiresOnUtc <= @UtcNow", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PaymentSessionStatus = 'Paid'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PaymentSessionStatus = 'Expired'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("BookingStatus = 'Expired'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomInventories ri WITH (UPDLOCK, HOLDLOCK)", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ri.BookedRooms - rl.NumberOfRooms", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("NotificationQueue", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("BOOKING_HOLD_EXPIRED", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("booking-hold-expired:", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Legacy_payment_cancel_procedure_releases_room_inventories()
    {
        var source = File.ReadAllText(SourcePath("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "Payments", "payment-persistence-stored-procedures.sql"));

        Assert.Contains("sp_Payments_BookingPayments_RecordCancelAndReleaseInventory", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoomInventories ri WITH (UPDLOCK, HOLDLOCK)", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ri.BookedRooms - rl.NumberOfRooms", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Room" + "Availability", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PaymentGatewayRepository_RejectsLateSuccessfulPaymentAfterHoldExpiry()
    {
        var source = File.ReadAllText(SourcePath("src", "AtithiSuite.Infrastructure", "Repositories", "PaymentGatewayRepository.cs"));

        Assert.Contains("PaymentSessionStatus.Equals(\"Expired\"", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("BookingStatus.Equals(\"Expired\"", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Payment arrived after the booking hold expired.", source, StringComparison.OrdinalIgnoreCase);
    }

    private static string SourcePath(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine([directory.FullName, .. parts]);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"{Path.Combine(parts)} was not found from the test output directory.");
    }

    private sealed class RecordingBackgroundJobRepository : IBackgroundJobRepository
    {
        public string? LastJobName { get; private set; }
        public string? LastStatus { get; private set; }
        public string? LastMessage { get; private set; }

        public Task UpdateHeartbeatAsync(string jobName, string status, string? message, CancellationToken cancellationToken = default)
        {
            LastJobName = jobName;
            LastStatus = status;
            LastMessage = message;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<BackgroundJobDefinitionRecord>> ListDefinitionsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PagedResult<BackgroundJobRunRecord>> ListRunsAsync(BackgroundJobRunQuery query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundJobRunRecord?> CreateRunAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundJobRunRecord?> EnqueueScheduledRunAsync(BackgroundJobScheduleRunCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundJobRunRecord?> ClaimNextQueuedRunAsync(BackgroundJobClaimCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundJobRunRecord?> HeartbeatRunAsync(BackgroundJobHeartbeatCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> MarkStaleRunningAsync(BackgroundJobStaleRunCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundJobRunRecord?> CompleteRunAsync(Guid runId, string status, string? errorMessage, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<BackgroundJobDefinitionRecord?> SetEnabledAsync(string jobName, bool isEnabled, Guid actorId, string? reason, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class RecordingCustomerHoldExpiryRepository : ICustomerPaymentHoldExpiryRepository
    {
        public int ExpireResult { get; init; }
        public DateTime? LastExpireUtcNow { get; private set; }
        public Guid? LastExpireActorId { get; private set; }

        public Task<int> ExpireCustomerPaymentHoldsAsync(DateTime utcNow, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastExpireUtcNow = utcNow;
            LastExpireActorId = actorUserId;
            return Task.FromResult(ExpireResult);
        }
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }
}
