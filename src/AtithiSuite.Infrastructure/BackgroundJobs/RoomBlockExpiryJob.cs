using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.BackgroundJobs;

public sealed class RoomBlockExpiryJobOptions
{
    public string TimeZoneId { get; set; } = "India Standard Time";
}

public sealed class RoomBlockExpiryJob : IProductionReadinessBackgroundJob
{
    public const string Name = "RoomBlockExpiryJob";

    private readonly IBackgroundJobRepository _backgroundJobs;
    private readonly IRoomBlockRepository _roomBlocks;
    private readonly IOptions<RoomBlockExpiryJobOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RoomBlockExpiryJob> _logger;

    public RoomBlockExpiryJob(
        IBackgroundJobRepository backgroundJobs,
        IRoomBlockRepository roomBlocks,
        IOptions<RoomBlockExpiryJobOptions> options,
        TimeProvider timeProvider,
        ILogger<RoomBlockExpiryJob> logger)
    {
        _backgroundJobs = backgroundJobs;
        _roomBlocks = roomBlocks;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public string JobName => Name;

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        var hotelContexts = await _roomBlocks.ListActiveBlockExpiryHotelsAsync(options.TimeZoneId, cancellationToken);
        var businessDates = new SortedSet<DateOnly>();
        var expiredTotal = 0;

        foreach (var hotelContext in hotelContexts)
        {
            var timeZoneId = string.IsNullOrWhiteSpace(hotelContext.TimeZoneId)
                ? options.TimeZoneId
                : hotelContext.TimeZoneId;
            var businessDate = GetBusinessDate(timeZoneId, utcNow);
            businessDates.Add(businessDate);
            expiredTotal += await _roomBlocks.ExpireDueBlocksAsync(hotelContext.HotelId, businessDate, Guid.Empty, cancellationToken);
        }

        var dateSummary = businessDates.Count == 0
            ? "no active block hotel dates"
            : $"business date(s) {string.Join(", ", businessDates.Select(date => date.ToString("yyyy-MM-dd")))}";

        await _backgroundJobs.UpdateHeartbeatAsync(JobName, "Healthy", $"Expired {expiredTotal} due room blocks across {hotelContexts.Count} hotel(s) for {dateSummary}.", cancellationToken);
        _logger.LogInformation("Room block expiry job expired {ExpiredCount} room blocks across {HotelCount} hotel(s)", expiredTotal, hotelContexts.Count);
    }

    public static DateOnly GetBusinessDate(string? timeZoneId, DateTime utcNow)
    {
        var timeZone = ReminderTiming.ResolveTimeZone(timeZoneId);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), timeZone));
    }
}
