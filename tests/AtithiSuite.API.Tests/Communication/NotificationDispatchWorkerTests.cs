using System.Reflection;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.BackgroundJobs;
using AtithiSuite.Infrastructure.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.API.Tests.Communication;

public sealed class NotificationDispatchWorkerTests
{
    [Fact]
    public async Task DispatchOnceAsync_MarksQueueItemSent_WhenProviderAccepts()
    {
        var queueId = Guid.NewGuid();
        var repository = new CapturingNotificationRepository
        {
            DueRows =
            [
                new NotificationQueueRecord
                {
                    Id = queueId,
                    Channel = "Email",
                    RecipientAddress = "guest@example.com",
                    Body = "Confirmed",
                    AttemptCount = 1,
                    QueueStatus = "Processing"
                }
            ]
        };

        await DispatchAsync(repository, new AcceptingProvider());

        Assert.Single(repository.SentCommands);
        Assert.Equal(queueId, repository.SentCommands[0].QueueId);
        Assert.Equal("FakeEmail", repository.SentCommands[0].ProviderName);
        Assert.Equal("provider-message-id", repository.SentCommands[0].ProviderMessageId);
        Assert.Equal(1, repository.SentCommands[0].ExpectedAttemptCount);
        Assert.Empty(repository.FailedCommands);
    }

    [Fact]
    public async Task NotificationDispatchJob_MarksQueueItemSentAndRecordsHeartbeat_WhenProviderAccepts()
    {
        var queueId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 8, 30, 0, TimeSpan.Zero);
        var repository = new CapturingNotificationRepository
        {
            DueRows =
            [
                new NotificationQueueRecord
                {
                    Id = queueId,
                    Channel = "Email",
                    RecipientAddress = "guest@example.com",
                    Body = "Confirmed",
                    AttemptCount = 1,
                    QueueStatus = "Processing"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateNotificationDispatchJob(backgroundJobs, repository, nowUtc, new AcceptingProvider());

        await job.ExecuteAsync();

        var claimCommand = Assert.Single(repository.ClaimDueCommands);
        Assert.Equal(nowUtc.UtcDateTime, claimCommand.NowUtc);
        var sentCommand = Assert.Single(repository.SentCommands);
        Assert.Equal(queueId, sentCommand.QueueId);
        Assert.Equal(nowUtc.UtcDateTime, sentCommand.SentOnUtc);
        Assert.Equal(1, sentCommand.ExpectedAttemptCount);
        Assert.Equal("NotificationDispatchJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
    }

    [Fact]
    public async Task NotificationDispatchJob_DoesNotMarkFailed_WhenMarkSentFailsAfterProviderAccepts()
    {
        var queueId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 8, 35, 0, TimeSpan.Zero);
        var repository = new CapturingNotificationRepository
        {
            MarkSentException = new InvalidOperationException("mark sent failed"),
            DueRows =
            [
                new NotificationQueueRecord
                {
                    Id = queueId,
                    Channel = "Email",
                    RecipientAddress = "guest@example.com",
                    Body = "Confirmed",
                    AttemptCount = 1,
                    QueueStatus = "Processing"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateNotificationDispatchJob(backgroundJobs, repository, nowUtc, new AcceptingProvider());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => job.ExecuteAsync());

        Assert.Equal("mark sent failed", exception.Message);
        Assert.Single(repository.SentCommands);
        Assert.Empty(repository.FailedCommands);
        Assert.Equal("Unhealthy", backgroundJobs.LastStatus);
        Assert.Contains("mark sent failed", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task NotificationDispatchJob_MarksProviderExceptionFailedUsingFixedClock()
    {
        var queueId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 8, 40, 0, TimeSpan.Zero);
        var repository = new CapturingNotificationRepository
        {
            DueRows =
            [
                new NotificationQueueRecord
                {
                    Id = queueId,
                    Channel = "Email",
                    RecipientAddress = "guest@example.com",
                    Body = "Confirmed",
                    AttemptCount = 2,
                    QueueStatus = "Processing"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateNotificationDispatchJob(backgroundJobs, repository, nowUtc, new ThrowingProvider("Provider offline."));

        await job.ExecuteAsync();

        var failedCommand = Assert.Single(repository.FailedCommands);
        Assert.Equal(queueId, failedCommand.QueueId);
        Assert.Equal("FakeEmail", failedCommand.ProviderName);
        Assert.Equal("Provider offline.", failedCommand.ErrorMessage);
        Assert.Equal(nowUtc.UtcDateTime, failedCommand.FailedOnUtc);
        Assert.Equal(60, failedCommand.RetryDelayMinutes);
        Assert.Equal(2, failedCommand.ExpectedAttemptCount);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
    }

    [Fact]
    public async Task NotificationDispatchJob_SkipsUnsupportedChannelWithoutRetry()
    {
        var queueId = Guid.NewGuid();
        var repository = new CapturingNotificationRepository
        {
            DueRows =
            [
                new NotificationQueueRecord
                {
                    Id = queueId,
                    Channel = "WhatsApp",
                    RecipientAddress = "+919876543210",
                    Body = "Confirmed",
                    AttemptCount = 1,
                    QueueStatus = "Processing"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateNotificationDispatchJob(
            backgroundJobs,
            repository,
            new DateTimeOffset(2026, 6, 7, 8, 45, 0, TimeSpan.Zero),
            new AcceptingProvider());

        await job.ExecuteAsync();

        var skippedCommand = Assert.Single(repository.SkippedCommands);
        Assert.Equal(queueId, skippedCommand.Id);
        Assert.Contains("No provider is registered", skippedCommand.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(repository.FailedCommands);
    }

    [Fact]
    public async Task NotificationDispatchJob_RecordsUnhealthyHeartbeat_WhenClaimFails()
    {
        var repository = new CapturingNotificationRepository
        {
            ClaimDueException = new InvalidOperationException("claim failed")
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateNotificationDispatchJob(
            backgroundJobs,
            repository,
            new DateTimeOffset(2026, 6, 7, 8, 50, 0, TimeSpan.Zero),
            new AcceptingProvider());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => job.ExecuteAsync());

        Assert.Equal("claim failed", exception.Message);
        Assert.Equal("Unhealthy", backgroundJobs.LastStatus);
        Assert.Contains("claim failed", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void NotificationDispatchJob_UsesTimeProviderAndSchedulerOwnedEnablement()
    {
        var root = FindRepoRoot();
        var productionJobs = File.ReadAllText(Path.Combine(
            root,
            "src",
            "AtithiSuite.Infrastructure",
            "BackgroundJobs",
            "ProductionReadinessJobs.cs"));
        var dispatchJobSource = SliceBetween(
            productionJobs,
            "public sealed class NotificationDispatchJob",
            "public sealed class NotificationRetryJob");
        var workerSource = File.ReadAllText(Path.Combine(
            root,
            "src",
            "AtithiSuite.Infrastructure",
            "Notifications",
            "NotificationDispatchWorker.cs"));
        var appSettings = File.ReadAllText(Path.Combine(root, "src", "AtithiSuite.API", "appsettings.json"));

        Assert.Contains("TimeProvider", dispatchJobSource, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DateTime.UtcNow", dispatchJobSource, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DispatchEnabled", workerSource, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("RetryPollIntervalSeconds", appSettings, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"DispatchEnabled\"", appSettings, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task NotificationRetryJob_RequeuesFailedNotificationsAndRecordsHeartbeat()
    {
        var queueId = Guid.NewGuid();
        var repository = new CapturingNotificationRepository
        {
            RetryFailedDueRows =
            [
                new NotificationQueueRecord
                {
                    Id = queueId,
                    Channel = "Email",
                    RecipientAddress = "guest@example.com",
                    Body = "Confirmed",
                    QueueStatus = "Pending",
                    AttemptCount = 1,
                    MaxAttempts = 3
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = new NotificationRetryJob(
            backgroundJobs,
            repository,
            Options.Create(new NotificationWorkerOptions { BatchSize = 250 }),
            new FixedTimeProvider(new DateTimeOffset(2026, 6, 7, 9, 0, 0, TimeSpan.Zero)),
            NullLogger<NotificationRetryJob>.Instance);

        await job.ExecuteAsync();

        var command = Assert.Single(repository.RetryFailedDueCommands);
        Assert.Equal(100, command.BatchSize);
        Assert.Equal(new DateTime(2026, 6, 7, 9, 0, 0, DateTimeKind.Utc), command.NowUtc);
        Assert.Equal("NotificationRetryJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Queued 1 failed notification", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task NotificationRetryJob_RecordsUnhealthyHeartbeatAndRethrows_WhenRepositoryFails()
    {
        var repository = new CapturingNotificationRepository
        {
            RetryFailedDueException = new InvalidOperationException("retry failed")
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = new NotificationRetryJob(
            backgroundJobs,
            repository,
            Options.Create(new NotificationWorkerOptions { BatchSize = 25 }),
            new FixedTimeProvider(new DateTimeOffset(2026, 6, 7, 9, 5, 0, TimeSpan.Zero)),
            NullLogger<NotificationRetryJob>.Instance);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => job.ExecuteAsync());

        Assert.Equal("retry failed", exception.Message);
        Assert.Equal("NotificationRetryJob", backgroundJobs.LastJobName);
        Assert.Equal("Unhealthy", backgroundJobs.LastStatus);
        Assert.Contains("retry failed", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CheckInReminderJob_QueuesReminderForDueArrivalAndRecordsHeartbeat()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 8, 35, 0, TimeSpan.Zero);
        var checkInDate = new DateOnly(2026, 6, 8);
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    ReminderCode = "CHECKIN_24H",
                    ReminderName = "Check-in 24h",
                    EventCode = "CHECKIN_REMINDER",
                    Channel = "SMS",
                    RecipientType = "Guest",
                    TriggerType = "BeforeCheckIn",
                    OffsetMinutes = 1440,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var checkIns = new CapturingCheckInRepository
        {
            Arrivals =
            [
                new CheckInArrivalResult
                {
                    BookingId = bookingId,
                    BookingNumber = "BK-100",
                    HotelId = hotelId,
                    HotelName = "Sunshine Grand",
                    BookingStatus = "Confirmed",
                    CheckInDate = checkInDate,
                    ExpectedArrivalTime = "02:00 PM",
                    CustomerName = "Asha Patel",
                    CustomerMobile = "+919876543210",
                    PrimaryGuestName = "Asha Patel"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateCheckInReminderJob(backgroundJobs, notificationRepository, checkIns, nowUtc);

        await job.ExecuteAsync();

        var command = Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Equal("CHECKIN_REMINDER", command.EventCode);
        Assert.Equal("SMS", command.Channel);
        Assert.Equal(bookingId, command.RelatedEntityId);
        Assert.Equal("+919876543210", command.RecipientAddress);
        Assert.Contains("Check-in", command.Subject, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(command.IdempotencyKey);
        Assert.Equal(new DateTime(2026, 6, 7, 8, 30, 0, DateTimeKind.Utc), command.ScheduledOnUtc);
        Assert.Equal(hotelId, checkIns.LastQuery?.HotelId);
        Assert.Equal(checkInDate, checkIns.LastQuery?.Date);
        Assert.Equal("Confirmed", checkIns.LastQuery?.Status);
        Assert.Equal("CheckInReminderJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Queued 1 check-in reminder", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CheckInReminderJob_QueuesEmailReminderForDueArrival()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 8, 35, 0, TimeSpan.Zero);
        var checkInDate = new DateOnly(2026, 6, 8);
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    ReminderCode = "CHECKIN_EMAIL_24H",
                    ReminderName = "Check-in email 24h",
                    EventCode = "CHECKIN_REMINDER",
                    Channel = "Email",
                    RecipientType = "Guest",
                    TriggerType = "BeforeCheckIn",
                    OffsetMinutes = 1440,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var checkIns = new CapturingCheckInRepository
        {
            Arrivals =
            [
                new CheckInArrivalResult
                {
                    BookingId = bookingId,
                    BookingNumber = "BK-101",
                    HotelId = hotelId,
                    HotelName = "Sunshine Grand",
                    BookingStatus = "Confirmed",
                    CheckInDate = checkInDate,
                    ExpectedArrivalTime = "02:00 PM",
                    CustomerName = "Asha Patel",
                    CustomerEmail = "customer@example.com",
                    PrimaryGuestName = "Neel Patel",
                    PrimaryGuestEmail = "guest@example.com"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateCheckInReminderJob(backgroundJobs, notificationRepository, checkIns, nowUtc);

        await job.ExecuteAsync();

        var command = Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Equal("Email", command.Channel);
        Assert.Equal("guest@example.com", command.RecipientAddress);
        Assert.Equal(bookingId, command.RelatedEntityId);
        Assert.Empty(notificationRepository.LogCommands);
    }

    [Fact]
    public async Task CheckInReminderJob_OnlyQueuesConfirmedArrivals()
    {
        var hotelId = Guid.NewGuid();
        var confirmedBookingId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 8, 35, 0, TimeSpan.Zero);
        var checkInDate = new DateOnly(2026, 6, 8);
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    ReminderCode = "CHECKIN_24H",
                    ReminderName = "Check-in 24h",
                    EventCode = "CHECKIN_REMINDER",
                    Channel = "SMS",
                    RecipientType = "Guest",
                    TriggerType = "BeforeCheckIn",
                    OffsetMinutes = 1440,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var checkIns = new CapturingCheckInRepository
        {
            Arrivals =
            [
                BuildArrival(confirmedBookingId, hotelId, checkInDate, "Confirmed", "+919876543210"),
                BuildArrival(Guid.NewGuid(), hotelId, checkInDate, "PendingPayment", "+919876543211"),
                BuildArrival(Guid.NewGuid(), hotelId, checkInDate, "Hold", "+919876543212")
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateCheckInReminderJob(backgroundJobs, notificationRepository, checkIns, nowUtc);

        await job.ExecuteAsync();

        var command = Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Equal(confirmedBookingId, command.RelatedEntityId);
        Assert.Equal("Confirmed", checkIns.LastQuery?.Status);
        Assert.Empty(notificationRepository.LogCommands);
    }

    [Fact]
    public async Task CheckInReminderJob_DeduplicatesMissingRecipientSkipLogs()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 8, 35, 0, TimeSpan.Zero);
        var checkInDate = new DateOnly(2026, 6, 8);
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    ReminderCode = "CHECKIN_24H",
                    ReminderName = "Check-in 24h",
                    EventCode = "CHECKIN_REMINDER",
                    Channel = "SMS",
                    RecipientType = "Guest",
                    TriggerType = "BeforeCheckIn",
                    OffsetMinutes = 1440,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var checkIns = new CapturingCheckInRepository
        {
            Arrivals =
            [
                new CheckInArrivalResult
                {
                    BookingId = bookingId,
                    BookingNumber = "BK-102",
                    HotelId = hotelId,
                    HotelName = "Sunshine Grand",
                    BookingStatus = "Confirmed",
                    CheckInDate = checkInDate,
                    ExpectedArrivalTime = "02:00 PM",
                    CustomerName = "Asha Patel",
                    PrimaryGuestName = "Asha Patel"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateCheckInReminderJob(backgroundJobs, notificationRepository, checkIns, nowUtc);

        await job.ExecuteAsync();
        await job.ExecuteAsync();

        var log = Assert.Single(notificationRepository.LogCommands);
        Assert.Equal("Skipped", log.DeliveryStatus);
        Assert.Equal(bookingId, log.RelatedEntityId);
        Assert.Contains("ReminderCode=CHECKIN_24H", log.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(notificationRepository.EnqueueCommands);
    }

    [Fact]
    public async Task CheckInReminderJob_DoesNotQueueBeforeLocalDueWindow()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 8, 15, 0, TimeSpan.Zero);
        var checkInDate = new DateOnly(2026, 6, 8);
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    ReminderCode = "CHECKIN_24H",
                    ReminderName = "Check-in 24h",
                    EventCode = "CHECKIN_REMINDER",
                    Channel = "SMS",
                    RecipientType = "Guest",
                    TriggerType = "BeforeCheckIn",
                    OffsetMinutes = 1440,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var checkIns = new CapturingCheckInRepository
        {
            Arrivals =
            [
                BuildArrival(bookingId, hotelId, checkInDate, "Confirmed", "+919876543210")
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateCheckInReminderJob(backgroundJobs, notificationRepository, checkIns, nowUtc);

        await job.ExecuteAsync();

        Assert.Empty(notificationRepository.EnqueueCommands);
        Assert.Empty(notificationRepository.LogCommands);
        Assert.Equal(checkInDate, checkIns.LastQuery?.Date);
        Assert.Equal("CheckInReminderJob", backgroundJobs.LastJobName);
        Assert.Contains("Queued 0 check-in reminder", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CheckoutReminderJob_QueuesReminderForDueDepartureAndIgnoresOverdueDeparture()
    {
        var hotelId = Guid.NewGuid();
        var dueBookingId = Guid.NewGuid();
        var overdueBookingId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 5, 35, 0, TimeSpan.Zero);
        var targetDate = new DateOnly(2026, 6, 8);
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    ReminderCode = "CHECKOUT_24H",
                    ReminderName = "Checkout 24h",
                    EventCode = "CHECKOUT_REMINDER",
                    Channel = "WhatsApp",
                    RecipientType = "Guest",
                    TriggerType = "BeforeCheckout",
                    OffsetMinutes = 1440,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var checkouts = new CapturingCheckoutRepository
        {
            Departures =
            [
                new DepartureListItemResult
                {
                    BookingId = dueBookingId,
                    BookingNumber = "BK-200",
                    GuestName = "Asha Patel",
                    MobileNumber = "+919876543210",
                    BookingStatus = "CheckedIn",
                    CheckInDate = targetDate.AddDays(-2),
                    CheckoutDate = targetDate,
                    DefaultCheckoutTimeLocal = "11:00 AM"
                },
                new DepartureListItemResult
                {
                    BookingId = overdueBookingId,
                    BookingNumber = "BK-199",
                    GuestName = "Old Stay",
                    MobileNumber = "+919000000000",
                    BookingStatus = "CheckedIn",
                    CheckInDate = targetDate.AddDays(-4),
                    CheckoutDate = targetDate.AddDays(-1),
                    DefaultCheckoutTimeLocal = "11:00 AM"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateCheckoutReminderJob(backgroundJobs, notificationRepository, checkouts, nowUtc);

        await job.ExecuteAsync();

        var command = Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Equal("CHECKOUT_REMINDER", command.EventCode);
        Assert.Equal("WhatsApp", command.Channel);
        Assert.Equal(dueBookingId, command.RelatedEntityId);
        Assert.Equal("+919876543210", command.RecipientAddress);
        Assert.Contains("Checkout", command.Subject, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(command.IdempotencyKey);
        Assert.Equal(new DateTime(2026, 6, 7, 5, 30, 0, DateTimeKind.Utc), command.ScheduledOnUtc);
        Assert.Equal(hotelId, checkouts.LastCommand?.HotelId);
        Assert.Equal("CheckedIn", checkouts.LastCommand?.BookingStatus);
        Assert.Equal(targetDate, checkouts.LastCommand?.DepartureDate);
        Assert.False(checkouts.LastCommand?.IncludeOverdueDepartures);
        Assert.Equal("CheckoutReminderJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Queued 1 checkout reminder", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CheckoutReminderJob_QueuesEmailReminderForDueDeparture()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 5, 35, 0, TimeSpan.Zero);
        var targetDate = new DateOnly(2026, 6, 8);
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    ReminderCode = "CHECKOUT_EMAIL_24H",
                    ReminderName = "Checkout email 24h",
                    EventCode = "CHECKOUT_REMINDER",
                    Channel = "Email",
                    RecipientType = "Guest",
                    TriggerType = "BeforeCheckout",
                    OffsetMinutes = 1440,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var checkouts = new CapturingCheckoutRepository
        {
            Departures =
            [
                new DepartureListItemResult
                {
                    BookingId = bookingId,
                    BookingNumber = "BK-201",
                    GuestName = "Asha Patel",
                    GuestEmail = "guest@example.com",
                    CustomerEmail = "customer@example.com",
                    BillingEmail = "billing@example.com",
                    BookingStatus = "CheckedIn",
                    CheckInDate = targetDate.AddDays(-2),
                    CheckoutDate = targetDate,
                    DefaultCheckoutTimeLocal = "11:00 AM"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateCheckoutReminderJob(backgroundJobs, notificationRepository, checkouts, nowUtc);

        await job.ExecuteAsync();

        var command = Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Equal("Email", command.Channel);
        Assert.Equal("guest@example.com", command.RecipientAddress);
        Assert.Equal(bookingId, command.RelatedEntityId);
        Assert.Empty(notificationRepository.LogCommands);
    }

    [Fact]
    public async Task CheckoutReminderJob_DeduplicatesMissingRecipientSkipLogs()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 5, 35, 0, TimeSpan.Zero);
        var targetDate = new DateOnly(2026, 6, 8);
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    ReminderCode = "CHECKOUT_24H",
                    ReminderName = "Checkout 24h",
                    EventCode = "CHECKOUT_REMINDER",
                    Channel = "SMS",
                    RecipientType = "Guest",
                    TriggerType = "BeforeCheckout",
                    OffsetMinutes = 1440,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var checkouts = new CapturingCheckoutRepository
        {
            Departures =
            [
                new DepartureListItemResult
                {
                    BookingId = bookingId,
                    BookingNumber = "BK-202",
                    GuestName = "Asha Patel",
                    BookingStatus = "CheckedIn",
                    CheckInDate = targetDate.AddDays(-2),
                    CheckoutDate = targetDate,
                    DefaultCheckoutTimeLocal = "11:00 AM"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateCheckoutReminderJob(backgroundJobs, notificationRepository, checkouts, nowUtc);

        await job.ExecuteAsync();
        await job.ExecuteAsync();

        var log = Assert.Single(notificationRepository.LogCommands);
        Assert.Equal("Skipped", log.DeliveryStatus);
        Assert.Equal(bookingId, log.RelatedEntityId);
        Assert.Contains("ReminderCode=CHECKOUT_24H", log.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(notificationRepository.EnqueueCommands);
    }

    [Fact]
    public async Task CheckoutReminderJob_DoesNotQueueBeforeLocalDueWindow()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 5, 15, 0, TimeSpan.Zero);
        var targetDate = new DateOnly(2026, 6, 8);
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    ReminderCode = "CHECKOUT_24H",
                    ReminderName = "Checkout 24h",
                    EventCode = "CHECKOUT_REMINDER",
                    Channel = "WhatsApp",
                    RecipientType = "Guest",
                    TriggerType = "BeforeCheckout",
                    OffsetMinutes = 1440,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var checkouts = new CapturingCheckoutRepository
        {
            Departures =
            [
                new DepartureListItemResult
                {
                    BookingId = bookingId,
                    BookingNumber = "BK-203",
                    GuestName = "Asha Patel",
                    MobileNumber = "+919876543210",
                    BookingStatus = "CheckedIn",
                    CheckInDate = targetDate.AddDays(-2),
                    CheckoutDate = targetDate,
                    DefaultCheckoutTimeLocal = "11:00 AM"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateCheckoutReminderJob(backgroundJobs, notificationRepository, checkouts, nowUtc);

        await job.ExecuteAsync();

        Assert.Empty(notificationRepository.EnqueueCommands);
        Assert.Empty(notificationRepository.LogCommands);
        Assert.Equal(targetDate, checkouts.LastCommand?.DepartureDate);
        Assert.Equal("CheckoutReminderJob", backgroundJobs.LastJobName);
        Assert.Contains("Queued 0 checkout reminder", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CheckoutReminderJob_QueuesOnCheckoutDateReminderInsideLocalWindow()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 8, 5, 35, 0, TimeSpan.Zero);
        var targetDate = new DateOnly(2026, 6, 8);
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    ReminderCode = "CHECKOUT_TODAY",
                    ReminderName = "Checkout today",
                    EventCode = "CHECKOUT_REMINDER",
                    Channel = "SMS",
                    RecipientType = "Guest",
                    TriggerType = "OnCheckoutDate",
                    OffsetMinutes = 0,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var checkouts = new CapturingCheckoutRepository
        {
            Departures =
            [
                new DepartureListItemResult
                {
                    BookingId = bookingId,
                    BookingNumber = "BK-204",
                    GuestName = "Asha Patel",
                    MobileNumber = "+919876543210",
                    BookingStatus = "CheckedIn",
                    CheckInDate = targetDate.AddDays(-2),
                    CheckoutDate = targetDate,
                    DefaultCheckoutTimeLocal = "11:00 AM"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateCheckoutReminderJob(backgroundJobs, notificationRepository, checkouts, nowUtc);

        await job.ExecuteAsync();

        var command = Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Equal(bookingId, command.RelatedEntityId);
        Assert.Equal(new DateTime(2026, 6, 8, 5, 30, 0, DateTimeKind.Utc), command.ScheduledOnUtc);
        Assert.Equal(targetDate, checkouts.LastCommand?.DepartureDate);
    }

    [Fact]
    public async Task PaymentReminderJob_QueuesReminderForDuePaymentAndRecordsHeartbeat()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var scheduleId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 8, 35, 0, TimeSpan.Zero);
        var targetDate = new DateOnly(2026, 6, 8);
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = scheduleId,
                    HotelId = hotelId,
                    ReminderCode = "PAYMENT_DUE_REMINDER",
                    ReminderName = "Payment due",
                    EventCode = "PAYMENT_DUE_REMINDER",
                    Channel = "SMS",
                    RecipientType = "Guest",
                    TriggerType = "BeforeCheckIn",
                    OffsetMinutes = 1440,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var payments = new CapturingBookingPaymentRepository
        {
            DueBookings =
            [
                new BookingPaymentDueRecord
                {
                    BookingId = bookingId,
                    BookingNumber = "BK-300",
                    GuestName = "Asha Patel",
                    EmailAddress = "asha@example.com",
                    MobileNumber = "+919876543210",
                    CheckInDate = targetDate,
                    CheckoutDate = targetDate.AddDays(2),
                    GrandTotalAmount = 5000m,
                    PaidAmount = 2000m,
                    BalanceAmount = 3000m,
                    BookingStatus = "Confirmed",
                    PaymentStatus = "PartiallyPaid"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreatePaymentReminderJob(backgroundJobs, notificationRepository, payments, nowUtc);

        await job.ExecuteAsync();

        var command = Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Equal("PAYMENT_DUE_REMINDER", command.EventCode);
        Assert.Equal("SMS", command.Channel);
        Assert.Equal(bookingId, command.RelatedEntityId);
        Assert.Equal("+919876543210", command.RecipientAddress);
        Assert.Equal("Normal", command.Priority);
        Assert.Equal(new DateTime(2026, 6, 7, 8, 30, 0, DateTimeKind.Utc), command.ScheduledOnUtc);
        Assert.Contains("3000.00", command.Body);
        Assert.Equal($"paymentreminderjob:{scheduleId:N}:{bookingId:N}:20260608:sms", command.IdempotencyKey);
        Assert.Equal(hotelId, payments.LastCommand?.HotelId);
        Assert.Equal(targetDate, payments.LastCommand?.CheckInFrom);
        Assert.Equal(targetDate, payments.LastCommand?.CheckInTo);
        Assert.Equal("PaymentReminderJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Queued 1 payment reminder", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PaymentReminderJob_DoesNotQueueBeforeLocalDueWindow()
    {
        var hotelId = Guid.NewGuid();
        var payments = new CapturingBookingPaymentRepository
        {
            DueBookings =
            [
                BuildDuePayment(Guid.NewGuid(), new DateOnly(2026, 6, 8), mobileNumber: "+919876543210")
            ]
        };
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                BuildPaymentSchedule(hotelId, "SMS", "BeforeCheckIn", offsetMinutes: 1440)
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreatePaymentReminderJob(
            backgroundJobs,
            notificationRepository,
            payments,
            new DateTimeOffset(2026, 6, 7, 8, 25, 0, TimeSpan.Zero));

        await job.ExecuteAsync();

        Assert.Empty(notificationRepository.EnqueueCommands);
        Assert.Empty(payments.Commands);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
    }

    [Fact]
    public async Task PaymentReminderJob_QueuesEmailReminderForDuePayment()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var targetDate = new DateOnly(2026, 6, 8);
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                BuildPaymentSchedule(hotelId, "Email", "BeforeCheckIn", offsetMinutes: 1440)
            ]
        };
        var payments = new CapturingBookingPaymentRepository
        {
            DueBookings =
            [
                BuildDuePayment(bookingId, targetDate, emailAddress: "guest@example.com")
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreatePaymentReminderJob(
            backgroundJobs,
            notificationRepository,
            payments,
            new DateTimeOffset(2026, 6, 7, 8, 35, 0, TimeSpan.Zero));

        await job.ExecuteAsync();

        var command = Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Equal("Email", command.Channel);
        Assert.Equal("guest@example.com", command.RecipientAddress);
        Assert.Equal(bookingId, command.RelatedEntityId);
    }

    [Fact]
    public async Task PaymentReminderJob_DailyTimeSweepsAllOutstandingBalances()
    {
        var hotelId = Guid.NewGuid();
        var futureBookingId = Guid.NewGuid();
        var inHouseBookingId = Guid.NewGuid();
        var cancelledBookingId = Guid.NewGuid();
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                BuildPaymentSchedule(hotelId, "SMS", "DailyTime", offsetMinutes: 480)
            ]
        };
        var payments = new CapturingBookingPaymentRepository
        {
            DueBookings =
            [
                BuildDuePayment(futureBookingId, new DateOnly(2026, 6, 12), mobileNumber: "+919876543210"),
                BuildDuePayment(inHouseBookingId, new DateOnly(2026, 6, 6), mobileNumber: "+919876543211", bookingStatus: "CheckedIn"),
                BuildDuePayment(cancelledBookingId, new DateOnly(2026, 6, 8), mobileNumber: "+919876543212", bookingStatus: "Cancelled")
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreatePaymentReminderJob(
            backgroundJobs,
            notificationRepository,
            payments,
            new DateTimeOffset(2026, 6, 8, 2, 35, 0, TimeSpan.Zero));

        await job.ExecuteAsync();

        Assert.Equal(2, notificationRepository.EnqueueCommands.Count);
        Assert.Contains(notificationRepository.EnqueueCommands, command => command.RelatedEntityId == futureBookingId && command.Priority == "Normal");
        Assert.Contains(notificationRepository.EnqueueCommands, command => command.RelatedEntityId == inHouseBookingId && command.Priority == "High");
        Assert.DoesNotContain(notificationRepository.EnqueueCommands, command => command.RelatedEntityId == cancelledBookingId);
        var query = Assert.Single(payments.Commands);
        Assert.Null(query.CheckInFrom);
        Assert.Null(query.CheckInTo);
        Assert.All(notificationRepository.EnqueueCommands, command =>
            Assert.Equal(new DateTime(2026, 6, 8, 2, 30, 0, DateTimeKind.Utc), command.ScheduledOnUtc));
    }

    [Fact]
    public async Task PaymentReminderJob_SkipsAlreadyQueuedReminderBeforeEnqueue()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var scheduleId = Guid.NewGuid();
        var targetDate = new DateOnly(2026, 6, 8);
        var idempotencyKey = $"paymentreminderjob:{scheduleId:N}:{bookingId:N}:20260608:sms";
        var notificationRepository = new CapturingNotificationRepository
        {
            ExistingQueueRows =
            [
                new NotificationQueueRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    EventCode = "PAYMENT_DUE_REMINDER",
                    Channel = "SMS",
                    RelatedEntityType = "Booking",
                    RelatedEntityId = bookingId,
                    QueueStatus = "Sent",
                    ScheduledOnUtc = new DateTime(2026, 6, 7, 8, 30, 0, DateTimeKind.Utc),
                    IdempotencyKey = idempotencyKey
                }
            ],
            ReminderSchedules =
            [
                BuildPaymentSchedule(hotelId, "SMS", "BeforeCheckIn", offsetMinutes: 1440, scheduleId: scheduleId)
            ]
        };
        var payments = new CapturingBookingPaymentRepository
        {
            DueBookings =
            [
                BuildDuePayment(bookingId, targetDate, mobileNumber: "+919876543210")
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreatePaymentReminderJob(
            backgroundJobs,
            notificationRepository,
            payments,
            new DateTimeOffset(2026, 6, 7, 8, 35, 0, TimeSpan.Zero));

        await job.ExecuteAsync();

        Assert.Empty(notificationRepository.EnqueueCommands);
    }

    [Fact]
    public async Task PaymentReminderJob_DeduplicatesMissingRecipientSkip()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                BuildPaymentSchedule(hotelId, "SMS", "BeforeCheckIn", offsetMinutes: 1440)
            ]
        };
        var payments = new CapturingBookingPaymentRepository
        {
            DueBookings =
            [
                BuildDuePayment(bookingId, new DateOnly(2026, 6, 8))
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreatePaymentReminderJob(
            backgroundJobs,
            notificationRepository,
            payments,
            new DateTimeOffset(2026, 6, 7, 8, 35, 0, TimeSpan.Zero));

        await job.ExecuteAsync();
        await job.ExecuteAsync();

        var log = Assert.Single(notificationRepository.LogCommands);
        Assert.Equal("Skipped", log.DeliveryStatus);
        Assert.Contains("Recipient address is missing", log.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(notificationRepository.EnqueueCommands);
    }

    [Theory]
    [InlineData("Push")]
    [InlineData("InApp")]
    public async Task PaymentReminderJob_SkipsUnsupportedChannelsWithoutEnqueueFanOut(string channel)
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                BuildPaymentSchedule(hotelId, channel, "BeforeCheckIn", offsetMinutes: 1440)
            ]
        };
        var payments = new CapturingBookingPaymentRepository
        {
            DueBookings =
            [
                BuildDuePayment(bookingId, new DateOnly(2026, 6, 8), mobileNumber: "+919876543210")
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreatePaymentReminderJob(
            backgroundJobs,
            notificationRepository,
            payments,
            new DateTimeOffset(2026, 6, 7, 8, 35, 0, TimeSpan.Zero));

        await job.ExecuteAsync();
        await job.ExecuteAsync();

        var log = Assert.Single(notificationRepository.LogCommands);
        Assert.Equal("Skipped", log.DeliveryStatus);
        Assert.Contains("not supported", log.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(notificationRepository.EnqueueCommands);
    }

    [Fact]
    public async Task PaymentReminderJob_IgnoresNonDuePaymentEventSchedules()
    {
        var hotelId = Guid.NewGuid();
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    ReminderCode = "PAYMENT_RECEIVED",
                    ReminderName = "Payment received",
                    EventCode = "PAYMENT_RECEIVED",
                    Channel = "SMS",
                    RecipientType = "Guest",
                    TriggerType = "BeforeCheckIn",
                    OffsetMinutes = 1440,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var payments = new CapturingBookingPaymentRepository
        {
            DueBookings =
            [
                BuildDuePayment(Guid.NewGuid(), new DateOnly(2026, 6, 8), mobileNumber: "+919876543210")
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreatePaymentReminderJob(
            backgroundJobs,
            notificationRepository,
            payments,
            new DateTimeOffset(2026, 6, 7, 8, 35, 0, TimeSpan.Zero));

        await job.ExecuteAsync();

        Assert.Empty(payments.Commands);
        Assert.Empty(notificationRepository.EnqueueCommands);
    }

    [Fact]
    public async Task DailyManagerSummaryJob_QueuesDueScheduleFromReportsAndRecordsHeartbeat()
    {
        var hotelId = Guid.NewGuid();
        var scheduleId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 8, 2, 35, 0, TimeSpan.Zero);
        var notificationRepository = new CapturingNotificationRepository
        {
            ManagerSummarySchedules =
            [
                new ManagerSummaryScheduleRecord
                {
                    Id = scheduleId,
                    HotelId = hotelId,
                    ScheduleName = "Morning manager summary",
                    SendTimeLocal = new TimeOnly(8, 0),
                    SummaryPeriod = "PreviousDay",
                    Channel = "Email",
                    RecipientEmail = "manager@example.com",
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var reports = new CapturingReportsDashboardRepository
        {
            ManagementDashboard = new ManagementDashboardResult
            {
                Summary = new ManagementDashboardSummaryResult
                {
                    TotalBookings = 4,
                    ConfirmedBookings = 2,
                    CheckedInBookings = 1,
                    CheckedOutBookings = 1,
                    OccupancyPercentage = 72.5m,
                    TotalRevenue = 12000.50m,
                    PaidAmount = 9000m,
                    BalanceAmount = 3000.50m,
                    AverageDailyRate = 2500m,
                    RevenuePerAvailableRoom = 1800m
                }
            },
            RevenueDashboard = new RevenueDashboardResult
            {
                Summary = new RevenueDashboardSummaryResult
                {
                    PaymentCollection = 9000m,
                    RefundAmount = 250m
                }
            },
            FrontDeskDashboard = new FrontDeskDashboardResult
            {
                Summary = new FrontDeskDashboardSummaryResult
                {
                    Arrivals = 3,
                    Departures = 2,
                    InHouseGuests = 8,
                    PendingCheckIns = 1,
                    PendingCheckouts = 1,
                    BalanceDueBookings = 2
                }
            },
            HousekeepingSummary = new ReportsHousekeepingDashboardSummaryResult
            {
                DirtyRooms = 5,
                PendingTasks = 2,
                AssignedTasks = 3,
                FailedInspections = 1
            },
            MaintenanceSummary = new MaintenanceDashboardSummaryResult
            {
                OpenRequests = 2,
                AssignedRequests = 1,
                InProgressRequests = 1,
                UrgentRequests = 1,
                OutOfServiceRooms = 1,
                OutOfOrderRooms = 0
            }
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateDailyManagerSummaryJob(backgroundJobs, notificationRepository, reports, nowUtc);

        await job.ExecuteAsync();

        var command = Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Equal("DAILY_MANAGER_SUMMARY", command.EventCode);
        Assert.Equal("Email", command.Channel);
        Assert.Equal("Manager", command.RecipientType);
        Assert.Equal("manager@example.com", command.RecipientAddress);
        Assert.Equal(scheduleId, command.RelatedEntityId);
        Assert.Contains("Bookings: total 4", command.Body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Revenue: total 12000.50", command.Body, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(command.IdempotencyKey);
        Assert.Equal(new DateTime(2026, 6, 8, 2, 30, 0, DateTimeKind.Utc), command.ScheduledOnUtc);
        Assert.Single(reports.ManagementCommands);
        Assert.Equal(new DateOnly(2026, 6, 7), reports.ManagementCommands[0].FromDate);
        Assert.Equal(new DateOnly(2026, 6, 7), reports.ManagementCommands[0].ToDate);
        Assert.Single(reports.RevenueCommands);
        Assert.Single(reports.FrontDeskCommands);
        Assert.Single(reports.HousekeepingCommands);
        Assert.Single(reports.MaintenanceCommands);
        Assert.Equal("DailyManagerSummaryJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Queued 1 manager summary", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DailyManagerSummaryJob_DoesNotQueueBeforeLocalDueWindow()
    {
        var hotelId = Guid.NewGuid();
        var notificationRepository = new CapturingNotificationRepository
        {
            ManagerSummarySchedules =
            [
                new ManagerSummaryScheduleRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    ScheduleName = "Morning manager summary",
                    SendTimeLocal = new TimeOnly(8, 0),
                    SummaryPeriod = "PreviousDay",
                    Channel = "Email",
                    RecipientEmail = "manager@example.com",
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var reports = new CapturingReportsDashboardRepository();
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateDailyManagerSummaryJob(
            backgroundJobs,
            notificationRepository,
            reports,
            new DateTimeOffset(2026, 6, 8, 2, 15, 0, TimeSpan.Zero));

        await job.ExecuteAsync();

        Assert.Empty(notificationRepository.EnqueueCommands);
        Assert.Empty(notificationRepository.LogCommands);
        Assert.Empty(reports.ManagementCommands);
        Assert.Equal("DailyManagerSummaryJob", backgroundJobs.LastJobName);
        Assert.Contains("Queued 0 manager summary", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DailyManagerSummaryJob_SkipsAlreadyQueuedSummaryBeforeReportFanOut()
    {
        var hotelId = Guid.NewGuid();
        var scheduleId = Guid.NewGuid();
        var notificationRepository = new CapturingNotificationRepository
        {
            ManagerSummarySchedules =
            [
                new ManagerSummaryScheduleRecord
                {
                    Id = scheduleId,
                    HotelId = hotelId,
                    ScheduleName = "Morning manager summary",
                    SendTimeLocal = new TimeOnly(8, 0),
                    SummaryPeriod = "PreviousDay",
                    Channel = "Email",
                    RecipientEmail = "manager@example.com",
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var reports = new CapturingReportsDashboardRepository();
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateDailyManagerSummaryJob(
            backgroundJobs,
            notificationRepository,
            reports,
            new DateTimeOffset(2026, 6, 8, 2, 35, 0, TimeSpan.Zero));

        await job.ExecuteAsync();
        await job.ExecuteAsync();

        Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Single(reports.ManagementCommands);
        Assert.Single(reports.RevenueCommands);
        Assert.Single(reports.FrontDeskCommands);
        Assert.Single(reports.HousekeepingCommands);
        Assert.Single(reports.MaintenanceCommands);
    }

    [Fact]
    public async Task DailyManagerSummaryJob_DeduplicatesMissingRecipientSkipWithoutReportFanOut()
    {
        var hotelId = Guid.NewGuid();
        var scheduleId = Guid.NewGuid();
        var notificationRepository = new CapturingNotificationRepository
        {
            ManagerSummarySchedules =
            [
                new ManagerSummaryScheduleRecord
                {
                    Id = scheduleId,
                    HotelId = hotelId,
                    ScheduleName = "Morning manager summary",
                    SendTimeLocal = new TimeOnly(8, 0),
                    SummaryPeriod = "PreviousDay",
                    Channel = "Email",
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var reports = new CapturingReportsDashboardRepository();
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateDailyManagerSummaryJob(
            backgroundJobs,
            notificationRepository,
            reports,
            new DateTimeOffset(2026, 6, 8, 2, 35, 0, TimeSpan.Zero));

        await job.ExecuteAsync();
        await job.ExecuteAsync();

        var log = Assert.Single(notificationRepository.LogCommands);
        Assert.Equal("Skipped", log.DeliveryStatus);
        Assert.Equal(scheduleId, log.RelatedEntityId);
        Assert.Contains("Recipient address is missing", log.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(notificationRepository.EnqueueCommands);
        Assert.Empty(reports.ManagementCommands);
    }

    [Fact]
    public async Task DailyManagerSummaryJob_CreatesInAppNotificationDirectly()
    {
        var hotelId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var scheduleId = Guid.NewGuid();
        var notificationRepository = new CapturingNotificationRepository
        {
            ManagerSummarySchedules =
            [
                new ManagerSummaryScheduleRecord
                {
                    Id = scheduleId,
                    HotelId = hotelId,
                    ScheduleName = "Morning manager summary",
                    SendTimeLocal = new TimeOnly(8, 0),
                    SummaryPeriod = "PreviousDay",
                    Channel = "InApp",
                    RecipientUserId = userId,
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var reports = new CapturingReportsDashboardRepository();
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateDailyManagerSummaryJob(
            backgroundJobs,
            notificationRepository,
            reports,
            new DateTimeOffset(2026, 6, 8, 2, 35, 0, TimeSpan.Zero));

        await job.ExecuteAsync();

        var inApp = Assert.Single(notificationRepository.InAppCreateCommands);
        Assert.Equal(userId, inApp.UserId);
        Assert.Equal("DAILY_MANAGER_SUMMARY", inApp.EventCode);
        Assert.Equal(scheduleId, inApp.RelatedEntityId);
        Assert.Empty(notificationRepository.EnqueueCommands);
        var log = Assert.Single(notificationRepository.LogCommands);
        Assert.Equal("Sent", log.DeliveryStatus);
        Assert.Equal("InApp", log.ProviderName);
        Assert.Contains($"ScheduleId={scheduleId:N}", log.ProviderMessageId, StringComparison.OrdinalIgnoreCase);
        Assert.Single(reports.ManagementCommands);
    }

    [Fact]
    public async Task DailyManagerSummaryJob_SkipsUnsupportedPushWithoutReportFanOut()
    {
        var hotelId = Guid.NewGuid();
        var scheduleId = Guid.NewGuid();
        var notificationRepository = new CapturingNotificationRepository
        {
            ManagerSummarySchedules =
            [
                new ManagerSummaryScheduleRecord
                {
                    Id = scheduleId,
                    HotelId = hotelId,
                    ScheduleName = "Morning manager summary",
                    SendTimeLocal = new TimeOnly(8, 0),
                    SummaryPeriod = "PreviousDay",
                    Channel = "Push",
                    RecipientUserId = Guid.NewGuid(),
                    IsEnabled = true,
                    Status = "Active"
                }
            ]
        };
        var reports = new CapturingReportsDashboardRepository();
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = CreateDailyManagerSummaryJob(
            backgroundJobs,
            notificationRepository,
            reports,
            new DateTimeOffset(2026, 6, 8, 2, 35, 0, TimeSpan.Zero));

        await job.ExecuteAsync();
        await job.ExecuteAsync();

        var log = Assert.Single(notificationRepository.LogCommands);
        Assert.Equal("Skipped", log.DeliveryStatus);
        Assert.Contains("not supported", log.ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(notificationRepository.EnqueueCommands);
        Assert.Empty(notificationRepository.InAppCreateCommands);
        Assert.Empty(reports.ManagementCommands);
    }

    [Fact]
    public async Task HousekeepingOverdueTaskJob_ReportsDegradedWhenOpenTasksArePastScheduledDate()
    {
        var hotelId = Guid.NewGuid();
        var communication = new CapturingCommunicationRepository([new Hotel
        {
            HotelId = hotelId,
            IsActive = true,
            Status = "Active"
        }]);
        var housekeeping = new CapturingHousekeepingRepository
        {
            Tasks =
            [
                new HousekeepingTaskResult
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    TaskStatus = "Assigned",
                    TaskNumber = "HK-1",
                    ScheduledDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1))
                },
                new HousekeepingTaskResult
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    TaskStatus = "Assigned",
                    TaskNumber = "HK-2",
                    ScheduledDate = DateOnly.FromDateTime(DateTime.UtcNow)
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = new HousekeepingOverdueTaskJob(
            backgroundJobs,
            communication,
            housekeeping,
            NullLogger<HousekeepingOverdueTaskJob>.Instance);

        await job.ExecuteAsync();

        Assert.Contains(housekeeping.Commands, command => command.HotelId == hotelId && command.TaskStatus == "Assigned" && command.OverdueOnly);
        Assert.Equal("HousekeepingOverdueTaskJob", backgroundJobs.LastJobName);
        Assert.Equal("Degraded", backgroundJobs.LastStatus);
        Assert.Contains("Found 1 overdue housekeeping task", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MaintenanceOverdueRequestJob_ReportsDegradedWhenOpenRequestsArePastExpectedCompletion()
    {
        var hotelId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 9, 0, 0, TimeSpan.Zero);
        var communication = new CapturingCommunicationRepository([new Hotel
        {
            HotelId = hotelId,
            IsActive = true,
            Status = "Active"
        }]);
        var maintenance = new CapturingMaintenanceRepository
        {
            Requests =
            [
                new MaintenanceRequestResult
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    RequestStatus = "InProgress",
                    RequestNumber = "MR-1",
                    ExpectedCompletionOnUtc = nowUtc.UtcDateTime.AddMinutes(-30)
                },
                new MaintenanceRequestResult
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    RequestStatus = "InProgress",
                    RequestNumber = "MR-2",
                    ExpectedCompletionOnUtc = nowUtc.UtcDateTime.AddHours(1)
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = new MaintenanceOverdueRequestJob(
            backgroundJobs,
            communication,
            maintenance,
            new FixedTimeProvider(nowUtc),
            NullLogger<MaintenanceOverdueRequestJob>.Instance);

        await job.ExecuteAsync();

        Assert.Contains(maintenance.Commands, command => command.HotelId == hotelId && command.RequestStatus == "InProgress" && command.ExpectedCompletionBeforeUtc == nowUtc.UtcDateTime);
        Assert.Equal("MaintenanceOverdueRequestJob", backgroundJobs.LastJobName);
        Assert.Equal("Degraded", backgroundJobs.LastStatus);
        Assert.Contains("Found 1 overdue maintenance request", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MaintenanceOverdueRequestJob_ReportsHealthyWhenNoRequestsAreOverdue()
    {
        var hotelId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 9, 0, 0, TimeSpan.Zero);
        var communication = new CapturingCommunicationRepository([new Hotel
        {
            HotelId = hotelId,
            IsActive = true,
            Status = "Active"
        }]);
        var maintenance = new CapturingMaintenanceRepository
        {
            Requests =
            [
                new MaintenanceRequestResult
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    RequestStatus = "Assigned",
                    RequestNumber = "MR-1",
                    ExpectedCompletionOnUtc = nowUtc.UtcDateTime.AddMinutes(30)
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = new MaintenanceOverdueRequestJob(
            backgroundJobs,
            communication,
            maintenance,
            new FixedTimeProvider(nowUtc),
            NullLogger<MaintenanceOverdueRequestJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Found 0 overdue maintenance request", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
        Assert.All(maintenance.Commands, command => Assert.Equal(nowUtc.UtcDateTime, command.ExpectedCompletionBeforeUtc));
    }

    [Fact]
    public async Task MaintenanceOverdueRequestJob_RecordsUnhealthyHeartbeatAndRethrows_WhenRepositoryFails()
    {
        var hotelId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 9, 0, 0, TimeSpan.Zero);
        var communication = new CapturingCommunicationRepository([new Hotel
        {
            HotelId = hotelId,
            IsActive = true,
            Status = "Active"
        }]);
        var maintenance = new CapturingMaintenanceRepository
        {
            RequestsException = new InvalidOperationException("maintenance query failed")
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = new MaintenanceOverdueRequestJob(
            backgroundJobs,
            communication,
            maintenance,
            new FixedTimeProvider(nowUtc),
            NullLogger<MaintenanceOverdueRequestJob>.Instance);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => job.ExecuteAsync());

        Assert.Equal("maintenance query failed", exception.Message);
        Assert.Equal("MaintenanceOverdueRequestJob", backgroundJobs.LastJobName);
        Assert.Equal("Unhealthy", backgroundJobs.LastStatus);
        Assert.Contains("maintenance query failed", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MaintenanceOverdueRequestJob_PaginatesSqlFilteredOverdueRequests()
    {
        var hotelId = Guid.NewGuid();
        var nowUtc = new DateTimeOffset(2026, 6, 7, 9, 0, 0, TimeSpan.Zero);
        var communication = new CapturingCommunicationRepository([new Hotel
        {
            HotelId = hotelId,
            IsActive = true,
            Status = "Active"
        }]);
        var maintenance = new CapturingMaintenanceRepository
        {
            Requests = Enumerable.Range(1, 201)
                .Select(index => new MaintenanceRequestResult
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    RequestStatus = "InProgress",
                    RequestNumber = $"MR-{index}",
                    ExpectedCompletionOnUtc = nowUtc.UtcDateTime.AddMinutes(-index)
                })
                .ToList()
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = new MaintenanceOverdueRequestJob(
            backgroundJobs,
            communication,
            maintenance,
            new FixedTimeProvider(nowUtc),
            NullLogger<MaintenanceOverdueRequestJob>.Instance);

        await job.ExecuteAsync();

        Assert.Contains(maintenance.Commands, command => command.RequestStatus == "InProgress" && command.PageNumber == 1 && command.PageSize == 200);
        Assert.Contains(maintenance.Commands, command => command.RequestStatus == "InProgress" && command.PageNumber == 2 && command.PageSize == 200);
        Assert.Equal("Degraded", backgroundJobs.LastStatus);
        Assert.Contains("Found 201 overdue maintenance request", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MaintenanceOverdueRequestJob_UsesTimeProviderUnhealthyHeartbeatAndSqlSideOverdueFilter()
    {
        var root = FindRepoRoot();
        var productionJobs = File.ReadAllText(Path.Combine(
            root,
            "src",
            "AtithiSuite.Infrastructure",
            "BackgroundJobs",
            "ProductionReadinessJobs.cs"));
        var jobSource = SliceBetween(
            productionJobs,
            "public sealed class MaintenanceOverdueRequestJob",
            "public sealed class ReportAggregationJobOptions");
        var repositorySource = File.ReadAllText(Path.Combine(
            root,
            "src",
            "AtithiSuite.Infrastructure",
            "Repositories",
            "MaintenanceRepository.cs"));

        Assert.Contains("TimeProvider", jobSource, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DateTime.UtcNow", jobSource, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ExpectedCompletionBeforeUtc", jobSource, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"Unhealthy\"", jobSource, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("m.ExpectedCompletionOnUtc IS NOT NULL AND m.ExpectedCompletionOnUtc < @ExpectedCompletionBeforeUtc", repositorySource, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DispatchOnceAsync_MarksQueueItemFailed_WhenNoProviderSupportsChannel()
    {
        var queueId = Guid.NewGuid();
        var repository = new CapturingNotificationRepository
        {
            DueRows =
            [
                new NotificationQueueRecord
                {
                    Id = queueId,
                    Channel = "WhatsApp",
                    RecipientAddress = "+919876543210",
                    Body = "Confirmed",
                    QueueStatus = "Processing"
                }
            ]
        };

        await DispatchAsync(repository, new AcceptingProvider());

        var skippedCommand = Assert.Single(repository.SkippedCommands);
        Assert.Equal(queueId, skippedCommand.Id);
        Assert.Contains("No provider is registered", skippedCommand.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(repository.FailedCommands);
    }

    [Fact]
    public async Task DispatchOnceAsync_UsesRetryDelay_WhenProviderRejects()
    {
        var queueId = Guid.NewGuid();
        var repository = new CapturingNotificationRepository
        {
            DueRows =
            [
                new NotificationQueueRecord
                {
                    Id = queueId,
                    Channel = "Email",
                    RecipientAddress = "guest@example.com",
                    Body = "Confirmed",
                    AttemptCount = 1,
                    QueueStatus = "Processing"
                }
            ]
        };

        await DispatchAsync(repository, new RejectingProvider());

        Assert.Single(repository.FailedCommands);
        Assert.Equal(queueId, repository.FailedCommands[0].QueueId);
        Assert.Equal("FakeEmail", repository.FailedCommands[0].ProviderName);
        Assert.Equal("Provider timeout.", repository.FailedCommands[0].ErrorMessage);
        Assert.Equal(15, repository.FailedCommands[0].RetryDelayMinutes);
        Assert.Equal(1, repository.FailedCommands[0].ExpectedAttemptCount);
    }

    private static async Task DispatchAsync(CapturingNotificationRepository repository, params INotificationProvider[] providers)
    {
        var services = new ServiceCollection();
        services.AddSingleton<INotificationRepository>(repository);
        services.AddSingleton<TimeProvider>(new FixedTimeProvider(new DateTimeOffset(2026, 6, 7, 8, 30, 0, TimeSpan.Zero)));
        foreach (var provider in providers)
        {
            services.AddSingleton(provider);
        }

        var providerRoot = services.BuildServiceProvider();
        var worker = new NotificationDispatchWorker(
            providerRoot.GetRequiredService<IServiceScopeFactory>(),
            new FixedOptionsMonitor<NotificationWorkerOptions>(new NotificationWorkerOptions
            {
                BatchSize = 25,
                PollIntervalSeconds = 60,
                ProcessingTimeoutMinutes = 10
            }),
            NullLogger<NotificationDispatchWorker>.Instance);

        var method = typeof(NotificationDispatchWorker).GetMethod(
            "DispatchOnceAsync",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            ?? throw new MissingMethodException(nameof(NotificationDispatchWorker), "DispatchOnceAsync");

        var task = (Task)method.Invoke(worker, [new NotificationWorkerOptions { BatchSize = 25, ProcessingTimeoutMinutes = 10 }, CancellationToken.None])!;
        await task;
    }

    private static NotificationDispatchJob CreateNotificationDispatchJob(
        CapturingBackgroundJobRepository backgroundJobs,
        CapturingNotificationRepository repository,
        DateTimeOffset nowUtc,
        params INotificationProvider[] providers) =>
        new(
            backgroundJobs,
            repository,
            providers,
            Options.Create(new NotificationWorkerOptions { BatchSize = 25, ProcessingTimeoutMinutes = 10 }),
            new FixedTimeProvider(nowUtc),
            NullLogger<NotificationDispatchJob>.Instance);

    private static string SliceBetween(string source, string startMarker, string endMarker)
    {
        var start = source.IndexOf(startMarker, StringComparison.Ordinal);
        var end = source.IndexOf(endMarker, start + startMarker.Length, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Could not find {startMarker}.");
        Assert.True(end > start, $"Could not find {endMarker}.");
        return source[start..end];
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, ".git")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Could not find repository root.");
    }

    private static CheckInReminderJob CreateCheckInReminderJob(
        CapturingBackgroundJobRepository backgroundJobs,
        CapturingNotificationRepository notificationRepository,
        CapturingCheckInRepository checkIns,
        DateTimeOffset nowUtc) =>
        new(
            backgroundJobs,
            notificationRepository,
            checkIns,
            Options.Create(new OperationalReminderOptions
            {
                OperationalTimeZoneId = "India Standard Time",
                DefaultCheckInTimeLocal = "02:00 PM",
                DefaultCheckoutTimeLocal = "11:00 AM",
                ReminderDueWindowMinutes = 15
            }),
            new FixedTimeProvider(nowUtc),
            NullLogger<CheckInReminderJob>.Instance);

    private static CheckoutReminderJob CreateCheckoutReminderJob(
        CapturingBackgroundJobRepository backgroundJobs,
        CapturingNotificationRepository notificationRepository,
        CapturingCheckoutRepository checkouts,
        DateTimeOffset nowUtc) =>
        new(
            backgroundJobs,
            notificationRepository,
            checkouts,
            Options.Create(new OperationalReminderOptions
            {
                OperationalTimeZoneId = "India Standard Time",
                DefaultCheckInTimeLocal = "02:00 PM",
                DefaultCheckoutTimeLocal = "11:00 AM",
                ReminderDueWindowMinutes = 15
            }),
            new FixedTimeProvider(nowUtc),
            NullLogger<CheckoutReminderJob>.Instance);

    private static PaymentReminderJob CreatePaymentReminderJob(
        CapturingBackgroundJobRepository backgroundJobs,
        CapturingNotificationRepository notificationRepository,
        CapturingBookingPaymentRepository payments,
        DateTimeOffset nowUtc) =>
        new(
            backgroundJobs,
            notificationRepository,
            payments,
            Options.Create(new OperationalReminderOptions
            {
                OperationalTimeZoneId = "India Standard Time",
                DefaultCheckInTimeLocal = "02:00 PM",
                DefaultCheckoutTimeLocal = "11:00 AM",
                ReminderDueWindowMinutes = 15
            }),
            new FixedTimeProvider(nowUtc),
            NullLogger<PaymentReminderJob>.Instance);

    private static DailyManagerSummaryJob CreateDailyManagerSummaryJob(
        CapturingBackgroundJobRepository backgroundJobs,
        CapturingNotificationRepository notificationRepository,
        CapturingReportsDashboardRepository reports,
        DateTimeOffset nowUtc) =>
        new(
            backgroundJobs,
            notificationRepository,
            reports,
            Options.Create(new OperationalReminderOptions
            {
                OperationalTimeZoneId = "India Standard Time",
                DefaultCheckInTimeLocal = "02:00 PM",
                DefaultCheckoutTimeLocal = "11:00 AM",
                ReminderDueWindowMinutes = 15
            }),
            new FixedTimeProvider(nowUtc),
            NullLogger<DailyManagerSummaryJob>.Instance);

    private static NotificationReminderScheduleRecord BuildPaymentSchedule(
        Guid hotelId,
        string channel,
        string triggerType,
        int offsetMinutes,
        Guid? scheduleId = null) =>
        new()
        {
            Id = scheduleId ?? Guid.NewGuid(),
            HotelId = hotelId,
            ReminderCode = "PAYMENT_DUE_REMINDER",
            ReminderName = "Payment due",
            EventCode = "PAYMENT_DUE_REMINDER",
            Channel = channel,
            RecipientType = "Guest",
            TriggerType = triggerType,
            OffsetMinutes = offsetMinutes,
            IsEnabled = true,
            Status = "Active"
        };

    private static BookingPaymentDueRecord BuildDuePayment(
        Guid bookingId,
        DateOnly checkInDate,
        string? emailAddress = null,
        string? mobileNumber = null,
        string bookingStatus = "Confirmed") =>
        new()
        {
            BookingId = bookingId,
            BookingNumber = $"BK-{bookingId.ToString("N")[..4]}",
            GuestName = "Asha Patel",
            EmailAddress = emailAddress,
            MobileNumber = mobileNumber,
            CheckInDate = checkInDate,
            CheckoutDate = checkInDate.AddDays(2),
            GrandTotalAmount = 5000m,
            PaidAmount = 2000m,
            BalanceAmount = 3000m,
            BookingStatus = bookingStatus,
            PaymentStatus = "PartiallyPaid"
        };

    private static CheckInArrivalResult BuildArrival(
        Guid bookingId,
        Guid hotelId,
        DateOnly checkInDate,
        string bookingStatus,
        string? mobileNumber) =>
        new()
        {
            BookingId = bookingId,
            BookingNumber = $"BK-{bookingId.ToString("N")[..4]}",
            HotelId = hotelId,
            HotelName = "Sunshine Grand",
            BookingStatus = bookingStatus,
            CheckInDate = checkInDate,
            ExpectedArrivalTime = "02:00 PM",
            CustomerName = "Asha Patel",
            CustomerMobile = mobileNumber,
            PrimaryGuestName = "Asha Patel"
        };

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private sealed class AcceptingProvider : INotificationProvider
    {
        public string Channel => "Email";
        public string ProviderName => "FakeEmail";
        public Task<NotificationProviderSendResult> SendAsync(NotificationProviderMessage message, CancellationToken cancellationToken = default) =>
            Task.FromResult(NotificationProviderSendResult.Accepted(ProviderName, "provider-message-id"));
    }

    private sealed class RejectingProvider : INotificationProvider
    {
        public string Channel => "Email";
        public string ProviderName => "FakeEmail";
        public Task<NotificationProviderSendResult> SendAsync(NotificationProviderMessage message, CancellationToken cancellationToken = default) =>
            Task.FromResult(NotificationProviderSendResult.Failed(ProviderName, "Provider timeout."));
    }

    private sealed class ThrowingProvider : INotificationProvider
    {
        private readonly string _message;

        public ThrowingProvider(string message) => _message = message;

        public string Channel => "Email";
        public string ProviderName => "FakeEmail";
        public Task<NotificationProviderSendResult> SendAsync(NotificationProviderMessage message, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(_message);
    }

    private sealed class FixedOptionsMonitor<T> : IOptionsMonitor<T>
    {
        public FixedOptionsMonitor(T value) => CurrentValue = value;
        public T CurrentValue { get; }
        public T Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    private sealed class CapturingNotificationRepository : INotificationRepository
    {
        public IReadOnlyList<NotificationQueueRecord> DueRows { get; init; } = [];
        public IReadOnlyList<NotificationQueueRecord> RetryFailedDueRows { get; init; } = [];
        public IReadOnlyList<NotificationQueueRecord> ExistingQueueRows { get; init; } = [];
        public IReadOnlyList<NotificationReminderScheduleRecord> ReminderSchedules { get; init; } = [];
        public IReadOnlyList<ManagerSummaryScheduleRecord> ManagerSummarySchedules { get; init; } = [];
        public IReadOnlyList<NotificationLogRecord> ExistingLogs { get; init; } = [];
        public Exception? ClaimDueException { get; init; }
        public Exception? RetryFailedDueException { get; init; }
        public Exception? MarkSentException { get; init; }
        public Exception? MarkFailedException { get; init; }
        public Exception? MarkSkippedException { get; init; }
        public List<NotificationClaimDueCommand> ClaimDueCommands { get; } = [];
        public List<NotificationMarkSentCommand> SentCommands { get; } = [];
        public List<NotificationMarkFailedCommand> FailedCommands { get; } = [];
        public List<NotificationRetryFailedDueCommand> RetryFailedDueCommands { get; } = [];
        public List<NotificationEnqueueCommand> EnqueueCommands { get; } = [];
        public List<NotificationCreateLogCommand> LogCommands { get; } = [];
        public List<InAppNotificationCreateCommand> InAppCreateCommands { get; } = [];
        public List<(Guid Id, string? Reason)> SkippedCommands { get; } = [];

        public Task<IReadOnlyList<NotificationQueueRecord>> ClaimDueQueueAsync(NotificationClaimDueCommand command, CancellationToken cancellationToken = default)
        {
            ClaimDueCommands.Add(command);
            if (ClaimDueException is not null)
            {
                throw ClaimDueException;
            }

            return Task.FromResult(DueRows);
        }

        public Task<IReadOnlyList<NotificationQueueRecord>> RetryFailedDueAsync(NotificationRetryFailedDueCommand command, CancellationToken cancellationToken = default)
        {
            RetryFailedDueCommands.Add(command);
            if (RetryFailedDueException is not null)
            {
                throw RetryFailedDueException;
            }

            return Task.FromResult(RetryFailedDueRows);
        }

        public Task MarkSentAsync(NotificationMarkSentCommand command, CancellationToken cancellationToken = default)
        {
            SentCommands.Add(command);
            if (MarkSentException is not null)
            {
                throw MarkSentException;
            }

            return Task.CompletedTask;
        }

        public Task MarkFailedAsync(NotificationMarkFailedCommand command, CancellationToken cancellationToken = default)
        {
            FailedCommands.Add(command);
            if (MarkFailedException is not null)
            {
                throw MarkFailedException;
            }

            return Task.CompletedTask;
        }

        public Task<NotificationDashboardRecord> GetDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationDashboardRecord());
        public Task<NotificationTemplateListResult> GetTemplatesAsync(NotificationTemplateListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationTemplateListResult());
        public Task<NotificationTemplateRecord?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<NotificationTemplateRecord?>(null);
        public Task<NotificationTemplateRecord?> SaveTemplateAsync(NotificationTemplateSaveCommand command, CancellationToken cancellationToken = default) => Task.FromResult<NotificationTemplateRecord?>(command);
        public Task<bool> DeleteTemplateAsync(Guid id, Guid? actorId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<NotificationTemplateVariableRecord>> GetTemplateVariablesAsync(string? templateType, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NotificationTemplateVariableRecord>>([]);
        public Task<NotificationQueueRecord?> EnqueueAsync(NotificationEnqueueCommand command, CancellationToken cancellationToken = default)
        {
            EnqueueCommands.Add(command);
            return Task.FromResult<NotificationQueueRecord?>(new NotificationQueueRecord
            {
                Id = Guid.NewGuid(),
                HotelId = command.HotelId,
                EventCode = command.EventCode,
                Channel = command.Channel,
                RecipientType = command.RecipientType,
                RecipientName = command.RecipientName,
                RecipientAddress = command.RecipientAddress,
                Subject = command.Subject,
                Body = command.Body,
                RelatedEntityType = command.RelatedEntityType,
                RelatedEntityId = command.RelatedEntityId,
                Priority = command.Priority,
                QueueStatus = "Pending",
                ScheduledOnUtc = command.ScheduledOnUtc ?? DateTime.UtcNow,
                IdempotencyKey = command.IdempotencyKey
            });
        }
        public Task<NotificationQueueListResult> GetQueueAsync(NotificationQueueListCommand command, CancellationToken cancellationToken = default)
        {
            var rows = ExistingQueueRows
                .Concat(EnqueueCommands.Select((row, index) => new NotificationQueueRecord
                {
                    Id = Guid.NewGuid(),
                    HotelId = row.HotelId,
                    EventCode = row.EventCode,
                    Channel = row.Channel,
                    RecipientType = row.RecipientType,
                    RecipientName = row.RecipientName,
                    RecipientAddress = row.RecipientAddress,
                    Subject = row.Subject,
                    Body = row.Body,
                    RelatedEntityType = row.RelatedEntityType,
                    RelatedEntityId = row.RelatedEntityId,
                    Priority = row.Priority,
                    QueueStatus = "Pending",
                    ScheduledOnUtc = row.ScheduledOnUtc ?? DateTime.UtcNow.AddSeconds(index),
                    IdempotencyKey = row.IdempotencyKey
                }))
                .Where(row => command.HotelId is null || row.HotelId == command.HotelId)
                .Where(row => command.EventCode is null || row.EventCode.Equals(command.EventCode, StringComparison.OrdinalIgnoreCase))
                .Where(row => command.Channel is null || row.Channel.Equals(command.Channel, StringComparison.OrdinalIgnoreCase))
                .Where(row => command.QueueStatus is null || row.QueueStatus.Equals(command.QueueStatus, StringComparison.OrdinalIgnoreCase))
                .Where(row => command.ScheduledFromUtc is null || row.ScheduledOnUtc >= command.ScheduledFromUtc)
                .Where(row => command.ScheduledToUtc is null || row.ScheduledOnUtc <= command.ScheduledToUtc)
                .Where(row => command.RelatedEntityType is null || string.Equals(row.RelatedEntityType, command.RelatedEntityType, StringComparison.OrdinalIgnoreCase))
                .Where(row => command.RelatedEntityId is null || row.RelatedEntityId == command.RelatedEntityId)
                .ToList();

            return Task.FromResult(new NotificationQueueListResult
            {
                Items = rows.Skip((Math.Max(1, command.Page) - 1) * command.PageSize).Take(command.PageSize).ToList(),
                TotalCount = rows.Count
            });
        }
        public Task<NotificationQueueRecord?> GetQueueItemAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<NotificationQueueRecord?> RetryAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<NotificationQueueRecord?> CancelAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<NotificationQueueRecord?> MarkSkippedAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default)
        {
            SkippedCommands.Add((id, reason));
            if (MarkSkippedException is not null)
            {
                throw MarkSkippedException;
            }

            return Task.FromResult<NotificationQueueRecord?>(null);
        }
        public Task<NotificationLogListResult> GetLogsAsync(NotificationLogListCommand command, CancellationToken cancellationToken = default)
        {
            var rows = ExistingLogs
                .Concat(LogCommands.Cast<NotificationLogRecord>())
                .Where(row => command.HotelId is null || row.HotelId == command.HotelId)
                .Where(row => command.EventCode is null || row.EventCode.Equals(command.EventCode, StringComparison.OrdinalIgnoreCase))
                .Where(row => command.Channel is null || row.Channel.Equals(command.Channel, StringComparison.OrdinalIgnoreCase))
                .Where(row => command.DeliveryStatus is null || row.DeliveryStatus.Equals(command.DeliveryStatus, StringComparison.OrdinalIgnoreCase))
                .Where(row => command.RelatedEntityType is null || string.Equals(row.RelatedEntityType, command.RelatedEntityType, StringComparison.OrdinalIgnoreCase))
                .Where(row => command.RelatedEntityId is null || row.RelatedEntityId == command.RelatedEntityId)
                .ToList();

            var page = rows
                .Skip((Math.Max(1, command.Page) - 1) * command.PageSize)
                .Take(command.PageSize)
                .ToList();

            return Task.FromResult(new NotificationLogListResult
            {
                Items = page,
                TotalCount = rows.Count
            });
        }
        public Task<NotificationLogRecord?> GetLogAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<NotificationLogRecord?>(null);
        public Task<NotificationLogRecord?> CreateLogAsync(NotificationCreateLogCommand command, CancellationToken cancellationToken = default)
        {
            LogCommands.Add(command);
            return Task.FromResult<NotificationLogRecord?>(command);
        }
        public Task<NotificationQueueRecord?> ResendLogAsync(Guid logId, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<IReadOnlyList<NotificationProviderSettingRecord>> GetProviderSettingsAsync(Guid? hotelId, string? channel, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NotificationProviderSettingRecord>>([]);
        public Task<NotificationProviderSettingRecord?> SaveProviderSettingAsync(NotificationProviderSettingSaveCommand command, CancellationToken cancellationToken = default) => Task.FromResult<NotificationProviderSettingRecord?>(command);
        public Task<InAppNotificationListResult> GetInAppNotificationsAsync(InAppNotificationListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new InAppNotificationListResult());
        public Task<InAppNotificationRecord?> CreateInAppNotificationAsync(InAppNotificationCreateCommand command, CancellationToken cancellationToken = default)
        {
            InAppCreateCommands.Add(command);
            return Task.FromResult<InAppNotificationRecord?>(new InAppNotificationRecord
            {
                Id = Guid.NewGuid(),
                HotelId = command.HotelId,
                UserId = command.UserId,
                EventCode = command.EventCode,
                Title = command.Title,
                Message = command.Message,
                Priority = command.Priority,
                RelatedEntityType = command.RelatedEntityType,
                RelatedEntityId = command.RelatedEntityId,
                CreatedOnUtc = DateTime.UtcNow
            });
        }
        public Task<InAppNotificationRecord?> MarkInAppNotificationReadAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default) => Task.FromResult<InAppNotificationRecord?>(null);
        public Task<NotificationReminderScheduleListResult> GetReminderSchedulesAsync(NotificationReminderScheduleListCommand command, CancellationToken cancellationToken = default)
        {
            var rows = ReminderSchedules
                .Where(row => command.Status is null || row.Status.Equals(command.Status, StringComparison.OrdinalIgnoreCase))
                .ToList();
            return Task.FromResult(new NotificationReminderScheduleListResult
            {
                Items = rows,
                TotalCount = rows.Count
            });
        }
        public Task<NotificationReminderScheduleRecord?> SaveReminderScheduleAsync(NotificationReminderScheduleSaveCommand command, CancellationToken cancellationToken = default) => Task.FromResult<NotificationReminderScheduleRecord?>(command);
        public Task<ManagerSummaryScheduleListResult> GetManagerSummarySchedulesAsync(Guid? hotelId, CancellationToken cancellationToken = default)
        {
            var rows = ManagerSummarySchedules
                .Where(row => hotelId is null || row.HotelId == hotelId)
                .ToList();
            return Task.FromResult(new ManagerSummaryScheduleListResult
            {
                Items = rows,
                TotalCount = rows.Count
            });
        }
        public Task<ManagerSummaryScheduleRecord?> SaveManagerSummaryScheduleAsync(ManagerSummaryScheduleSaveCommand command, CancellationToken cancellationToken = default) => Task.FromResult<ManagerSummaryScheduleRecord?>(command);
        public Task<NotificationRuleListResult> GetRulesAsync(NotificationRuleListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationRuleListResult());
        public Task<NotificationRuleRecord?> SaveRuleAsync(NotificationRuleSaveCommand command, CancellationToken cancellationToken = default) => Task.FromResult<NotificationRuleRecord?>(command);
    }

    private sealed class CapturingBackgroundJobRepository : IBackgroundJobRepository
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

        public Task<IReadOnlyList<BackgroundJobDefinitionRecord>> ListDefinitionsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<BackgroundJobRunRecord>> ListRunsAsync(BackgroundJobRunQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> CreateRunAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> EnqueueScheduledRunAsync(BackgroundJobScheduleRunCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> ClaimNextQueuedRunAsync(BackgroundJobClaimCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> HeartbeatRunAsync(BackgroundJobHeartbeatCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> MarkStaleRunningAsync(BackgroundJobStaleRunCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobRunRecord?> CompleteRunAsync(Guid runId, string status, string? errorMessage, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<BackgroundJobDefinitionRecord?> SetEnabledAsync(string jobName, bool isEnabled, Guid actorId, string? reason, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class CapturingCheckInRepository : ICheckInRepository
    {
        public IReadOnlyList<CheckInArrivalResult> Arrivals { get; init; } = [];
        public CheckInQuery? LastQuery { get; private set; }

        public Task<IReadOnlyList<CheckInArrivalResult>> GetArrivalsAsync(CheckInQuery command, CancellationToken cancellationToken = default)
        {
            LastQuery = command;
            var rows = Arrivals
                .Where(row => !command.HotelId.HasValue || row.HotelId == command.HotelId.Value)
                .Where(row => !command.Date.HasValue || row.CheckInDate == command.Date.Value)
                .Where(row => command.Status is null || row.BookingStatus.Equals(command.Status, StringComparison.OrdinalIgnoreCase))
                .ToList();
            return Task.FromResult<IReadOnlyList<CheckInArrivalResult>>(rows);
        }

        public Task<ArrivalListResult> GetHotelArrivalsAsync(HotelArrivalsQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RoomAssignmentOptionsResult?> GetRoomAssignmentOptionsAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<AssignableRoomResult>> GetAvailableRoomsAsync(AvailableRoomsQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RoomAssignmentResult?> AssignRoomAsync(RoomAssignmentCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> ReleaseRoomAssignmentAsync(ReleaseRoomAssignmentCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CheckInReadinessResult?> GetCheckInReadinessAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CheckInResult?> CheckInAsync(CheckInCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<InHouseGuestsResult> GetInHouseGuestsAsync(InHouseGuestsQueryCore query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RegistrationCardResult?> GetRegistrationCardAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class CapturingCheckoutRepository : ICheckoutRepository
    {
        public IReadOnlyList<DepartureListItemResult> Departures { get; init; } = [];
        public DepartureListCommand? LastCommand { get; private set; }

        public Task<DepartureListResult> GetDeparturesAsync(DepartureListCommand command, CancellationToken cancellationToken = default)
        {
            LastCommand = command;
            var rows = Departures
                .Where(row => row.BookingStatus.Equals(command.BookingStatus ?? "CheckedIn", StringComparison.OrdinalIgnoreCase))
                .Where(row => command.IncludeOverdueDepartures
                    ? row.CheckoutDate <= command.DepartureDate
                    : row.CheckoutDate == command.DepartureDate)
                .ToList();

            return Task.FromResult(new DepartureListResult
            {
                HotelId = command.HotelId,
                DepartureDate = command.DepartureDate,
                Items = rows,
                TotalCount = rows.Count
            });
        }

        public Task<CheckoutReadinessResult?> GetReadinessAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<InvoicePreviewResult?> PreviewInvoiceAsync(Guid bookingId, InvoiceBillingCommand command, Guid actorId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CheckoutResult?> ConfirmCheckoutAsync(CheckoutCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<InvoiceDetailResult?> GetInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<InvoiceListResult> GetInvoicesAsync(InvoiceListCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class CapturingBookingPaymentRepository : IBookingPaymentRepository
    {
        public IReadOnlyList<BookingPaymentDueRecord> DueBookings { get; init; } = [];
        public List<BookingPaymentDueCommand> Commands { get; } = [];
        public BookingPaymentDueCommand? LastCommand { get; private set; }

        public Task<BookingPaymentDueResult> GetBookingsDueAsync(BookingPaymentDueCommand command, CancellationToken cancellationToken = default)
        {
            LastCommand = command;
            Commands.Add(command);
            var rows = DueBookings
                .Where(row => !command.CheckInFrom.HasValue || row.CheckInDate >= command.CheckInFrom.Value)
                .Where(row => !command.CheckInTo.HasValue || row.CheckInDate <= command.CheckInTo.Value)
                .ToList();
            var pageSize = command.PageSize <= 0 ? 25 : Math.Min(command.PageSize, 100);
            var page = command.Page <= 0 ? 1 : command.Page;

            return Task.FromResult(new BookingPaymentDueResult
            {
                Items = rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
                TotalCount = rows.Count
            });
        }

        public Task<BookingPaymentSummaryRecord?> GetPaymentSummaryAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<BookingPaymentHistoryRecord>> GetBookingPaymentsAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CollectPaymentResult?> CollectPaymentAsync(CollectPaymentCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PaymentReceiptRecord?> GetReceiptAsync(Guid paymentId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<RefundDueResult> GetRefundsDueAsync(RefundDueCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProcessRefundResult?> ProcessRefundAsync(ProcessRefundCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<BookingRefundHistoryRecord>> GetBookingRefundsAsync(Guid bookingId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HotelPaymentHistoryResult> GetPaymentHistoryAsync(PaymentHistoryCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class CapturingReportsDashboardRepository : IReportsDashboardRepository
    {
        public ManagementDashboardResult ManagementDashboard { get; init; } = new();
        public RevenueDashboardResult RevenueDashboard { get; init; } = new();
        public FrontDeskDashboardResult FrontDeskDashboard { get; init; } = new();
        public ReportsHousekeepingDashboardSummaryResult HousekeepingSummary { get; init; } = new();
        public MaintenanceDashboardSummaryResult MaintenanceSummary { get; init; } = new();
        public List<DashboardDateRangeCommand> ManagementCommands { get; } = [];
        public List<DashboardDateRangeCommand> RevenueCommands { get; } = [];
        public List<FrontDeskDashboardCommand> FrontDeskCommands { get; } = [];
        public List<FrontDeskDashboardCommand> HousekeepingCommands { get; } = [];
        public List<FrontDeskDashboardCommand> MaintenanceCommands { get; } = [];

        public Task<ManagementDashboardResult> GetManagementDashboardAsync(DashboardDateRangeCommand command, CancellationToken cancellationToken = default)
        {
            ManagementCommands.Add(command);
            ManagementDashboard.HotelId = command.HotelId;
            ManagementDashboard.FromDate = command.FromDate;
            ManagementDashboard.ToDate = command.ToDate;
            return Task.FromResult(ManagementDashboard);
        }

        public Task<FrontDeskDashboardResult> GetFrontDeskDashboardAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default)
        {
            FrontDeskCommands.Add(command);
            FrontDeskDashboard.HotelId = command.HotelId;
            FrontDeskDashboard.BusinessDate = command.BusinessDate;
            return Task.FromResult(FrontDeskDashboard);
        }

        public Task<RevenueDashboardResult> GetRevenueDashboardAsync(DashboardDateRangeCommand command, CancellationToken cancellationToken = default)
        {
            RevenueCommands.Add(command);
            RevenueDashboard.HotelId = command.HotelId;
            RevenueDashboard.FromDate = command.FromDate;
            RevenueDashboard.ToDate = command.ToDate;
            RevenueDashboard.GroupBy = command.GroupBy;
            return Task.FromResult(RevenueDashboard);
        }

        public Task<ReportsHousekeepingDashboardSummaryResult> GetHousekeepingSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default)
        {
            HousekeepingCommands.Add(command);
            HousekeepingSummary.HotelId = command.HotelId;
            HousekeepingSummary.BusinessDate = command.BusinessDate;
            return Task.FromResult(HousekeepingSummary);
        }

        public Task<MaintenanceDashboardSummaryResult> GetMaintenanceSummaryAsync(FrontDeskDashboardCommand command, CancellationToken cancellationToken = default)
        {
            MaintenanceCommands.Add(command);
            MaintenanceSummary.HotelId = command.HotelId;
            MaintenanceSummary.BusinessDate = command.BusinessDate;
            return Task.FromResult(MaintenanceSummary);
        }

        public Task<ReportAggregationRunResult> AggregateDailyHotelStatisticsAsync(ReportAggregationCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ReportAggregationRunResult { BusinessDate = command.BusinessDate, AggregatedCount = 1 });

        public Task<IReadOnlyList<ReportDefinitionResult>> GetReportDefinitionsAsync(ReportDefinitionsCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReportDefinitionResult>>([]);

        public Task<ReportResult?> ExecuteReportAsync(ReportCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<ReportResult?>(null);

        public Task<ReportExportResult?> CreateExportAsync(ReportExportCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<ReportExportResult?>(null);
    }

    private sealed class CapturingCommunicationRepository : ICommunicationRepository
    {
        private readonly IReadOnlyList<Hotel> _hotels;

        public CapturingCommunicationRepository(IReadOnlyList<Hotel> hotels)
        {
            _hotels = hotels;
        }

        public Task<IReadOnlyList<Hotel>> ListHotelsAsync(Guid? currentUserId, bool canViewAll, CancellationToken cancellationToken = default) =>
            Task.FromResult(_hotels);

        public Task<bool> HotelExistsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_hotels.Any(hotel => hotel.HotelId == hotelId && !hotel.IsDeleted));
    }

    private sealed class CapturingHousekeepingRepository : IHousekeepingRepository
    {
        public IReadOnlyList<HousekeepingTaskResult> Tasks { get; init; } = [];
        public List<HousekeepingTaskListCommand> Commands { get; } = [];

        public Task<HousekeepingTaskListResult> GetTasksAsync(HousekeepingTaskListCommand command, CancellationToken cancellationToken = default)
        {
            Commands.Add(command);
            var rows = Tasks
                .Where(task => task.HotelId == command.HotelId)
                .Where(task => command.TaskStatus is null || task.TaskStatus.Equals(command.TaskStatus, StringComparison.OrdinalIgnoreCase))
                .Where(task => !command.OverdueOnly || (task.ScheduledDate.HasValue && task.ScheduledDate.Value < DateOnly.FromDateTime(DateTime.UtcNow.Date)))
                .ToList();
            return Task.FromResult(new HousekeepingTaskListResult
            {
                HotelId = command.HotelId,
                Items = rows,
                TotalCount = rows.Count
            });
        }

        public Task<HousekeepingDashboardResult> GetDashboardAsync(HousekeepingDashboardCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HousekeepingStaffWorkloadResult> GetStaffWorkloadAsync(HousekeepingStaffWorkloadCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HousekeepingTaskAccessRecord?> GetTaskAccessAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HousekeepingTaskResult?> CreateTaskAsync(CreateHousekeepingTaskCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HousekeepingTaskResult?> AssignTaskAsync(AssignHousekeepingTaskCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HousekeepingTaskResult?> StartTaskAsync(HousekeepingTaskActionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HousekeepingTaskResult?> CompleteTaskAsync(HousekeepingTaskActionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HousekeepingTaskResult?> InspectTaskAsync(HousekeepingTaskActionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HousekeepingTaskResult?> FailInspectionAsync(FailInspectionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<HousekeepingTaskResult?> CancelTaskAsync(HousekeepingTaskActionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class CapturingMaintenanceRepository : IMaintenanceRepository
    {
        public IReadOnlyList<MaintenanceRequestResult> Requests { get; init; } = [];
        public Exception? RequestsException { get; init; }
        public List<MaintenanceRequestListCommand> Commands { get; } = [];

        public Task<MaintenanceRequestListResult> GetRequestsAsync(MaintenanceRequestListCommand command, CancellationToken cancellationToken = default)
        {
            Commands.Add(command);
            if (RequestsException is not null)
            {
                throw RequestsException;
            }

            var rows = Requests
                .Where(request => request.HotelId == command.HotelId)
                .Where(request => command.RequestStatus is null || request.RequestStatus.Equals(command.RequestStatus, StringComparison.OrdinalIgnoreCase))
                .Where(request => command.ExpectedCompletionBeforeUtc is null ||
                    (request.ExpectedCompletionOnUtc.HasValue && request.ExpectedCompletionOnUtc.Value < command.ExpectedCompletionBeforeUtc.Value))
                .ToList();
            var pageSize = command.PageSize <= 0 ? 50 : command.PageSize;
            var page = command.PageNumber <= 0 ? 1 : command.PageNumber;
            var pageRows = rows.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            return Task.FromResult(new MaintenanceRequestListResult
            {
                HotelId = command.HotelId,
                Items = pageRows,
                TotalCount = rows.Count
            });
        }

        public Task<MaintenanceRequestAccessRecord?> GetRequestAccessAsync(Guid requestId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MaintenanceRequestResult?> CreateRequestAsync(CreateMaintenanceRequestCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MaintenanceRequestResult?> AssignRequestAsync(AssignMaintenanceRequestCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MaintenanceRequestResult?> StartRequestAsync(MaintenanceRequestActionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MaintenanceRequestResult?> CompleteRequestAsync(MaintenanceRequestActionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MaintenanceRequestResult?> ReopenRequestAsync(MaintenanceRequestActionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MaintenanceRequestResult?> CancelRequestAsync(MaintenanceRequestActionCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
