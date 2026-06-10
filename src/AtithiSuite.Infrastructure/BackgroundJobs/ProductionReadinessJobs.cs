using System.Globalization;
using System.Text;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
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

public interface IProductionReadinessBackgroundJobWithRunContext : IProductionReadinessBackgroundJob
{
    Task ExecuteAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default);
}

public sealed class BookingHoldExpiryJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IPaymentGatewayApplicationService _paymentGatewayService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<BookingHoldExpiryJob> _logger;

    public BookingHoldExpiryJob(
        IBackgroundJobRepository backgroundJobs,
        IPaymentGatewayApplicationService paymentGatewayService,
        TimeProvider timeProvider,
        ILogger<BookingHoldExpiryJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _paymentGatewayService = paymentGatewayService;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public string JobName => nameof(BookingHoldExpiryJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var expired = await _paymentGatewayService.ExpireHoldsAsync(_timeProvider.GetUtcNow().UtcDateTime, Guid.Empty, cancellationToken);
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
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<NotificationDispatchJob> _logger;

    public NotificationDispatchJob(
        IBackgroundJobRepository backgroundJobs,
        INotificationRepository repository,
        IEnumerable<INotificationProvider> providers,
        IOptions<NotificationWorkerOptions> options,
        TimeProvider timeProvider,
        ILogger<NotificationDispatchJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _repository = repository;
        _providers = providers;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public string JobName => nameof(NotificationDispatchJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", "Notification dispatch job started a poll.", cancellationToken);

            var dispatchCount = await NotificationDispatchProcessor.DispatchDueAsync(
                _repository,
                _providers.ToList(),
                _options.Value,
                _timeProvider,
                _logger,
                cancellationToken);

            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Notification dispatch job completed a poll with {dispatchCount} item(s).", cancellationToken);
        }
        catch (Exception ex)
        {
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Unhealthy", ex.Message, cancellationToken);
            _logger.LogError(ex, "Notification dispatch job failed");
            throw;
        }
    }
}

public sealed class NotificationRetryJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly INotificationRepository _repository;
    private readonly IOptions<NotificationWorkerOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<NotificationRetryJob> _logger;

    public NotificationRetryJob(
        IBackgroundJobRepository backgroundJobs,
        INotificationRepository repository,
        IOptions<NotificationWorkerOptions> options,
        TimeProvider timeProvider,
        ILogger<NotificationRetryJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _repository = repository;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public string JobName => nameof(NotificationRetryJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var rows = await _repository.RetryFailedDueAsync(new NotificationRetryFailedDueCommand
            {
                BatchSize = Math.Clamp(_options.Value.BatchSize, 1, 100),
                NowUtc = _timeProvider.GetUtcNow().UtcDateTime
            }, cancellationToken);

            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Queued {rows.Count} failed notification(s) for retry.", cancellationToken);
            _logger.LogInformation("Notification retry job requeued {RetryCount} failed notification(s)", rows.Count);
        }
        catch (Exception ex)
        {
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Unhealthy", ex.Message, cancellationToken);
            _logger.LogError(ex, "Notification retry job failed");
            throw;
        }
    }
}

public sealed class OperationalReminderOptions
{
    public string OperationalTimeZoneId { get; set; } = "India Standard Time";
    public string DefaultCheckInTimeLocal { get; set; } = "02:00 PM";
    public string DefaultCheckoutTimeLocal { get; set; } = "11:00 AM";
    public int ReminderDueWindowMinutes { get; set; } = 15;
}

public sealed class CheckInReminderJob : IProductionReadinessBackgroundJob
{
    private const int SchedulePageSize = 100;
    private static readonly TimeOnly DefaultCheckInTime = new(14, 0);

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly INotificationRepository _notifications;
    private readonly ICheckInRepository _checkIns;
    private readonly IOptions<OperationalReminderOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CheckInReminderJob> _logger;

    public CheckInReminderJob(
        IBackgroundJobRepository backgroundJobs,
        INotificationRepository notifications,
        ICheckInRepository checkIns,
        IOptions<OperationalReminderOptions> options,
        TimeProvider timeProvider,
        ILogger<CheckInReminderJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _notifications = notifications;
        _checkIns = checkIns;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public string JobName => nameof(CheckInReminderJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var timeZone = ReminderTiming.ResolveTimeZone(options.OperationalTimeZoneId);
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc), timeZone);
        var dueWindowMinutes = ReminderTiming.NormalizeDueWindow(options.ReminderDueWindowMinutes);
        var defaultCheckInTime = ReminderTiming.ParseLocalTime(options.DefaultCheckInTimeLocal, DefaultCheckInTime);
        var queued = 0;
        var skipped = 0;
        var schedules = await LoadSchedulesAsync(cancellationToken);

        foreach (var schedule in schedules)
        {
            foreach (var targetDate in TargetCheckInDates(schedule, localNow, dueWindowMinutes))
            {
                var arrivals = await _checkIns.GetArrivalsAsync(new CheckInQuery
                {
                    HotelId = schedule.HotelId,
                    Date = targetDate,
                    Status = "Confirmed"
                }, cancellationToken);

                foreach (var arrival in arrivals.Where(arrival => IsReminderCandidate(arrival) && IsDueForSchedule(arrival, schedule, localNow, dueWindowMinutes, defaultCheckInTime)))
                {
                    var dueOnUtc = ToUtc(DueOnLocal(arrival, schedule, defaultCheckInTime), timeZone);
                    var recipientAddress = RecipientAddress(schedule.Channel, arrival);
                    if (string.IsNullOrWhiteSpace(recipientAddress))
                    {
                        if (await CreateSkippedLogAsync(schedule, arrival, "Recipient address is missing.", cancellationToken))
                        {
                            skipped++;
                        }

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
                        ScheduledOnUtc = dueOnUtc,
                        IdempotencyKey = BuildIdempotencyKey(schedule, arrival, arrival.CheckInDate)
                    }, cancellationToken);
                    queued++;
                }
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

    private static IReadOnlyList<DateOnly> TargetCheckInDates(NotificationReminderScheduleRecord schedule, DateTime localNow, int dueWindowMinutes)
    {
        var offsetMinutes = CheckInOffsetMinutes(schedule);
        var from = DateOnly.FromDateTime(localNow.AddMinutes(offsetMinutes - dueWindowMinutes));
        var to = DateOnly.FromDateTime(localNow.AddMinutes(offsetMinutes));
        var dates = new List<DateOnly>();
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            dates.Add(date);
        }

        return dates;
    }

    private static bool IsReminderCandidate(CheckInArrivalResult arrival) =>
        arrival.BookingStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase);

    private static bool IsDueForSchedule(
        CheckInArrivalResult arrival,
        NotificationReminderScheduleRecord schedule,
        DateTime localNow,
        int dueWindowMinutes,
        TimeOnly defaultCheckInTime)
    {
        var dueOnLocal = DueOnLocal(arrival, schedule, defaultCheckInTime);
        var windowStart = localNow.AddMinutes(-dueWindowMinutes);
        return dueOnLocal >= windowStart && dueOnLocal <= localNow;
    }

    private static DateTime DueOnLocal(CheckInArrivalResult arrival, NotificationReminderScheduleRecord schedule, TimeOnly defaultCheckInTime) =>
        arrival.CheckInDate
            .ToDateTime(ReminderTiming.ParseLocalTime(FirstNonEmpty(arrival.ExpectedArrivalTime, arrival.DefaultCheckInTimeLocal), defaultCheckInTime))
            .AddMinutes(-CheckInOffsetMinutes(schedule));

    private static int CheckInOffsetMinutes(NotificationReminderScheduleRecord schedule) =>
        schedule.TriggerType.Equals("BeforeCheckIn", StringComparison.OrdinalIgnoreCase) ? Math.Max(0, schedule.OffsetMinutes) : 0;

    private static string? RecipientAddress(string channel, CheckInArrivalResult arrival)
    {
        if (channel.Equals("Email", StringComparison.OrdinalIgnoreCase))
        {
            return FirstNonEmpty(arrival.PrimaryGuestEmail, arrival.CustomerEmail);
        }

        if (channel.Equals("SMS", StringComparison.OrdinalIgnoreCase) ||
            channel.Equals("WhatsApp", StringComparison.OrdinalIgnoreCase))
        {
            return FirstNonEmpty(arrival.PrimaryGuestMobile, arrival.CustomerMobile);
        }

        return null;
    }

    private async Task<bool> CreateSkippedLogAsync(
        NotificationReminderScheduleRecord schedule,
        CheckInArrivalResult arrival,
        string reason,
        CancellationToken cancellationToken)
    {
        var marker = BuildSkippedLogMarker(schedule, arrival.CheckInDate);
        var existing = await _notifications.GetLogsAsync(new NotificationLogListCommand
        {
            Page = 1,
            PageSize = 100,
            HotelId = arrival.HotelId,
            EventCode = schedule.EventCode,
            Channel = schedule.Channel,
            DeliveryStatus = "Skipped",
            RelatedEntityType = "Booking",
            RelatedEntityId = arrival.BookingId
        }, cancellationToken);

        if (existing.Items.Any(log => log.ErrorMessage?.Contains(marker, StringComparison.OrdinalIgnoreCase) == true))
        {
            return false;
        }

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
            ErrorMessage = $"{reason} {marker}",
            CreatedOnUtc = _timeProvider.GetUtcNow().UtcDateTime
        }, cancellationToken);
        return true;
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

    private static string BuildSkippedLogMarker(NotificationReminderScheduleRecord schedule, DateOnly targetDate) =>
        $"ReminderCode={schedule.ReminderCode}; ScheduleId={schedule.Id:N}; CheckInDate={targetDate:yyyy-MM-dd}.";

    private static DateTime ToUtc(DateTime localDateTime, TimeZoneInfo timeZone) =>
        ReminderTiming.ToUtc(localDateTime, timeZone);

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();
}

public sealed class CheckoutReminderJob : IProductionReadinessBackgroundJob
{
    private const int SchedulePageSize = 100;
    private const int DeparturePageSize = 200;
    private static readonly TimeOnly DefaultCheckoutTime = new(11, 0);

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly INotificationRepository _notifications;
    private readonly ICheckoutRepository _checkouts;
    private readonly IOptions<OperationalReminderOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CheckoutReminderJob> _logger;

    public CheckoutReminderJob(
        IBackgroundJobRepository backgroundJobs,
        INotificationRepository notifications,
        ICheckoutRepository checkouts,
        IOptions<OperationalReminderOptions> options,
        TimeProvider timeProvider,
        ILogger<CheckoutReminderJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _notifications = notifications;
        _checkouts = checkouts;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public string JobName => nameof(CheckoutReminderJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var timeZone = ReminderTiming.ResolveTimeZone(options.OperationalTimeZoneId);
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc), timeZone);
        var dueWindowMinutes = ReminderTiming.NormalizeDueWindow(options.ReminderDueWindowMinutes);
        var defaultCheckoutTime = ReminderTiming.ParseLocalTime(options.DefaultCheckoutTimeLocal, DefaultCheckoutTime);
        var queued = 0;
        var skipped = 0;
        var schedules = await LoadSchedulesAsync(cancellationToken);

        foreach (var schedule in schedules)
        {
            foreach (var targetDate in TargetCheckoutDates(schedule, localNow, dueWindowMinutes))
            {
                var departures = await LoadDeparturesAsync(schedule, targetDate, cancellationToken);

                foreach (var departure in departures.Where(item => IsReminderCandidate(item) && IsDueForSchedule(item, schedule, localNow, dueWindowMinutes, defaultCheckoutTime)))
                {
                    var dueOnUtc = ReminderTiming.ToUtc(DueOnLocal(departure, schedule, defaultCheckoutTime), timeZone);
                    var recipientAddress = RecipientAddress(schedule.Channel, departure);
                    if (string.IsNullOrWhiteSpace(recipientAddress))
                    {
                        if (await CreateSkippedLogAsync(schedule, departure, "Recipient address is missing.", cancellationToken))
                        {
                            skipped++;
                        }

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
                        ScheduledOnUtc = dueOnUtc,
                        IdempotencyKey = BuildIdempotencyKey(schedule, departure, departure.CheckoutDate)
                    }, cancellationToken);
                    queued++;
                }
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
                IncludeOverdueDepartures = false,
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

    private static IReadOnlyList<DateOnly> TargetCheckoutDates(NotificationReminderScheduleRecord schedule, DateTime localNow, int dueWindowMinutes)
    {
        var offsetMinutes = CheckoutOffsetMinutes(schedule);
        var from = DateOnly.FromDateTime(localNow.AddMinutes(offsetMinutes - dueWindowMinutes));
        var to = DateOnly.FromDateTime(localNow.AddMinutes(offsetMinutes));
        var dates = new List<DateOnly>();
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            dates.Add(date);
        }

        return dates;
    }

    private static bool IsReminderCandidate(DepartureListItemResult departure) =>
        departure.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase);

    private static bool IsDueForSchedule(
        DepartureListItemResult departure,
        NotificationReminderScheduleRecord schedule,
        DateTime localNow,
        int dueWindowMinutes,
        TimeOnly defaultCheckoutTime)
    {
        var dueOnLocal = DueOnLocal(departure, schedule, defaultCheckoutTime);
        var windowStart = localNow.AddMinutes(-dueWindowMinutes);
        return dueOnLocal >= windowStart && dueOnLocal <= localNow;
    }

    private static DateTime DueOnLocal(DepartureListItemResult departure, NotificationReminderScheduleRecord schedule, TimeOnly defaultCheckoutTime) =>
        departure.CheckoutDate
            .ToDateTime(ReminderTiming.ParseLocalTime(departure.DefaultCheckoutTimeLocal, defaultCheckoutTime))
            .AddMinutes(-CheckoutOffsetMinutes(schedule));

    private static int CheckoutOffsetMinutes(NotificationReminderScheduleRecord schedule) =>
        schedule.TriggerType.Equals("BeforeCheckout", StringComparison.OrdinalIgnoreCase) ? Math.Max(0, schedule.OffsetMinutes) : 0;

    private static string? RecipientAddress(string channel, DepartureListItemResult departure)
    {
        if (channel.Equals("Email", StringComparison.OrdinalIgnoreCase))
        {
            return FirstNonEmpty(departure.GuestEmail, departure.CustomerEmail, departure.BillingEmail);
        }

        if (channel.Equals("SMS", StringComparison.OrdinalIgnoreCase) ||
            channel.Equals("WhatsApp", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(departure.MobileNumber) ? null : departure.MobileNumber.Trim();
        }

        return null;
    }

    private async Task<bool> CreateSkippedLogAsync(
        NotificationReminderScheduleRecord schedule,
        DepartureListItemResult departure,
        string reason,
        CancellationToken cancellationToken)
    {
        var marker = BuildSkippedLogMarker(schedule, departure.CheckoutDate);
        var existing = await _notifications.GetLogsAsync(new NotificationLogListCommand
        {
            Page = 1,
            PageSize = 100,
            HotelId = schedule.HotelId,
            EventCode = schedule.EventCode,
            Channel = schedule.Channel,
            DeliveryStatus = "Skipped",
            RelatedEntityType = "Booking",
            RelatedEntityId = departure.BookingId
        }, cancellationToken);

        if (existing.Items.Any(log => log.ErrorMessage?.Contains(marker, StringComparison.OrdinalIgnoreCase) == true))
        {
            return false;
        }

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
            ErrorMessage = $"{reason} {marker}",
            CreatedOnUtc = _timeProvider.GetUtcNow().UtcDateTime
        }, cancellationToken);
        return true;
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

    private static string BuildSkippedLogMarker(NotificationReminderScheduleRecord schedule, DateOnly targetDate) =>
        $"ReminderCode={schedule.ReminderCode}; ScheduleId={schedule.Id:N}; CheckoutDate={targetDate:yyyy-MM-dd}.";

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();
}

internal static class ReminderTiming
{
    public static int NormalizeDueWindow(int dueWindowMinutes) => Math.Clamp(dueWindowMinutes, 1, 1440);

    public static TimeOnly ParseLocalTime(string? value, TimeOnly fallback) =>
        TimeOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : fallback;

    public static DateTime ToUtc(DateTime localDateTime, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified), timeZone);

    public static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        foreach (var candidate in CandidateTimeZoneIds(timeZoneId))
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(candidate);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.Utc;
    }

    private static IEnumerable<string> CandidateTimeZoneIds(string? timeZoneId)
    {
        if (!string.IsNullOrWhiteSpace(timeZoneId))
        {
            yield return timeZoneId.Trim();
        }

        yield return "India Standard Time";
        yield return "Asia/Kolkata";
        yield return "UTC";
    }
}

public sealed class PaymentReminderJob : IProductionReadinessBackgroundJob
{
    private const string EventCode = "PAYMENT_DUE_REMINDER";
    private const int SchedulePageSize = 100;
    private const int PaymentPageSize = 100;
    private static readonly TimeOnly DefaultCheckInTime = new(14, 0);

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly INotificationRepository _notifications;
    private readonly IBookingPaymentRepository _payments;
    private readonly IOptions<OperationalReminderOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PaymentReminderJob> _logger;

    public PaymentReminderJob(
        IBackgroundJobRepository backgroundJobs,
        INotificationRepository notifications,
        IBookingPaymentRepository payments,
        IOptions<OperationalReminderOptions> options,
        TimeProvider timeProvider,
        ILogger<PaymentReminderJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _notifications = notifications;
        _payments = payments;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public string JobName => nameof(PaymentReminderJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var timeZone = ReminderTiming.ResolveTimeZone(options.OperationalTimeZoneId);
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc), timeZone);
        var dueWindowMinutes = ReminderTiming.NormalizeDueWindow(options.ReminderDueWindowMinutes);
        var defaultCheckInTime = ReminderTiming.ParseLocalTime(options.DefaultCheckInTimeLocal, DefaultCheckInTime);
        var queued = 0;
        var skipped = 0;
        var schedules = await LoadSchedulesAsync(cancellationToken);

        foreach (var schedule in schedules)
        {
            foreach (var due in GetDueOccurrences(schedule, localNow, dueWindowMinutes, defaultCheckInTime, timeZone))
            {
                var dueBookings = await LoadDueBookingsAsync(schedule, due, cancellationToken);

                foreach (var booking in dueBookings.Where(IsReminderCandidate))
                {
                    var marker = BuildLogMarker(schedule, due);
                    if (IsUnsupportedChannel(schedule))
                    {
                        if (await CreateSkippedLogAsync(schedule, booking, "Channel is not supported for payment reminders.", marker, nowUtc, cancellationToken))
                        {
                            skipped++;
                        }

                        continue;
                    }

                    var recipientAddress = RecipientAddress(schedule.Channel, booking);
                    if (string.IsNullOrWhiteSpace(recipientAddress))
                    {
                        if (await CreateSkippedLogAsync(schedule, booking, "Recipient address is missing.", marker, nowUtc, cancellationToken))
                        {
                            skipped++;
                        }

                        continue;
                    }

                    var idempotencyKey = BuildIdempotencyKey(schedule, booking, due);
                    if (await HasQueuedReminderAsync(schedule, booking, idempotencyKey, cancellationToken))
                    {
                        continue;
                    }

                    await _notifications.EnqueueAsync(new NotificationEnqueueCommand
                    {
                        HotelId = schedule.HotelId,
                        EventCode = EventCode,
                        Channel = schedule.Channel,
                        RecipientType = schedule.RecipientType,
                        RecipientName = GuestName(booking),
                        RecipientAddress = recipientAddress,
                        Subject = $"Payment reminder - {booking.BookingNumber}",
                        Body = BuildBody(booking),
                        RelatedEntityType = "Booking",
                        RelatedEntityId = booking.BookingId,
                        Priority = IsHighPriority(booking, due) ? "High" : "Normal",
                        ScheduledOnUtc = due.DueOnUtc,
                        IdempotencyKey = idempotencyKey
                    }, cancellationToken);
                    queued++;
                }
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
        PaymentReminderDue due,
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
                CheckInFrom = due.SweepAllOutstanding ? null : due.CheckInDate,
                CheckInTo = due.SweepAllOutstanding ? null : due.CheckInDate,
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
        (IsPaymentDueReminder(schedule.ReminderCode) || IsPaymentDueReminder(schedule.EventCode)) &&
        (schedule.TriggerType.Equals("BeforeCheckIn", StringComparison.OrdinalIgnoreCase) ||
         schedule.TriggerType.Equals("OnCheckInDate", StringComparison.OrdinalIgnoreCase) ||
         schedule.TriggerType.Equals("DailyTime", StringComparison.OrdinalIgnoreCase));

    private static bool IsPaymentDueReminder(string value) =>
        value.Equals(EventCode, StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyList<PaymentReminderDue> GetDueOccurrences(
        NotificationReminderScheduleRecord schedule,
        DateTime localNow,
        int dueWindowMinutes,
        TimeOnly defaultCheckInTime,
        TimeZoneInfo timeZone)
    {
        var windowStart = localNow.AddMinutes(-dueWindowMinutes);
        var occurrences = new List<PaymentReminderDue>();

        if (schedule.TriggerType.Equals("DailyTime", StringComparison.OrdinalIgnoreCase))
        {
            for (var date = DateOnly.FromDateTime(windowStart); date <= DateOnly.FromDateTime(localNow); date = date.AddDays(1))
            {
                var dueOnLocal = date.ToDateTime(DailySweepTime(schedule));
                if (dueOnLocal < windowStart || dueOnLocal > localNow)
                {
                    continue;
                }

                occurrences.Add(new PaymentReminderDue(
                    LocalDate: date,
                    OccurrenceDate: date,
                    CheckInDate: null,
                    DueOnLocal: dueOnLocal,
                    DueOnUtc: ReminderTiming.ToUtc(dueOnLocal, timeZone),
                    SweepAllOutstanding: true));
            }

            return occurrences;
        }

        var offsetMinutes = CheckInOffsetMinutes(schedule);
        var from = DateOnly.FromDateTime(localNow.AddMinutes(offsetMinutes - dueWindowMinutes));
        var to = DateOnly.FromDateTime(localNow.AddMinutes(offsetMinutes));
        for (var checkInDate = from; checkInDate <= to; checkInDate = checkInDate.AddDays(1))
        {
            var dueOnLocal = checkInDate
                .ToDateTime(defaultCheckInTime)
                .AddMinutes(-offsetMinutes);
            if (dueOnLocal < windowStart || dueOnLocal > localNow)
            {
                continue;
            }

            occurrences.Add(new PaymentReminderDue(
                LocalDate: DateOnly.FromDateTime(dueOnLocal),
                OccurrenceDate: checkInDate,
                CheckInDate: checkInDate,
                DueOnLocal: dueOnLocal,
                DueOnUtc: ReminderTiming.ToUtc(dueOnLocal, timeZone),
                SweepAllOutstanding: false));
        }

        return occurrences;
    }

    private static bool IsReminderCandidate(BookingPaymentDueRecord booking) =>
        booking.BalanceAmount > 0 &&
        (booking.BookingStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase) ||
         booking.BookingStatus.Equals("PendingPayment", StringComparison.OrdinalIgnoreCase) ||
         booking.BookingStatus.Equals("Hold", StringComparison.OrdinalIgnoreCase) ||
         booking.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase));

    private static int CheckInOffsetMinutes(NotificationReminderScheduleRecord schedule) =>
        schedule.TriggerType.Equals("BeforeCheckIn", StringComparison.OrdinalIgnoreCase) ? Math.Max(0, schedule.OffsetMinutes) : 0;

    private static TimeOnly DailySweepTime(NotificationReminderScheduleRecord schedule) =>
        TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(Math.Clamp(schedule.OffsetMinutes, 0, 1439)));

    private static string? RecipientAddress(string channel, BookingPaymentDueRecord booking)
    {
        if (channel.Equals("Email", StringComparison.OrdinalIgnoreCase))
        {
            return TrimToNull(booking.EmailAddress);
        }

        if (channel.Equals("SMS", StringComparison.OrdinalIgnoreCase) ||
            channel.Equals("WhatsApp", StringComparison.OrdinalIgnoreCase))
        {
            return TrimToNull(booking.MobileNumber);
        }

        return null;
    }

    private async Task<bool> CreateSkippedLogAsync(
        NotificationReminderScheduleRecord schedule,
        BookingPaymentDueRecord booking,
        string reason,
        string marker,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        if (await HasLogMarkerAsync(schedule, booking, marker, "Skipped", cancellationToken))
        {
            return false;
        }

        await _notifications.CreateLogAsync(new NotificationCreateLogCommand
        {
            HotelId = schedule.HotelId,
            EventCode = EventCode,
            Channel = schedule.Channel,
            RecipientType = schedule.RecipientType,
            RecipientName = GuestName(booking),
            RecipientAddress = string.Empty,
            Subject = $"Payment reminder - {booking.BookingNumber}",
            Body = BuildBody(booking),
            RelatedEntityType = "Booking",
            RelatedEntityId = booking.BookingId,
            DeliveryStatus = "Skipped",
            ErrorMessage = $"{reason} {marker}",
            CreatedOnUtc = nowUtc
        }, cancellationToken);
        return true;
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
        PaymentReminderDue due) =>
        $"{nameof(PaymentReminderJob)}:{schedule.Id:N}:{booking.BookingId:N}:{due.OccurrenceDate:yyyyMMdd}:{schedule.Channel}".ToLowerInvariant();

    private static string BuildLogMarker(NotificationReminderScheduleRecord schedule, PaymentReminderDue due) =>
        $"ReminderCode={EventCode}; ScheduleId={schedule.Id:N}; OccurrenceDate={due.OccurrenceDate:yyyy-MM-dd}; TriggerType={schedule.TriggerType}; Channel={schedule.Channel}.";

    private static bool IsUnsupportedChannel(NotificationReminderScheduleRecord schedule) =>
        schedule.Channel.Equals("Push", StringComparison.OrdinalIgnoreCase) ||
        schedule.Channel.Equals("InApp", StringComparison.OrdinalIgnoreCase);

    private static bool IsHighPriority(BookingPaymentDueRecord booking, PaymentReminderDue due) =>
        booking.CheckInDate <= due.LocalDate;

    private async Task<bool> HasQueuedReminderAsync(
        NotificationReminderScheduleRecord schedule,
        BookingPaymentDueRecord booking,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await _notifications.GetQueueAsync(new NotificationQueueListCommand
        {
            Page = 1,
            PageSize = 100,
            HotelId = schedule.HotelId,
            EventCode = EventCode,
            Channel = schedule.Channel,
            RelatedEntityType = "Booking",
            RelatedEntityId = booking.BookingId
        }, cancellationToken);

        return result.Items.Any(row => row.IdempotencyKey?.Equals(idempotencyKey, StringComparison.OrdinalIgnoreCase) == true);
    }

    private async Task<bool> HasLogMarkerAsync(
        NotificationReminderScheduleRecord schedule,
        BookingPaymentDueRecord booking,
        string marker,
        string? deliveryStatus,
        CancellationToken cancellationToken)
    {
        var result = await _notifications.GetLogsAsync(new NotificationLogListCommand
        {
            Page = 1,
            PageSize = 100,
            HotelId = schedule.HotelId,
            EventCode = EventCode,
            Channel = schedule.Channel,
            DeliveryStatus = deliveryStatus,
            RelatedEntityType = "Booking",
            RelatedEntityId = booking.BookingId
        }, cancellationToken);

        return result.Items.Any(log => log.ErrorMessage?.Contains(marker, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record PaymentReminderDue(
        DateOnly LocalDate,
        DateOnly OccurrenceDate,
        DateOnly? CheckInDate,
        DateTime DueOnLocal,
        DateTime DueOnUtc,
        bool SweepAllOutstanding);
}

public sealed class DailyManagerSummaryJob : IProductionReadinessBackgroundJob
{
    private const string EventCode = "DAILY_MANAGER_SUMMARY";

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly INotificationRepository _notifications;
    private readonly IReportsDashboardRepository _reports;
    private readonly IOptions<OperationalReminderOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DailyManagerSummaryJob> _logger;

    public DailyManagerSummaryJob(
        IBackgroundJobRepository backgroundJobs,
        INotificationRepository notifications,
        IReportsDashboardRepository reports,
        IOptions<OperationalReminderOptions> options,
        TimeProvider timeProvider,
        ILogger<DailyManagerSummaryJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _notifications = notifications;
        _reports = reports;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public string JobName => nameof(DailyManagerSummaryJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var timeZone = ReminderTiming.ResolveTimeZone(options.OperationalTimeZoneId);
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc), timeZone);
        var dueWindowMinutes = ReminderTiming.NormalizeDueWindow(options.ReminderDueWindowMinutes);
        var schedules = (await _notifications.GetManagerSummarySchedulesAsync(null, cancellationToken))
            .Items
            .Where(IsActiveSchedule)
            .ToList();

        var queued = 0;
        var skipped = 0;
        foreach (var schedule in schedules)
        {
            var due = GetDueOccurrence(schedule, localNow, dueWindowMinutes, timeZone);
            if (due is null)
            {
                continue;
            }

            var marker = BuildLogMarker(schedule, due.Period);
            if (IsUnsupportedChannel(schedule))
            {
                if (await CreateSkippedLogAsync(schedule, due.Period, "Channel is not supported for manager summaries.", marker, nowUtc, cancellationToken))
                {
                    skipped++;
                }

                continue;
            }

            var recipientAddress = RecipientAddress(schedule);
            if (string.IsNullOrWhiteSpace(recipientAddress))
            {
                if (await CreateSkippedLogAsync(schedule, due.Period, "Recipient address is missing.", marker, nowUtc, cancellationToken))
                {
                    skipped++;
                }
                continue;
            }

            var idempotencyKey = BuildIdempotencyKey(schedule, due.Period);
            if (schedule.Channel.Equals("InApp", StringComparison.OrdinalIgnoreCase))
            {
                if (await HasLogMarkerAsync(schedule, marker, deliveryStatus: null, cancellationToken))
                {
                    continue;
                }

                var inAppMessage = await BuildSummaryAsync(schedule, due.Period, cancellationToken);
                await CreateInAppSummaryAsync(schedule, inAppMessage, marker, nowUtc, cancellationToken);
                queued++;
                continue;
            }

            if (await HasQueuedSummaryAsync(schedule, due.DueOnUtc, idempotencyKey, cancellationToken))
            {
                continue;
            }

            var queuedMessage = await BuildSummaryAsync(schedule, due.Period, cancellationToken);
            await _notifications.EnqueueAsync(new NotificationEnqueueCommand
            {
                HotelId = schedule.HotelId,
                EventCode = EventCode,
                Channel = schedule.Channel,
                RecipientType = "Manager",
                RecipientName = schedule.ScheduleName,
                RecipientAddress = recipientAddress,
                Subject = queuedMessage.Subject,
                Body = queuedMessage.Body,
                RelatedEntityType = "ManagerSummarySchedule",
                RelatedEntityId = schedule.Id,
                Priority = "Normal",
                ScheduledOnUtc = due.DueOnUtc,
                IdempotencyKey = idempotencyKey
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

    private async Task CreateInAppSummaryAsync(
        ManagerSummaryScheduleRecord schedule,
        ManagerSummaryMessage summary,
        string marker,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        await _notifications.CreateInAppNotificationAsync(new InAppNotificationCreateCommand
        {
            HotelId = schedule.HotelId,
            UserId = schedule.RecipientUserId!.Value,
            EventCode = EventCode,
            Title = summary.Subject,
            Message = summary.Body,
            Priority = "Normal",
            RelatedEntityType = "ManagerSummarySchedule",
            RelatedEntityId = schedule.Id
        }, cancellationToken);

        await _notifications.CreateLogAsync(new NotificationCreateLogCommand
        {
            HotelId = schedule.HotelId,
            EventCode = EventCode,
            Channel = "InApp",
            RecipientType = "Manager",
            RecipientName = schedule.ScheduleName,
            RecipientAddress = schedule.RecipientUserId.Value.ToString("D"),
            Subject = summary.Subject,
            Body = summary.Body,
            RelatedEntityType = "ManagerSummarySchedule",
            RelatedEntityId = schedule.Id,
            DeliveryStatus = "Sent",
            ProviderName = "InApp",
            ProviderMessageId = marker,
            SentOnUtc = nowUtc,
            CreatedOnUtc = nowUtc
        }, cancellationToken);
    }

    private async Task<bool> CreateSkippedLogAsync(
        ManagerSummaryScheduleRecord schedule,
        ManagerSummaryPeriod period,
        string reason,
        string marker,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        if (await HasLogMarkerAsync(schedule, marker, "Skipped", cancellationToken))
        {
            return false;
        }

        var subject = $"Daily manager summary - {period.Label}";
        await _notifications.CreateLogAsync(new NotificationCreateLogCommand
        {
            HotelId = schedule.HotelId,
            EventCode = EventCode,
            Channel = schedule.Channel,
            RecipientType = "Manager",
            RecipientName = schedule.ScheduleName,
            RecipientAddress = string.Empty,
            Subject = subject,
            Body = $"Manager summary for {period.Label} was skipped. {reason}",
            RelatedEntityType = "ManagerSummarySchedule",
            RelatedEntityId = schedule.Id,
            DeliveryStatus = "Skipped",
            ErrorMessage = $"{reason} {marker}",
            CreatedOnUtc = nowUtc
        }, cancellationToken);
        return true;
    }

    private static bool IsActiveSchedule(ManagerSummaryScheduleRecord schedule) =>
        schedule.IsEnabled && schedule.Status.Equals("Active", StringComparison.OrdinalIgnoreCase);

    private static bool IsUnsupportedChannel(ManagerSummaryScheduleRecord schedule) =>
        schedule.Channel.Equals("Push", StringComparison.OrdinalIgnoreCase);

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

        if (schedule.Channel.Equals("InApp", StringComparison.OrdinalIgnoreCase))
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

    private async Task<bool> HasQueuedSummaryAsync(
        ManagerSummaryScheduleRecord schedule,
        DateTime dueOnUtc,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await _notifications.GetQueueAsync(new NotificationQueueListCommand
        {
            Page = 1,
            PageSize = 100,
            HotelId = schedule.HotelId,
            EventCode = EventCode,
            Channel = schedule.Channel,
            ScheduledFromUtc = dueOnUtc.AddSeconds(-1),
            ScheduledToUtc = dueOnUtc.AddSeconds(1),
            RelatedEntityType = "ManagerSummarySchedule",
            RelatedEntityId = schedule.Id
        }, cancellationToken);

        return result.Items.Any(row => row.IdempotencyKey?.Equals(idempotencyKey, StringComparison.OrdinalIgnoreCase) == true);
    }

    private async Task<bool> HasLogMarkerAsync(
        ManagerSummaryScheduleRecord schedule,
        string marker,
        string? deliveryStatus,
        CancellationToken cancellationToken)
    {
        var result = await _notifications.GetLogsAsync(new NotificationLogListCommand
        {
            Page = 1,
            PageSize = 100,
            HotelId = schedule.HotelId,
            EventCode = EventCode,
            Channel = schedule.Channel,
            DeliveryStatus = deliveryStatus,
            RelatedEntityType = "ManagerSummarySchedule",
            RelatedEntityId = schedule.Id
        }, cancellationToken);

        return result.Items.Any(log =>
            log.ErrorMessage?.Contains(marker, StringComparison.OrdinalIgnoreCase) == true ||
            log.ProviderMessageId?.Contains(marker, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static ManagerSummaryDue? GetDueOccurrence(
        ManagerSummaryScheduleRecord schedule,
        DateTime localNow,
        int dueWindowMinutes,
        TimeZoneInfo timeZone)
    {
        var windowStart = localNow.AddMinutes(-dueWindowMinutes);
        var from = DateOnly.FromDateTime(windowStart.Date);
        var to = DateOnly.FromDateTime(localNow.Date);

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var dueOnLocal = date.ToDateTime(schedule.SendTimeLocal);
            if (dueOnLocal < windowStart || dueOnLocal > localNow)
            {
                continue;
            }

            return new ManagerSummaryDue(date, dueOnLocal, ReminderTiming.ToUtc(dueOnLocal, timeZone), GetPeriod(schedule.SummaryPeriod, date));
        }

        return null;
    }

    private static string BuildLogMarker(ManagerSummaryScheduleRecord schedule, ManagerSummaryPeriod period) =>
        $"ScheduleId={schedule.Id:N}; SummaryPeriod={schedule.SummaryPeriod}; FromDate={period.FromDate:yyyy-MM-dd}; ToDate={period.ToDate:yyyy-MM-dd}; Channel={schedule.Channel}.";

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
    private sealed record ManagerSummaryDue(DateOnly LocalDate, DateTime DueOnLocal, DateTime DueOnUtc, ManagerSummaryPeriod Period);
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
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MaintenanceOverdueRequestJob> _logger;

    public MaintenanceOverdueRequestJob(
        IBackgroundJobRepository backgroundJobs,
        ICommunicationRepository communication,
        IMaintenanceRepository maintenance,
        TimeProvider timeProvider,
        ILogger<MaintenanceOverdueRequestJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _communication = communication;
        _maintenance = maintenance;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public string JobName => nameof(MaintenanceOverdueRequestJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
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
                            ExpectedCompletionBeforeUtc = nowUtc,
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
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, statusText, $"Found {overdueCount} overdue maintenance request(s) across {hotelIds.Count} hotel(s).", cancellationToken);
            _logger.LogInformation("Maintenance overdue request job found {OverdueCount} overdue request(s) across {HotelCount} hotel(s)", overdueCount, hotelIds.Count);
        }
        catch (Exception ex)
        {
            await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Unhealthy", ex.Message, cancellationToken);
            _logger.LogError(ex, "Maintenance overdue request job failed");
            throw;
        }
    }

    private async Task<IReadOnlyList<Guid>> LoadActiveHotelIdsAsync(CancellationToken cancellationToken) =>
        (await _communication.ListHotelsAsync(null, canViewAll: true, cancellationToken))
            .Where(hotel => hotel.IsActive && hotel.Status == "Active")
            .Select(hotel => hotel.HotelId)
            .ToList();
}

public sealed class ReportAggregationJobOptions
{
    public string TimeZoneId { get; set; } = "India Standard Time";
    public int BackfillDays { get; set; } = 3;
}

public sealed class ReportAggregationJob : IProductionReadinessBackgroundJobWithRunContext
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IReportsDashboardRepository _reports;
    private readonly IOptions<ReportAggregationJobOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ReportAggregationJob> _logger;

    public ReportAggregationJob(
        IBackgroundJobRepository backgroundJobs,
        IReportsDashboardRepository reports,
        IOptions<ReportAggregationJobOptions> options,
        TimeProvider timeProvider,
        ILogger<ReportAggregationJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _reports = reports;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public string JobName => nameof(ReportAggregationJob);

    public Task ExecuteAsync(CancellationToken cancellationToken = default) =>
        ExecuteCoreAsync(runUtc: null, cancellationToken);

    public Task ExecuteAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default)
    {
        var runUtc = run.ScheduledForUtc ?? (run.StartedOnUtc == default ? null : run.StartedOnUtc);
        return ExecuteCoreAsync(runUtc, cancellationToken);
    }

    private async Task ExecuteCoreAsync(DateTime? runUtc, CancellationToken cancellationToken)
    {
        var options = _options.Value;
        var timeZone = ReminderTiming.ResolveTimeZone(options.TimeZoneId);
        var referenceUtc = runUtc ?? _timeProvider.GetUtcNow().UtcDateTime;
        var latestBusinessDate = GetAggregationBusinessDate(referenceUtc, timeZone);
        var backfillDays = Math.Clamp(options.BackfillDays, 1, 31);
        var results = new List<ReportAggregationRunResult>(backfillDays);

        for (var offset = backfillDays - 1; offset >= 0; offset--)
        {
            var businessDate = latestBusinessDate.AddDays(-offset);
            var result = await _reports.AggregateDailyHotelStatisticsAsync(BuildCommand(businessDate, timeZone), cancellationToken);
            results.Add(result);
        }

        var firstBusinessDate = latestBusinessDate.AddDays(-(backfillDays - 1));
        var processedCount = results.Sum(ProcessedCount);
        var changedCount = results.Sum(result => result.ChangedCount);
        var message = backfillDays == 1
            ? $"Aggregated daily hotel statistics for {latestBusinessDate:yyyy-MM-dd}: processed {processedCount} hotel(s), changed {changedCount} row(s)."
            : $"Aggregated daily hotel statistics for {firstBusinessDate:yyyy-MM-dd} through {latestBusinessDate:yyyy-MM-dd}: processed {processedCount} hotel-date row(s), changed {changedCount} row(s).";

        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", message, cancellationToken);
        _logger.LogInformation(
            "Report aggregation job aggregated daily hotel statistics for {FromBusinessDate} through {ToBusinessDate}: processed {ProcessedCount} hotel-date row(s), changed {ChangedCount} row(s)",
            firstBusinessDate,
            latestBusinessDate,
            processedCount,
            changedCount);
    }

    private static ReportAggregationCommand BuildCommand(DateOnly businessDate, TimeZoneInfo timeZone)
    {
        var startLocal = businessDate.ToDateTime(TimeOnly.MinValue);
        var endLocal = businessDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

        return new ReportAggregationCommand
        {
            BusinessDate = businessDate,
            BusinessStartUtc = ReminderTiming.ToUtc(startLocal, timeZone),
            BusinessEndUtc = ReminderTiming.ToUtc(endLocal, timeZone)
        };
    }

    private static DateOnly GetAggregationBusinessDate(DateTime referenceUtc, TimeZoneInfo timeZone)
    {
        var utc = DateTime.SpecifyKind(referenceUtc, DateTimeKind.Utc);
        var localDate = TimeZoneInfo.ConvertTimeFromUtc(utc, timeZone);
        return DateOnly.FromDateTime(localDate).AddDays(-1);
    }

    private static int ProcessedCount(ReportAggregationRunResult result) =>
        result.ProcessedCount > 0 ? result.ProcessedCount : result.AggregatedCount;
}

public sealed class DatabaseCleanupJobOptions
{
    public int ApiErrorRetentionDays { get; set; } = 90;
    public int BackgroundJobRunRetentionDays { get; set; } = 30;
    public int NotificationLogRetentionDays { get; set; } = 180;
    public int NotificationQueueRetentionDays { get; set; } = 30;
    public int IdempotencyRetentionDays { get; set; } = 7;
    public int SupportOperationRetentionDays { get; set; } = 180;
    public int ReportExportRetentionDays { get; set; } = 30;
    public int BatchSize { get; set; } = 1000;
}

public sealed class DatabaseCleanupJob : IProductionReadinessBackgroundJob
{
    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IProductionReadinessRepository _repository;
    private readonly IOptions<DatabaseCleanupJobOptions> _options;
    private readonly ILogger<DatabaseCleanupJob> _logger;

    public DatabaseCleanupJob(
        IBackgroundJobRepository backgroundJobs,
        IProductionReadinessRepository repository,
        IOptions<DatabaseCleanupJobOptions> options,
        ILogger<DatabaseCleanupJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _repository = repository;
        _options = options;
        _logger = logger;
    }

    public string JobName => nameof(DatabaseCleanupJob);

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        var result = await _repository.RunDatabaseCleanupAsync(new DatabaseCleanupCommand
        {
            NowUtc = DateTime.UtcNow,
            ApiErrorRetentionDays = options.ApiErrorRetentionDays,
            BackgroundJobRunRetentionDays = options.BackgroundJobRunRetentionDays,
            NotificationLogRetentionDays = options.NotificationLogRetentionDays,
            NotificationQueueRetentionDays = options.NotificationQueueRetentionDays,
            IdempotencyRetentionDays = options.IdempotencyRetentionDays,
            SupportOperationRetentionDays = options.SupportOperationRetentionDays,
            ReportExportRetentionDays = options.ReportExportRetentionDays,
            BatchSize = Math.Clamp(options.BatchSize, 1, 10000)
        }, cancellationToken);

        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Deleted {result.TotalDeleted} expired operational record(s). {BuildDeletedSummary(result)}", cancellationToken);
        _logger.LogInformation(
            "Database cleanup job deleted {DeletedCount} expired operational record(s): api_error_logs={ApiErrorLogsDeleted}, background_job_runs={BackgroundJobRunsDeleted}, notification_logs={NotificationLogsDeleted}, notification_queue={NotificationQueueDeleted}, idempotency_records={IdempotencyRecordsDeleted}, support_operation_logs={SupportOperationLogsDeleted}, report_export_histories={ReportExportHistoriesDeleted}",
            result.TotalDeleted,
            result.ApiErrorLogsDeleted,
            result.BackgroundJobRunsDeleted,
            result.NotificationLogsDeleted,
            result.NotificationQueueDeleted,
            result.IdempotencyRecordsDeleted,
            result.SupportOperationLogsDeleted,
            result.ReportExportHistoriesDeleted);
    }

    private static string BuildDeletedSummary(DatabaseCleanupResult result) =>
        $"ApiErrors={result.ApiErrorLogsDeleted}; JobRuns={result.BackgroundJobRunsDeleted}; NotificationLogs={result.NotificationLogsDeleted}; NotificationQueue={result.NotificationQueueDeleted}; Idempotency={result.IdempotencyRecordsDeleted}; SupportOps={result.SupportOperationLogsDeleted}; ReportExports={result.ReportExportHistoriesDeleted}.";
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
        services.AddScoped<IProductionReadinessBackgroundJob, PushNotificationJob>();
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
