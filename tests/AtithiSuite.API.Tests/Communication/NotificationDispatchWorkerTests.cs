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
                    QueueStatus = "Processing"
                }
            ]
        };

        await DispatchAsync(repository, new AcceptingProvider());

        Assert.Single(repository.SentCommands);
        Assert.Equal(queueId, repository.SentCommands[0].QueueId);
        Assert.Equal("FakeEmail", repository.SentCommands[0].ProviderName);
        Assert.Equal("provider-message-id", repository.SentCommands[0].ProviderMessageId);
        Assert.Empty(repository.FailedCommands);
    }

    [Fact]
    public async Task NotificationDispatchJob_MarksQueueItemSentAndRecordsHeartbeat_WhenProviderAccepts()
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
                    QueueStatus = "Processing"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = new NotificationDispatchJob(
            backgroundJobs,
            repository,
            [new AcceptingProvider()],
            Options.Create(new NotificationWorkerOptions { BatchSize = 25, ProcessingTimeoutMinutes = 10 }),
            NullLogger<NotificationDispatchJob>.Instance);

        await job.ExecuteAsync();

        Assert.Single(repository.SentCommands);
        Assert.Equal(queueId, repository.SentCommands[0].QueueId);
        Assert.Equal("NotificationDispatchJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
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
            NullLogger<NotificationRetryJob>.Instance);

        await job.ExecuteAsync();

        var command = Assert.Single(repository.RetryFailedDueCommands);
        Assert.Equal(100, command.BatchSize);
        Assert.Equal("NotificationRetryJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Queued 1 failed notification", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CheckInReminderJob_QueuesReminderForDueArrivalAndRecordsHeartbeat()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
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
                    CheckInDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
                    CustomerName = "Asha Patel",
                    CustomerMobile = "+919876543210",
                    PrimaryGuestName = "Asha Patel"
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = new CheckInReminderJob(
            backgroundJobs,
            notificationRepository,
            checkIns,
            NullLogger<CheckInReminderJob>.Instance);

        await job.ExecuteAsync();

        var command = Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Equal("CHECKIN_REMINDER", command.EventCode);
        Assert.Equal("SMS", command.Channel);
        Assert.Equal(bookingId, command.RelatedEntityId);
        Assert.Equal("+919876543210", command.RecipientAddress);
        Assert.Contains("Check-in", command.Subject, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(command.IdempotencyKey);
        Assert.Equal(hotelId, checkIns.LastQuery?.HotelId);
        Assert.Equal("CheckInReminderJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Queued 1 check-in reminder", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CheckoutReminderJob_QueuesReminderForDueDepartureAndIgnoresOverdueDeparture()
    {
        var hotelId = Guid.NewGuid();
        var dueBookingId = Guid.NewGuid();
        var overdueBookingId = Guid.NewGuid();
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
        var targetDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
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
                    CheckoutDate = targetDate
                },
                new DepartureListItemResult
                {
                    BookingId = overdueBookingId,
                    BookingNumber = "BK-199",
                    GuestName = "Old Stay",
                    MobileNumber = "+919000000000",
                    BookingStatus = "CheckedIn",
                    CheckInDate = targetDate.AddDays(-4),
                    CheckoutDate = targetDate.AddDays(-1)
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = new CheckoutReminderJob(
            backgroundJobs,
            notificationRepository,
            checkouts,
            NullLogger<CheckoutReminderJob>.Instance);

        await job.ExecuteAsync();

        var command = Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Equal("CHECKOUT_REMINDER", command.EventCode);
        Assert.Equal("WhatsApp", command.Channel);
        Assert.Equal(dueBookingId, command.RelatedEntityId);
        Assert.Equal("+919876543210", command.RecipientAddress);
        Assert.Contains("Checkout", command.Subject, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(command.IdempotencyKey);
        Assert.Equal(hotelId, checkouts.LastCommand?.HotelId);
        Assert.Equal("CheckedIn", checkouts.LastCommand?.BookingStatus);
        Assert.Equal("CheckoutReminderJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Queued 1 checkout reminder", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PaymentReminderJob_QueuesReminderForDuePaymentAndRecordsHeartbeat()
    {
        var hotelId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var notificationRepository = new CapturingNotificationRepository
        {
            ReminderSchedules =
            [
                new NotificationReminderScheduleRecord
                {
                    Id = Guid.NewGuid(),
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
        var targetDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        var payments = new CapturingBookingPaymentRepository
        {
            DueBookings =
            [
                new BookingPaymentDueRecord
                {
                    BookingId = bookingId,
                    BookingNumber = "BK-300",
                    GuestName = "Asha Patel",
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
        var job = new PaymentReminderJob(
            backgroundJobs,
            notificationRepository,
            payments,
            NullLogger<PaymentReminderJob>.Instance);

        await job.ExecuteAsync();

        var command = Assert.Single(notificationRepository.EnqueueCommands);
        Assert.Equal("PAYMENT_DUE_REMINDER", command.EventCode);
        Assert.Equal("SMS", command.Channel);
        Assert.Equal(bookingId, command.RelatedEntityId);
        Assert.Equal("+919876543210", command.RecipientAddress);
        Assert.Equal("Normal", command.Priority);
        Assert.Contains("3000.00", command.Body);
        Assert.NotNull(command.IdempotencyKey);
        Assert.Equal(hotelId, payments.LastCommand?.HotelId);
        Assert.Equal(targetDate, payments.LastCommand?.CheckInFrom);
        Assert.Equal(targetDate, payments.LastCommand?.CheckInTo);
        Assert.Equal("PaymentReminderJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Queued 1 payment reminder", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DailyManagerSummaryJob_QueuesDueScheduleFromReportsAndRecordsHeartbeat()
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
                    SendTimeLocal = new TimeOnly(0, 0),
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
        var job = new DailyManagerSummaryJob(
            backgroundJobs,
            notificationRepository,
            reports,
            NullLogger<DailyManagerSummaryJob>.Instance);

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
        Assert.Single(reports.ManagementCommands);
        Assert.Single(reports.RevenueCommands);
        Assert.Single(reports.FrontDeskCommands);
        Assert.Single(reports.HousekeepingCommands);
        Assert.Single(reports.MaintenanceCommands);
        Assert.Equal("DailyManagerSummaryJob", backgroundJobs.LastJobName);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("Queued 1 manager summary", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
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
                    ExpectedCompletionOnUtc = DateTime.UtcNow.AddMinutes(-30)
                },
                new MaintenanceRequestResult
                {
                    Id = Guid.NewGuid(),
                    HotelId = hotelId,
                    RequestStatus = "InProgress",
                    RequestNumber = "MR-2",
                    ExpectedCompletionOnUtc = DateTime.UtcNow.AddHours(1)
                }
            ]
        };
        var backgroundJobs = new CapturingBackgroundJobRepository();
        var job = new MaintenanceOverdueRequestJob(
            backgroundJobs,
            communication,
            maintenance,
            NullLogger<MaintenanceOverdueRequestJob>.Instance);

        await job.ExecuteAsync();

        Assert.Contains(maintenance.Commands, command => command.HotelId == hotelId && command.RequestStatus == "InProgress");
        Assert.Equal("MaintenanceOverdueRequestJob", backgroundJobs.LastJobName);
        Assert.Equal("Degraded", backgroundJobs.LastStatus);
        Assert.Contains("Found 1 overdue maintenance request", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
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

        Assert.Single(repository.FailedCommands);
        Assert.Equal(queueId, repository.FailedCommands[0].QueueId);
        Assert.Equal("Unsupported", repository.FailedCommands[0].ProviderName);
        Assert.Contains("No provider is registered", repository.FailedCommands[0].ErrorMessage);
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
    }

    private static async Task DispatchAsync(CapturingNotificationRepository repository, params INotificationProvider[] providers)
    {
        var services = new ServiceCollection();
        services.AddSingleton<INotificationRepository>(repository);
        foreach (var provider in providers)
        {
            services.AddSingleton(provider);
        }

        var providerRoot = services.BuildServiceProvider();
        var worker = new NotificationDispatchWorker(
            providerRoot.GetRequiredService<IServiceScopeFactory>(),
            new FixedOptionsMonitor<NotificationWorkerOptions>(new NotificationWorkerOptions
            {
                DispatchEnabled = true,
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
        public IReadOnlyList<NotificationReminderScheduleRecord> ReminderSchedules { get; init; } = [];
        public IReadOnlyList<ManagerSummaryScheduleRecord> ManagerSummarySchedules { get; init; } = [];
        public List<NotificationMarkSentCommand> SentCommands { get; } = [];
        public List<NotificationMarkFailedCommand> FailedCommands { get; } = [];
        public List<NotificationRetryFailedDueCommand> RetryFailedDueCommands { get; } = [];
        public List<NotificationEnqueueCommand> EnqueueCommands { get; } = [];
        public List<NotificationCreateLogCommand> LogCommands { get; } = [];

        public Task<IReadOnlyList<NotificationQueueRecord>> ClaimDueQueueAsync(NotificationClaimDueCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(DueRows);

        public Task<IReadOnlyList<NotificationQueueRecord>> RetryFailedDueAsync(NotificationRetryFailedDueCommand command, CancellationToken cancellationToken = default)
        {
            RetryFailedDueCommands.Add(command);
            return Task.FromResult(RetryFailedDueRows);
        }

        public Task MarkSentAsync(NotificationMarkSentCommand command, CancellationToken cancellationToken = default)
        {
            SentCommands.Add(command);
            return Task.CompletedTask;
        }

        public Task MarkFailedAsync(NotificationMarkFailedCommand command, CancellationToken cancellationToken = default)
        {
            FailedCommands.Add(command);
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
        public Task<NotificationQueueListResult> GetQueueAsync(NotificationQueueListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationQueueListResult());
        public Task<NotificationQueueRecord?> GetQueueItemAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<NotificationQueueRecord?> RetryAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<NotificationQueueRecord?> CancelAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<NotificationQueueRecord?> MarkSkippedAsync(Guid id, Guid? actorId, string? reason, CancellationToken cancellationToken = default) => Task.FromResult<NotificationQueueRecord?>(null);
        public Task<NotificationLogListResult> GetLogsAsync(NotificationLogListCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new NotificationLogListResult());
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
        public Task<InAppNotificationRecord?> CreateInAppNotificationAsync(InAppNotificationCreateCommand command, CancellationToken cancellationToken = default) => Task.FromResult<InAppNotificationRecord?>(null);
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
            return Task.FromResult(Arrivals);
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
            return Task.FromResult(new DepartureListResult
            {
                HotelId = command.HotelId,
                DepartureDate = command.DepartureDate,
                Items = Departures,
                TotalCount = Departures.Count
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
        public BookingPaymentDueCommand? LastCommand { get; private set; }

        public Task<BookingPaymentDueResult> GetBookingsDueAsync(BookingPaymentDueCommand command, CancellationToken cancellationToken = default)
        {
            LastCommand = command;
            return Task.FromResult(new BookingPaymentDueResult
            {
                Items = DueBookings,
                TotalCount = DueBookings.Count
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
        public CapturingCommunicationRepository(IReadOnlyList<Hotel> hotels)
        {
            Hotels = hotels.AsQueryable();
            NotificationTemplates = Array.Empty<NotificationTemplate>().AsQueryable();
        }

        public IQueryable<NotificationTemplate> NotificationTemplates { get; }
        public IQueryable<Hotel> Hotels { get; }

        public void AddNotificationTemplate(NotificationTemplate template) => throw new NotSupportedException();
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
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
        public List<MaintenanceRequestListCommand> Commands { get; } = [];

        public Task<MaintenanceRequestListResult> GetRequestsAsync(MaintenanceRequestListCommand command, CancellationToken cancellationToken = default)
        {
            Commands.Add(command);
            var rows = Requests
                .Where(request => request.HotelId == command.HotelId)
                .Where(request => command.RequestStatus is null || request.RequestStatus.Equals(command.RequestStatus, StringComparison.OrdinalIgnoreCase))
                .ToList();
            return Task.FromResult(new MaintenanceRequestListResult
            {
                HotelId = command.HotelId,
                Items = rows,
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
