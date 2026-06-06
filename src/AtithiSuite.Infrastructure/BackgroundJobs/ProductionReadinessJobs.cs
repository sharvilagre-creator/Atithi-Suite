using System.Globalization;
using System.Text;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public interface IProductionReadinessBackgroundJob
{
    string JobName { get; }
    Task ExecuteAsync(CancellationToken cancellationToken = default);
}

public sealed class BookingHoldExpiryJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IPaymentGatewayApplicationService _paymentGatewayService;
    private readonly ILogger<BookingHoldExpiryJob> _logger;

    public BookingHoldExpiryJob(
        IBackgroundJobRepository backgroundJobs,
        IPaymentGatewayApplicationService paymentGatewayService,
        ILogger<BookingHoldExpiryJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _paymentGatewayService = paymentGatewayService;
        _logger = logger;
    }

    public string JobName => nameof(BookingHoldExpiryJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var expired = await _paymentGatewayService.ExpireHoldsAsync(DateTime.UtcNow, Guid.Empty, cancellationToken);
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Expired {expired} unpaid booking payment holds.", cancellationToken);
            _logger.LogInformation("Booking hold expiry job expired {ExpiredCount} unpaid holds", expired);
        }
        catch (Exception ex)
        {
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Unhealthy", ex.Message, cancellationToken);
            _logger.LogError(ex, "Booking hold expiry job failed");
            throw;
        }
    }
}

public sealed class NotificationDispatchJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly INotificationRepository _repository;
    private readonly IEnumerable<INotificationProvider> _providers;
    private readonly IOptions<NotificationWorkerOptions> _options;
    private readonly ILogger<NotificationDispatchJob> _logger;

    public NotificationDispatchJob(
        IBackgroundJobRepository backgroundJobs,
        INotificationRepository repository,
        IEnumerable<INotificationProvider> providers,
        IOptions<NotificationWorkerOptions> options,
        ILogger<NotificationDispatchJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _repository = repository;
        _providers = providers;
        _options = options;
        _logger = logger;
    }

    public string JobName => nameof(NotificationDispatchJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", "Notification dispatch job started a poll.", cancellationToken);

        var dueRows = await _repository.ClaimDueQueueAsync(new NotificationClaimDueCommand
        {
            BatchSize = Math.Clamp(options.BatchSize, 1, 100),
            ProcessingTimeoutMinutes = Math.Clamp(options.ProcessingTimeoutMinutes, 1, 120),
            NowUtc = DateTime.UtcNow
        }, cancellationToken);
        var providers = _providers.ToList();

        foreach (var row in dueRows)
        {
            var provider = providers.FirstOrDefault(item => item.Channel.Equals(row.Channel, StringComparison.OrdinalIgnoreCase));
            if (provider is null)
            {
                await _repository.MarkFailedAsync(new NotificationMarkFailedCommand
                {
                    QueueId = row.Id,
                    ProviderName = "Unsupported",
                    ErrorMessage = $"No provider is registered for channel {row.Channel}.",
                    RetryDelayMinutes = 60
                }, cancellationToken);
                continue;
            }

            try
            {
                var result = await provider.SendAsync(new NotificationProviderMessage
                {
                    QueueId = row.Id,
                    HotelId = row.HotelId,
                    Channel = row.Channel,
                    RecipientAddress = row.RecipientAddress,
                    RecipientName = row.RecipientName,
                    Subject = row.Subject,
                    Body = row.Body
                }, cancellationToken);

                if (result.Success)
                {
                    await _repository.MarkSentAsync(new NotificationMarkSentCommand
                    {
                        QueueId = row.Id,
                        ProviderName = result.ProviderName,
                        ProviderMessageId = result.ProviderMessageId,
                        SentOnUtc = DateTime.UtcNow
                    }, cancellationToken);
                }
                else
                {
                    await _repository.MarkFailedAsync(new NotificationMarkFailedCommand
                    {
                        QueueId = row.Id,
                        ProviderName = result.ProviderName,
                        ErrorMessage = result.ErrorMessage ?? "Provider rejected the notification.",
                        RetryDelayMinutes = RetryDelayMinutes(row.AttemptCount)
                    }, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Notification queue item {QueueId} failed during dispatch", row.Id);
                await _repository.MarkFailedAsync(new NotificationMarkFailedCommand
                {
                    QueueId = row.Id,
                    ProviderName = provider.ProviderName,
                    ErrorMessage = ex.Message,
                    RetryDelayMinutes = RetryDelayMinutes(row.AttemptCount)
                }, cancellationToken);
            }
        }

        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Notification dispatch job completed a poll with {dueRows.Count} item(s).", cancellationToken);
    }

    private static int RetryDelayMinutes(int attemptCount) =>
        attemptCount switch
        {
            <= 0 => 5,
            1 => 15,
            _ => 60
        };
}

public sealed class NotificationRetryJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly INotificationRepository _repository;
    private readonly IOptions<NotificationWorkerOptions> _options;
    private readonly ILogger<NotificationRetryJob> _logger;

    public NotificationRetryJob(
        IBackgroundJobRepository backgroundJobs,
        INotificationRepository repository,
        IOptions<NotificationWorkerOptions> options,
        ILogger<NotificationRetryJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _repository = repository;
        _options = options;
        _logger = logger;
    }

    public string JobName => nameof(NotificationRetryJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _repository.RetryFailedDueAsync(new NotificationRetryFailedDueCommand
        {
            BatchSize = Math.Clamp(_options.Value.BatchSize, 1, 100),
            NowUtc = DateTime.UtcNow
        }, cancellationToken);

        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Queued {rows.Count} failed notification(s) for retry.", cancellationToken);
        _logger.LogInformation("Notification retry job requeued {RetryCount} failed notification(s)", rows.Count);
    }
}

public sealed class CheckInReminderJob : IProductionReadinessBackgroundJob
{
    private const int SchedulePageSize = 100;

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly INotificationRepository _notifications;
    private readonly ICheckInRepository _checkIns;
    private readonly ILogger<CheckInReminderJob> _logger;

    public CheckInReminderJob(
        IBackgroundJobRepository backgroundJobs,
        INotificationRepository notifications,
        ICheckInRepository checkIns,
        ILogger<CheckInReminderJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _notifications = notifications;
        _checkIns = checkIns;
        _logger = logger;
    }

    public string JobName => nameof(CheckInReminderJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var queued = 0;
        var skipped = 0;
        var schedules = await LoadSchedulesAsync(cancellationToken);

        foreach (var schedule in schedules)
        {
            var targetDate = TargetCheckInDate(schedule, nowUtc);
            var arrivals = await _checkIns.GetArrivalsAsync(new CheckInQuery
            {
                HotelId = schedule.HotelId,
                Date = targetDate
            }, cancellationToken);

            foreach (var arrival in arrivals.Where(IsReminderCandidate))
            {
                var recipientAddress = RecipientAddress(schedule.Channel, arrival);
                if (string.IsNullOrWhiteSpace(recipientAddress))
                {
                    await CreateSkippedLogAsync(schedule, arrival, "Recipient address is missing.", cancellationToken);
                    skipped++;
                    continue;
                }

                await _notifications.EnqueueAsync(new NotificationEnqueueCommand
                {
                    HotelId = arrival.HotelId,
                    EventCode = schedule.EventCode,
                    Channel = schedule.Channel,
                    RecipientType = schedule.RecipientType,
                    RecipientName = GuestName(arrival),
                    RecipientAddress = recipientAddress,
                    Subject = $"Check-in reminder - {arrival.BookingNumber}",
                    Body = BuildBody(arrival),
                    RelatedEntityType = "Booking",
                    RelatedEntityId = arrival.BookingId,
                    Priority = "Normal",
                    ScheduledOnUtc = nowUtc,
                    IdempotencyKey = BuildIdempotencyKey(schedule, arrival, targetDate)
                }, cancellationToken);
                queued++;
            }
        }

        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Queued {queued} check-in reminder(s); skipped {skipped}.", cancellationToken);
        _logger.LogInformation("Check-in reminder job queued {QueuedCount} reminder(s) and skipped {SkippedCount}", queued, skipped);
    }

    private async Task<IReadOnlyList<NotificationReminderScheduleRecord>> LoadSchedulesAsync(CancellationToken cancellationToken)
    {
        var schedules = new List<NotificationReminderScheduleRecord>();
        var page = 1;
        NotificationReminderScheduleListResult result;
        do
        {
            result = await _notifications.GetReminderSchedulesAsync(new NotificationReminderScheduleListCommand
            {
                Page = page,
                PageSize = SchedulePageSize,
                Status = "Active"
            }, cancellationToken);

            schedules.AddRange(result.Items.Where(IsCheckInSchedule));
            page++;
        }
        while (result.Items.Count == SchedulePageSize && schedules.Count < result.TotalCount);

        return schedules;
    }

    private static bool IsCheckInSchedule(NotificationReminderScheduleRecord schedule) =>
        schedule.IsEnabled &&
        schedule.Status.Equals("Active", StringComparison.OrdinalIgnoreCase) &&
        (schedule.TriggerType.Equals("BeforeCheckIn", StringComparison.OrdinalIgnoreCase) ||
         schedule.TriggerType.Equals("OnCheckInDate", StringComparison.OrdinalIgnoreCase));

    private static DateOnly TargetCheckInDate(NotificationReminderScheduleRecord schedule, DateTime nowUtc)
    {
        if (schedule.TriggerType.Equals("OnCheckInDate", StringComparison.OrdinalIgnoreCase))
        {
            return DateOnly.FromDateTime(nowUtc.Date);
        }

        var offsetMinutes = Math.Max(0, schedule.OffsetMinutes);
        return DateOnly.FromDateTime(nowUtc.AddMinutes(offsetMinutes).Date);
    }

    private static bool IsReminderCandidate(CheckInArrivalResult arrival) =>
        !arrival.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase) &&
        !arrival.BookingStatus.Equals("CheckedOut", StringComparison.OrdinalIgnoreCase) &&
        !arrival.BookingStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) &&
        !arrival.BookingStatus.Equals("NoShow", StringComparison.OrdinalIgnoreCase);

    private static string? RecipientAddress(string channel, CheckInArrivalResult arrival)
    {
        if (channel.Equals("SMS", StringComparison.OrdinalIgnoreCase) ||
            channel.Equals("WhatsApp", StringComparison.OrdinalIgnoreCase))
        {
            return FirstNonEmpty(arrival.PrimaryGuestMobile, arrival.CustomerMobile);
        }

        return null;
    }

    private async Task CreateSkippedLogAsync(
        NotificationReminderScheduleRecord schedule,
        CheckInArrivalResult arrival,
        string reason,
        CancellationToken cancellationToken)
    {
        await _notifications.CreateLogAsync(new NotificationCreateLogCommand
        {
            HotelId = arrival.HotelId,
            EventCode = schedule.EventCode,
            Channel = schedule.Channel,
            RecipientType = schedule.RecipientType,
            RecipientName = GuestName(arrival),
            RecipientAddress = string.Empty,
            Subject = $"Check-in reminder - {arrival.BookingNumber}",
            Body = BuildBody(arrival),
            RelatedEntityType = "Booking",
            RelatedEntityId = arrival.BookingId,
            DeliveryStatus = "Skipped",
            ErrorMessage = reason,
            CreatedOnUtc = DateTime.UtcNow
        }, cancellationToken);
    }

    private static string BuildBody(CheckInArrivalResult arrival)
    {
        var guestName = GuestName(arrival);
        return $"Dear {guestName}, this is a reminder for booking {arrival.BookingNumber}. Check-in at {arrival.HotelName} is scheduled for {arrival.CheckInDate:dd-MMM-yyyy}.";
    }

    private static string GuestName(CheckInArrivalResult arrival) =>
        FirstNonEmpty(arrival.PrimaryGuestName, arrival.CustomerName) ?? "Guest";

    private static string BuildIdempotencyKey(
        NotificationReminderScheduleRecord schedule,
        CheckInArrivalResult arrival,
        DateOnly targetDate) =>
        $"{nameof(CheckInReminderJob)}:{schedule.Id:N}:{arrival.BookingId:N}:{targetDate:yyyyMMdd}:{schedule.Channel}".ToLowerInvariant();

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();
}

public sealed class CheckoutReminderJob : IProductionReadinessBackgroundJob
{
    private const int SchedulePageSize = 100;
    private const int DeparturePageSize = 200;

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly INotificationRepository _notifications;
    private readonly ICheckoutRepository _checkouts;
    private readonly ILogger<CheckoutReminderJob> _logger;

    public CheckoutReminderJob(
        IBackgroundJobRepository backgroundJobs,
        INotificationRepository notifications,
        ICheckoutRepository checkouts,
        ILogger<CheckoutReminderJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _notifications = notifications;
        _checkouts = checkouts;
        _logger = logger;
    }

    public string JobName => nameof(CheckoutReminderJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var queued = 0;
        var skipped = 0;
        var schedules = await LoadSchedulesAsync(cancellationToken);

        foreach (var schedule in schedules)
        {
            var targetDate = TargetCheckoutDate(schedule, nowUtc);
            var departures = await LoadDeparturesAsync(schedule, targetDate, cancellationToken);

            foreach (var departure in departures.Where(item => item.CheckoutDate == targetDate))
            {
                var recipientAddress = RecipientAddress(schedule.Channel, departure);
                if (string.IsNullOrWhiteSpace(recipientAddress))
                {
                    await CreateSkippedLogAsync(schedule, departure, "Recipient address is missing.", cancellationToken);
                    skipped++;
                    continue;
                }

                await _notifications.EnqueueAsync(new NotificationEnqueueCommand
                {
                    HotelId = schedule.HotelId,
                    EventCode = schedule.EventCode,
                    Channel = schedule.Channel,
                    RecipientType = schedule.RecipientType,
                    RecipientName = GuestName(departure),
                    RecipientAddress = recipientAddress,
                    Subject = $"Checkout reminder - {departure.BookingNumber}",
                    Body = BuildBody(departure),
                    RelatedEntityType = "Booking",
                    RelatedEntityId = departure.BookingId,
                    Priority = "Normal",
                    ScheduledOnUtc = nowUtc,
                    IdempotencyKey = BuildIdempotencyKey(schedule, departure, targetDate)
                }, cancellationToken);
                queued++;
            }
        }

        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Queued {queued} checkout reminder(s); skipped {skipped}.", cancellationToken);
        _logger.LogInformation("Checkout reminder job queued {QueuedCount} reminder(s) and skipped {SkippedCount}", queued, skipped);
    }

    private async Task<IReadOnlyList<NotificationReminderScheduleRecord>> LoadSchedulesAsync(CancellationToken cancellationToken)
    {
        var schedules = new List<NotificationReminderScheduleRecord>();
        var page = 1;
        NotificationReminderScheduleListResult result;
        do
        {
            result = await _notifications.GetReminderSchedulesAsync(new NotificationReminderScheduleListCommand
            {
                Page = page,
                PageSize = SchedulePageSize,
                Status = "Active"
            }, cancellationToken);

            schedules.AddRange(result.Items.Where(IsCheckoutSchedule));
            page++;
        }
        while (result.Items.Count == SchedulePageSize && schedules.Count < result.TotalCount);

        return schedules;
    }

    private async Task<IReadOnlyList<DepartureListItemResult>> LoadDeparturesAsync(
        NotificationReminderScheduleRecord schedule,
        DateOnly targetDate,
        CancellationToken cancellationToken)
    {
        var rows = new List<DepartureListItemResult>();
        var page = 1;
        DepartureListResult result;
        do
        {
            result = await _checkouts.GetDeparturesAsync(new DepartureListCommand
            {
                HotelId = schedule.HotelId,
                DepartureDate = targetDate,
                BookingStatus = "CheckedIn",
                PageNumber = page,
                PageSize = DeparturePageSize
            }, cancellationToken);

            rows.AddRange(result.Items);
            page++;
        }
        while (result.Items.Count == DeparturePageSize && rows.Count < result.TotalCount);

        return rows;
    }

    private static bool IsCheckoutSchedule(NotificationReminderScheduleRecord schedule) =>
        schedule.IsEnabled &&
        schedule.Status.Equals("Active", StringComparison.OrdinalIgnoreCase) &&
        (schedule.TriggerType.Equals("BeforeCheckout", StringComparison.OrdinalIgnoreCase) ||
         schedule.TriggerType.Equals("OnCheckoutDate", StringComparison.OrdinalIgnoreCase));

    private static DateOnly TargetCheckoutDate(NotificationReminderScheduleRecord schedule, DateTime nowUtc)
    {
        if (schedule.TriggerType.Equals("OnCheckoutDate", StringComparison.OrdinalIgnoreCase))
        {
            return DateOnly.FromDateTime(nowUtc.Date);
        }

        var offsetMinutes = Math.Max(0, schedule.OffsetMinutes);
        return DateOnly.FromDateTime(nowUtc.AddMinutes(offsetMinutes).Date);
    }

    private static string? RecipientAddress(string channel, DepartureListItemResult departure)
    {
        if (channel.Equals("SMS", StringComparison.OrdinalIgnoreCase) ||
            channel.Equals("WhatsApp", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(departure.MobileNumber) ? null : departure.MobileNumber.Trim();
        }

        return null;
    }

    private async Task CreateSkippedLogAsync(
        NotificationReminderScheduleRecord schedule,
        DepartureListItemResult departure,
        string reason,
        CancellationToken cancellationToken)
    {
        await _notifications.CreateLogAsync(new NotificationCreateLogCommand
        {
            HotelId = schedule.HotelId,
            EventCode = schedule.EventCode,
            Channel = schedule.Channel,
            RecipientType = schedule.RecipientType,
            RecipientName = GuestName(departure),
            RecipientAddress = string.Empty,
            Subject = $"Checkout reminder - {departure.BookingNumber}",
            Body = BuildBody(departure),
            RelatedEntityType = "Booking",
            RelatedEntityId = departure.BookingId,
            DeliveryStatus = "Skipped",
            ErrorMessage = reason,
            CreatedOnUtc = DateTime.UtcNow
        }, cancellationToken);
    }

    private static string BuildBody(DepartureListItemResult departure)
    {
        var guestName = GuestName(departure);
        return $"Dear {guestName}, this is a reminder for booking {departure.BookingNumber}. Checkout is scheduled for {departure.CheckoutDate:dd-MMM-yyyy}.";
    }

    private static string GuestName(DepartureListItemResult departure) =>
        string.IsNullOrWhiteSpace(departure.GuestName) ? "Guest" : departure.GuestName.Trim();

    private static string BuildIdempotencyKey(
        NotificationReminderScheduleRecord schedule,
        DepartureListItemResult departure,
        DateOnly targetDate) =>
        $"{nameof(CheckoutReminderJob)}:{schedule.Id:N}:{departure.BookingId:N}:{targetDate:yyyyMMdd}:{schedule.Channel}".ToLowerInvariant();
}

public sealed class PaymentReminderJob : IProductionReadinessBackgroundJob
{
    private const int SchedulePageSize = 100;
    private const int PaymentPageSize = 100;

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly INotificationRepository _notifications;
    private readonly IBookingPaymentRepository _payments;
    private readonly ILogger<PaymentReminderJob> _logger;

    public PaymentReminderJob(
        IBackgroundJobRepository backgroundJobs,
        INotificationRepository notifications,
        IBookingPaymentRepository payments,
        ILogger<PaymentReminderJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _notifications = notifications;
        _payments = payments;
        _logger = logger;
    }

    public string JobName => nameof(PaymentReminderJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var queued = 0;
        var skipped = 0;
        var schedules = await LoadSchedulesAsync(cancellationToken);

        foreach (var schedule in schedules)
        {
            var targetDate = TargetCheckInDate(schedule, nowUtc);
            var dueBookings = await LoadDueBookingsAsync(schedule, targetDate, cancellationToken);

            foreach (var booking in dueBookings)
            {
                var recipientAddress = RecipientAddress(schedule.Channel, booking);
                if (string.IsNullOrWhiteSpace(recipientAddress))
                {
                    await CreateSkippedLogAsync(schedule, booking, "Recipient address is missing.", cancellationToken);
                    skipped++;
                    continue;
                }

                await _notifications.EnqueueAsync(new NotificationEnqueueCommand
                {
                    HotelId = schedule.HotelId,
                    EventCode = schedule.EventCode,
                    Channel = schedule.Channel,
                    RecipientType = schedule.RecipientType,
                    RecipientName = GuestName(booking),
                    RecipientAddress = recipientAddress,
                    Subject = $"Payment reminder - {booking.BookingNumber}",
                    Body = BuildBody(booking),
                    RelatedEntityType = "Booking",
                    RelatedEntityId = booking.BookingId,
                    Priority = booking.CheckInDate <= DateOnly.FromDateTime(nowUtc.Date) ? "High" : "Normal",
                    ScheduledOnUtc = nowUtc,
                    IdempotencyKey = BuildIdempotencyKey(schedule, booking, targetDate)
                }, cancellationToken);
                queued++;
            }
        }

        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Queued {queued} payment reminder(s); skipped {skipped}.", cancellationToken);
        _logger.LogInformation("Payment reminder job queued {QueuedCount} reminder(s) and skipped {SkippedCount}", queued, skipped);
    }

    private async Task<IReadOnlyList<NotificationReminderScheduleRecord>> LoadSchedulesAsync(CancellationToken cancellationToken)
    {
        var schedules = new List<NotificationReminderScheduleRecord>();
        var page = 1;
        NotificationReminderScheduleListResult result;
        do
        {
            result = await _notifications.GetReminderSchedulesAsync(new NotificationReminderScheduleListCommand
            {
                Page = page,
                PageSize = SchedulePageSize,
                Status = "Active"
            }, cancellationToken);

            schedules.AddRange(result.Items.Where(IsPaymentSchedule));
            page++;
        }
        while (result.Items.Count == SchedulePageSize && schedules.Count < result.TotalCount);

        return schedules;
    }

    private async Task<IReadOnlyList<BookingPaymentDueRecord>> LoadDueBookingsAsync(
        NotificationReminderScheduleRecord schedule,
        DateOnly targetDate,
        CancellationToken cancellationToken)
    {
        var rows = new List<BookingPaymentDueRecord>();
        var page = 1;
        BookingPaymentDueResult result;
        do
        {
            result = await _payments.GetBookingsDueAsync(new BookingPaymentDueCommand
            {
                HotelId = schedule.HotelId,
                CheckInFrom = targetDate,
                CheckInTo = targetDate,
                Page = page,
                PageSize = PaymentPageSize
            }, cancellationToken);

            rows.AddRange(result.Items);
            page++;
        }
        while (result.Items.Count == PaymentPageSize && rows.Count < result.TotalCount);

        return rows;
    }

    private static bool IsPaymentSchedule(NotificationReminderScheduleRecord schedule) =>
        schedule.IsEnabled &&
        schedule.Status.Equals("Active", StringComparison.OrdinalIgnoreCase) &&
        (ContainsPayment(schedule.ReminderCode) || ContainsPayment(schedule.EventCode)) &&
        (schedule.TriggerType.Equals("BeforeCheckIn", StringComparison.OrdinalIgnoreCase) ||
         schedule.TriggerType.Equals("OnCheckInDate", StringComparison.OrdinalIgnoreCase) ||
         schedule.TriggerType.Equals("DailyTime", StringComparison.OrdinalIgnoreCase));

    private static bool ContainsPayment(string value) =>
        value.Contains("PAYMENT", StringComparison.OrdinalIgnoreCase);

    private static DateOnly TargetCheckInDate(NotificationReminderScheduleRecord schedule, DateTime nowUtc)
    {
        if (schedule.TriggerType.Equals("OnCheckInDate", StringComparison.OrdinalIgnoreCase) ||
            schedule.TriggerType.Equals("DailyTime", StringComparison.OrdinalIgnoreCase))
        {
            return DateOnly.FromDateTime(nowUtc.Date);
        }

        var offsetMinutes = Math.Max(0, schedule.OffsetMinutes);
        return DateOnly.FromDateTime(nowUtc.AddMinutes(offsetMinutes).Date);
    }

    private static string? RecipientAddress(string channel, BookingPaymentDueRecord booking)
    {
        if (channel.Equals("SMS", StringComparison.OrdinalIgnoreCase) ||
            channel.Equals("WhatsApp", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(booking.MobileNumber) ? null : booking.MobileNumber.Trim();
        }

        return null;
    }

    private async Task CreateSkippedLogAsync(
        NotificationReminderScheduleRecord schedule,
        BookingPaymentDueRecord booking,
        string reason,
        CancellationToken cancellationToken)
    {
        await _notifications.CreateLogAsync(new NotificationCreateLogCommand
        {
            HotelId = schedule.HotelId,
            EventCode = schedule.EventCode,
            Channel = schedule.Channel,
            RecipientType = schedule.RecipientType,
            RecipientName = GuestName(booking),
            RecipientAddress = string.Empty,
            Subject = $"Payment reminder - {booking.BookingNumber}",
            Body = BuildBody(booking),
            RelatedEntityType = "Booking",
            RelatedEntityId = booking.BookingId,
            DeliveryStatus = "Skipped",
            ErrorMessage = reason,
            CreatedOnUtc = DateTime.UtcNow
        }, cancellationToken);
    }

    private static string BuildBody(BookingPaymentDueRecord booking)
    {
        var guestName = GuestName(booking);
        return $"Dear {guestName}, payment of {booking.BalanceAmount:0.00} is pending for booking {booking.BookingNumber}. Check-in is scheduled for {booking.CheckInDate:dd-MMM-yyyy}.";
    }

    private static string GuestName(BookingPaymentDueRecord booking) =>
        string.IsNullOrWhiteSpace(booking.GuestName) ? "Guest" : booking.GuestName.Trim();

    private static string BuildIdempotencyKey(
        NotificationReminderScheduleRecord schedule,
        BookingPaymentDueRecord booking,
        DateOnly targetDate) =>
        $"{nameof(PaymentReminderJob)}:{schedule.Id:N}:{booking.BookingId:N}:{targetDate:yyyyMMdd}:{schedule.Channel}".ToLowerInvariant();
}

public sealed class DailyManagerSummaryJob : IProductionReadinessBackgroundJob
{
    private const string EventCode = "DAILY_MANAGER_SUMMARY";

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly INotificationRepository _notifications;
    private readonly IReportsDashboardRepository _reports;
    private readonly ILogger<DailyManagerSummaryJob> _logger;

    public DailyManagerSummaryJob(
        IBackgroundJobRepository backgroundJobs,
        INotificationRepository notifications,
        IReportsDashboardRepository reports,
        ILogger<DailyManagerSummaryJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _notifications = notifications;
        _reports = reports;
        _logger = logger;
    }

    public string JobName => nameof(DailyManagerSummaryJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var localNow = GetLocalNow(nowUtc);
        var schedules = (await _notifications.GetManagerSummarySchedulesAsync(null, cancellationToken))
            .Items
            .Where(IsActiveSchedule)
            .Where(schedule => schedule.SendTimeLocal <= TimeOnly.FromDateTime(localNow))
            .ToList();

        var queued = 0;
        var skipped = 0;
        foreach (var schedule in schedules)
        {
            var period = GetPeriod(schedule.SummaryPeriod, DateOnly.FromDateTime(localNow.Date));
            var summary = await BuildSummaryAsync(schedule, period, cancellationToken);
            var recipientAddress = RecipientAddress(schedule);
            if (string.IsNullOrWhiteSpace(recipientAddress))
            {
                await CreateSkippedLogAsync(schedule, summary, "Recipient address is missing.", cancellationToken);
                skipped++;
                continue;
            }

            await _notifications.EnqueueAsync(new NotificationEnqueueCommand
            {
                HotelId = schedule.HotelId,
                EventCode = EventCode,
                Channel = schedule.Channel,
                RecipientType = "Manager",
                RecipientName = schedule.ScheduleName,
                RecipientAddress = recipientAddress,
                Subject = summary.Subject,
                Body = summary.Body,
                RelatedEntityType = "ManagerSummarySchedule",
                RelatedEntityId = schedule.Id,
                Priority = "Normal",
                ScheduledOnUtc = nowUtc,
                IdempotencyKey = BuildIdempotencyKey(schedule, period)
            }, cancellationToken);
            queued++;
        }

        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Queued {queued} manager summary notification(s); skipped {skipped}.", cancellationToken);
        _logger.LogInformation("Daily manager summary job queued {QueuedCount} notification(s) and skipped {SkippedCount}", queued, skipped);
    }

    private async Task<ManagerSummaryMessage> BuildSummaryAsync(
        ManagerSummaryScheduleRecord schedule,
        ManagerSummaryPeriod period,
        CancellationToken cancellationToken)
    {
        var management = await _reports.GetManagementDashboardAsync(new DashboardDateRangeCommand
        {
            HotelId = schedule.HotelId,
            FromDate = period.FromDate,
            ToDate = period.ToDate
        }, cancellationToken);
        var revenue = await _reports.GetRevenueDashboardAsync(new DashboardDateRangeCommand
        {
            HotelId = schedule.HotelId,
            FromDate = period.FromDate,
            ToDate = period.ToDate,
            GroupBy = "day"
        }, cancellationToken);
        var frontDesk = await _reports.GetFrontDeskDashboardAsync(new FrontDeskDashboardCommand
        {
            HotelId = schedule.HotelId,
            BusinessDate = period.ToDate
        }, cancellationToken);
        var housekeeping = await _reports.GetHousekeepingSummaryAsync(new FrontDeskDashboardCommand
        {
            HotelId = schedule.HotelId,
            BusinessDate = period.ToDate
        }, cancellationToken);
        var maintenance = await _reports.GetMaintenanceSummaryAsync(new FrontDeskDashboardCommand
        {
            HotelId = schedule.HotelId,
            BusinessDate = period.ToDate
        }, cancellationToken);

        var subject = $"Daily manager summary - {period.Label}";
        var body = new StringBuilder()
            .AppendLine(subject)
            .AppendLine($"Period: {FormatDate(period.FromDate)} to {FormatDate(period.ToDate)}")
            .AppendLine($"Bookings: total {management.Summary.TotalBookings}, confirmed {management.Summary.ConfirmedBookings}, checked-in {management.Summary.CheckedInBookings}, checked-out {management.Summary.CheckedOutBookings}, cancelled {management.Summary.CancelledBookings}, no-show {management.Summary.NoShowBookings}.")
            .AppendLine($"Occupancy: {FormatPercent(management.Summary.OccupancyPercentage)}; ADR {FormatAmount(management.Summary.AverageDailyRate)}; RevPAR {FormatAmount(management.Summary.RevenuePerAvailableRoom)}.")
            .AppendLine($"Revenue: total {FormatAmount(management.Summary.TotalRevenue)}, paid {FormatAmount(management.Summary.PaidAmount)}, balance {FormatAmount(management.Summary.BalanceAmount)}, collections {FormatAmount(revenue.Summary.PaymentCollection)}, refunds {FormatAmount(revenue.Summary.RefundAmount)}.")
            .AppendLine($"Front desk: arrivals {frontDesk.Summary.Arrivals}, departures {frontDesk.Summary.Departures}, in-house {frontDesk.Summary.InHouseGuests}, pending check-ins {frontDesk.Summary.PendingCheckIns}, pending checkouts {frontDesk.Summary.PendingCheckouts}, balance-due bookings {frontDesk.Summary.BalanceDueBookings}.")
            .AppendLine($"Housekeeping: dirty rooms {housekeeping.DirtyRooms}, pending tasks {housekeeping.PendingTasks}, assigned tasks {housekeeping.AssignedTasks}, failed inspections {housekeeping.FailedInspections}.")
            .AppendLine($"Maintenance: open {maintenance.OpenRequests}, assigned {maintenance.AssignedRequests}, in-progress {maintenance.InProgressRequests}, urgent {maintenance.UrgentRequests}, out-of-service rooms {maintenance.OutOfServiceRooms}, out-of-order rooms {maintenance.OutOfOrderRooms}.")
            .ToString();

        return new ManagerSummaryMessage(subject, body);
    }

    private async Task CreateSkippedLogAsync(
        ManagerSummaryScheduleRecord schedule,
        ManagerSummaryMessage summary,
        string reason,
        CancellationToken cancellationToken)
    {
        await _notifications.CreateLogAsync(new NotificationCreateLogCommand
        {
            HotelId = schedule.HotelId,
            EventCode = EventCode,
            Channel = schedule.Channel,
            RecipientType = "Manager",
            RecipientName = schedule.ScheduleName,
            RecipientAddress = string.Empty,
            Subject = summary.Subject,
            Body = summary.Body,
            RelatedEntityType = "ManagerSummarySchedule",
            RelatedEntityId = schedule.Id,
            DeliveryStatus = "Skipped",
            ErrorMessage = reason,
            CreatedOnUtc = DateTime.UtcNow
        }, cancellationToken);
    }

    private static bool IsActiveSchedule(ManagerSummaryScheduleRecord schedule) =>
        schedule.IsEnabled && schedule.Status.Equals("Active", StringComparison.OrdinalIgnoreCase);

    private static string? RecipientAddress(ManagerSummaryScheduleRecord schedule)
    {
        if (schedule.Channel.Equals("Email", StringComparison.OrdinalIgnoreCase))
        {
            return TrimToNull(schedule.RecipientEmail);
        }

        if (schedule.Channel.Equals("SMS", StringComparison.OrdinalIgnoreCase) ||
            schedule.Channel.Equals("WhatsApp", StringComparison.OrdinalIgnoreCase))
        {
            return TrimToNull(schedule.RecipientMobile);
        }

        if (schedule.Channel.Equals("Push", StringComparison.OrdinalIgnoreCase) ||
            schedule.Channel.Equals("InApp", StringComparison.OrdinalIgnoreCase))
        {
            return schedule.RecipientUserId?.ToString("D");
        }

        return TrimToNull(schedule.RecipientEmail) ?? TrimToNull(schedule.RecipientMobile);
    }

    private static ManagerSummaryPeriod GetPeriod(string summaryPeriod, DateOnly localDate) =>
        summaryPeriod.Equals("CurrentDay", StringComparison.OrdinalIgnoreCase)
            ? new ManagerSummaryPeriod(localDate, localDate, FormatDate(localDate))
            : summaryPeriod.Equals("CurrentMonth", StringComparison.OrdinalIgnoreCase)
                ? new ManagerSummaryPeriod(new DateOnly(localDate.Year, localDate.Month, 1), localDate, $"{localDate:MMM yyyy}")
                : new ManagerSummaryPeriod(localDate.AddDays(-1), localDate.AddDays(-1), FormatDate(localDate.AddDays(-1)));

    private static string BuildIdempotencyKey(ManagerSummaryScheduleRecord schedule, ManagerSummaryPeriod period) =>
        $"{nameof(DailyManagerSummaryJob)}:{schedule.Id:N}:{schedule.SummaryPeriod}:{period.FromDate:yyyyMMdd}:{period.ToDate:yyyyMMdd}:{schedule.Channel}".ToLowerInvariant();

    private static DateTime GetLocalNow(DateTime utcNow)
    {
        foreach (var candidate in new[] { "India Standard Time", "Asia/Kolkata", "UTC" })
        {
            try
            {
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById(candidate));
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return utcNow;
    }

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string FormatDate(DateOnly value) =>
        value.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture);

    private static string FormatPercent(decimal value) =>
        string.Create(CultureInfo.InvariantCulture, $"{value:0.##}%");

    private static string FormatAmount(decimal value) =>
        value.ToString("0.00", CultureInfo.InvariantCulture);

    private sealed record ManagerSummaryPeriod(DateOnly FromDate, DateOnly ToDate, string Label);
    private sealed record ManagerSummaryMessage(string Subject, string Body);
}

public sealed class HousekeepingOverdueTaskJob : IProductionReadinessBackgroundJob
{
    private const int PageSize = 200;

    private static readonly string[] OpenTaskStatuses =
    [
        "Pending",
        "Assigned",
        "InProgress",
        "InspectionPending",
        "FailedInspection"
    ];

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly ICommunicationRepository _communication;
    private readonly IHousekeepingRepository _housekeeping;
    private readonly ILogger<HousekeepingOverdueTaskJob> _logger;

    public HousekeepingOverdueTaskJob(
        IBackgroundJobRepository backgroundJobs,
        ICommunicationRepository communication,
        IHousekeepingRepository housekeeping,
        ILogger<HousekeepingOverdueTaskJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _communication = communication;
        _housekeeping = housekeeping;
        _logger = logger;
    }

    public string JobName => nameof(HousekeepingOverdueTaskJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var hotelIds = await LoadActiveHotelIdsAsync(cancellationToken);
        var overdueCount = 0;

        foreach (var hotelId in hotelIds)
        {
            foreach (var status in OpenTaskStatuses)
            {
                var page = 1;
                HousekeepingTaskListResult result;
                do
                {
                    result = await _housekeeping.GetTasksAsync(new HousekeepingTaskListCommand
                    {
                        HotelId = hotelId,
                        TaskStatus = status,
                        OverdueOnly = true,
                        PageNumber = page,
                        PageSize = PageSize
                    }, cancellationToken);

                    overdueCount += result.Items.Count;
                    page++;
                }
                while (result.Items.Count == PageSize && (page - 1) * PageSize < result.TotalCount);
            }
        }

        var statusText = overdueCount > 0 ? "Degraded" : "Healthy";
        await _backgroundJobs.UpdateHeartbeatAsync(JobName, statusText, $"Found {overdueCount} overdue housekeeping task(s) across {hotelIds.Count} hotel(s).", cancellationToken);
        _logger.LogInformation("Housekeeping overdue task job found {OverdueCount} overdue task(s) across {HotelCount} hotel(s)", overdueCount, hotelIds.Count);
    }

    private async Task<IReadOnlyList<Guid>> LoadActiveHotelIdsAsync(CancellationToken cancellationToken) =>
        (await _communication.ListHotelsAsync(null, canViewAll: true, cancellationToken))
            .Where(hotel => hotel.IsActive && hotel.Status == "Active")
            .Select(hotel => hotel.HotelId)
            .ToList();
}

public sealed class MaintenanceOverdueRequestJob : IProductionReadinessBackgroundJob
{
    private const int PageSize = 200;

    private static readonly string[] OpenRequestStatuses =
    [
        "Open",
        "Assigned",
        "InProgress",
        "Reopened"
    ];

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly ICommunicationRepository _communication;
    private readonly IMaintenanceRepository _maintenance;
    private readonly ILogger<MaintenanceOverdueRequestJob> _logger;

    public MaintenanceOverdueRequestJob(
        IBackgroundJobRepository backgroundJobs,
        ICommunicationRepository communication,
        IMaintenanceRepository maintenance,
        ILogger<MaintenanceOverdueRequestJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _communication = communication;
        _maintenance = maintenance;
        _logger = logger;
    }

    public string JobName => nameof(MaintenanceOverdueRequestJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var hotelIds = await LoadActiveHotelIdsAsync(cancellationToken);
        var overdueCount = 0;

        foreach (var hotelId in hotelIds)
        {
            foreach (var status in OpenRequestStatuses)
            {
                var page = 1;
                MaintenanceRequestListResult result;
                do
                {
                    result = await _maintenance.GetRequestsAsync(new MaintenanceRequestListCommand
                    {
                        HotelId = hotelId,
                        RequestStatus = status,
                        PageNumber = page,
                        PageSize = PageSize
                    }, cancellationToken);

                    overdueCount += result.Items.Count(item => item.ExpectedCompletionOnUtc.HasValue && item.ExpectedCompletionOnUtc.Value < nowUtc);
                    page++;
                }
                while (result.Items.Count == PageSize && (page - 1) * PageSize < result.TotalCount);
            }
        }

        var statusText = overdueCount > 0 ? "Degraded" : "Healthy";
        await _backgroundJobs.UpdateHeartbeatAsync(JobName, statusText, $"Found {overdueCount} overdue maintenance request(s) across {hotelIds.Count} hotel(s).", cancellationToken);
        _logger.LogInformation("Maintenance overdue request job found {OverdueCount} overdue request(s) across {HotelCount} hotel(s)", overdueCount, hotelIds.Count);
    }

    private async Task<IReadOnlyList<Guid>> LoadActiveHotelIdsAsync(CancellationToken cancellationToken) =>
        (await _communication.ListHotelsAsync(null, canViewAll: true, cancellationToken))
            .Where(hotel => hotel.IsActive && hotel.Status == "Active")
            .Select(hotel => hotel.HotelId)
            .ToList();
}

public sealed class ReportAggregationJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IReportsDashboardRepository _reports;
    private readonly ILogger<ReportAggregationJob> _logger;

    public ReportAggregationJob(
        IBackgroundJobRepository backgroundJobs,
        IReportsDashboardRepository reports,
        ILogger<ReportAggregationJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _reports = reports;
        _logger = logger;
    }

    public string JobName => nameof(ReportAggregationJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var businessDate = RoomBlockExpiryJob.GetBusinessDate("India Standard Time", DateTime.UtcNow).AddDays(-1);
        var result = await _reports.AggregateDailyHotelStatisticsAsync(new ReportAggregationCommand
        {
            BusinessDate = businessDate
        }, cancellationToken);

        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Aggregated daily hotel statistics for {result.BusinessDate:yyyy-MM-dd} across {result.AggregatedCount} hotel(s).", cancellationToken);
        _logger.LogInformation("Report aggregation job aggregated daily hotel statistics for {BusinessDate} across {HotelCount} hotel(s)", result.BusinessDate, result.AggregatedCount);
    }
}

public sealed class DatabaseCleanupJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IProductionReadinessRepository _repository;
    private readonly ILogger<DatabaseCleanupJob> _logger;

    public DatabaseCleanupJob(
        IBackgroundJobRepository backgroundJobs,
        IProductionReadinessRepository repository,
        ILogger<DatabaseCleanupJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _repository = repository;
        _logger = logger;
    }

    public string JobName => nameof(DatabaseCleanupJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var result = await _repository.RunDatabaseCleanupAsync(new DatabaseCleanupCommand
        {
            NowUtc = DateTime.UtcNow
        }, cancellationToken);

        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Deleted {result.TotalDeleted} expired operational record(s).", cancellationToken);
        _logger.LogInformation("Database cleanup job deleted {DeletedCount} expired operational record(s)", result.TotalDeleted);
    }
}

public static class ProductionReadinessJobRegistration
{
    public static IServiceCollection AddProductionReadinessBackgroundJobs(this IServiceCollection services)
    {
        services.AddScoped<IProductionReadinessBackgroundJob, BookingHoldExpiryJob>();
        services.AddScoped<RoomBlockExpiryJob>();
        services.AddScoped<IProductionReadinessBackgroundJob>(sp => sp.GetRequiredService<RoomBlockExpiryJob>());
        services.AddScoped<IProductionReadinessBackgroundJob, NotificationDispatchJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, NotificationRetryJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, CheckInReminderJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, CheckoutReminderJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, PaymentReminderJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, DailyManagerSummaryJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, HousekeepingOverdueTaskJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, MaintenanceOverdueRequestJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, ReportAggregationJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, DatabaseCleanupJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, OtaAriSyncWorker>();
        services.AddScoped<IProductionReadinessBackgroundJob, OtaAriRetryJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, OtaAriReconciliationJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, AgodaBookingPollJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, AgodaTokenRefreshJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, ExpediaReservationPullJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, GoMmtBookingPullJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, GoMmtPaymentStatusSyncJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, GoMmtSettlementSyncJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, GoMmtInvoiceUploadRetryJob>();
        services.AddScoped<IProductionReadinessBackgroundJob, GoMmtReconciliationJob>();
        services.AddScoped<IProductionReadinessBackgroundJob>(sp => sp.GetRequiredService<AccountingPostingWorker>());
        services.AddScoped<IProductionReadinessBackgroundJob>(sp => sp.GetRequiredService<CashierShiftOverdueJob>());
        return services;
    }
}
