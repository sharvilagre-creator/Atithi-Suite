using System.Text.Json;
using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Application.Services;

public interface ICashierShiftService
{
    Task<IReadOnlyList<CashierShiftSessionDto>> ListAsync(Guid hotelId, string? status, CancellationToken cancellationToken = default);
    Task<CashierShiftSessionDto> OpenAsync(OpenCashierShiftRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<CashierShiftSessionDto> CloseAsync(Guid cashierShiftSessionId, CloseCashierShiftRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<CashierShiftSessionDto> ApproveAsync(Guid cashierShiftSessionId, string reason, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class CashierShiftService : ICashierShiftService
{
    private readonly IFinanceRepository _repository;
    private readonly IAuditLogService? _audit;
    private readonly CashierShiftOptions _options;
    private readonly TimeProvider _timeProvider;

    public CashierShiftService(
        IFinanceRepository repository,
        IAuditLogService? audit = null,
        IOptions<CashierShiftOptions>? options = null,
        TimeProvider? timeProvider = null)
    {
        _repository = repository;
        _audit = audit;
        _options = options?.Value ?? new CashierShiftOptions();
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<IReadOnlyList<CashierShiftSessionDto>> ListAsync(Guid hotelId, string? status, CancellationToken cancellationToken = default) =>
        (await _repository.ListCashierShiftsAsync(hotelId, status, cancellationToken)).Select(Map).ToList();

    public async Task<CashierShiftSessionDto> OpenAsync(OpenCashierShiftRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var userId = request.UserId is { } requestUser && requestUser != Guid.Empty ? requestUser : actorId;
        var existing = await _repository.GetOpenCashierShiftAsync(request.HotelId, userId, request.OutletId, cancellationToken);
        if (existing is not null)
        {
            throw new FinanceConflictException("Cashier already has an open shift for this hotel/outlet.");
        }

        var plannedStart = ParseOptionalLocalTime(request.PlannedStartLocalTime, nameof(request.PlannedStartLocalTime));
        var plannedEnd = ParseOptionalLocalTime(request.PlannedEndLocalTime, nameof(request.PlannedEndLocalTime));
        if (plannedStart.HasValue != plannedEnd.HasValue)
        {
            throw new FinanceValidationException("Planned start and end times must be provided together.", new()
            {
                ["plannedStartLocalTime"] = ["Start time is required when end time is provided."],
                ["plannedEndLocalTime"] = ["End time is required when start time is provided."]
            });
        }

        if (plannedStart.HasValue && plannedStart.Value == plannedEnd!.Value)
        {
            throw new FinanceValidationException("Planned start and end times cannot be the same.", new()
            {
                ["plannedEndLocalTime"] = ["End time must differ from start time."]
            });
        }

        var graceMinutes = request.GraceMinutesAfterEnd ?? _options.DefaultGraceMinutesAfterEnd;
        if (graceMinutes is < 0 or > 1440)
        {
            throw new FinanceValidationException("Grace minutes must be between 0 and 1440.", new()
            {
                ["graceMinutesAfterEnd"] = ["Grace minutes must be between 0 and 1440."]
            });
        }

        var startedOnUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var timeZone = await ResolveHotelTimeZoneAsync(request.HotelId, cancellationToken);
        var plannedEndOnUtc = plannedStart.HasValue
            ? CalculatePlannedEndOnUtc(startedOnUtc, plannedStart.Value, plannedEnd!.Value, timeZone)
            : (DateTime?)null;

        var saved = await _repository.OpenCashierShiftAsync(new CashierShiftSessionRecord
        {
            HotelId = request.HotelId,
            UserId = userId,
            OutletId = request.OutletId,
            OpeningCashAmount = request.OpeningCashAmount,
            ExpectedCashAmount = request.OpeningCashAmount,
            PlannedStartLocalTime = plannedStart,
            PlannedEndLocalTime = plannedEnd,
            PlannedEndOnUtc = plannedEndOnUtc,
            GraceMinutesAfterEnd = graceMinutes,
            StartedOnUtc = startedOnUtc,
            ShiftStatus = "Open"
        }, cancellationToken);
        await AuditAsync(saved.CashierShiftSessionId, "finance.cashier.open", null, saved, actorId, saved.HotelId, cancellationToken);
        return Map(saved);
    }

    public async Task<CashierShiftSessionDto> CloseAsync(Guid cashierShiftSessionId, CloseCashierShiftRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var saved = await _repository.CloseCashierShiftAsync(cashierShiftSessionId, request.CountedCashAmount, request.Remarks, cancellationToken)
            ?? throw new FinanceNotFoundException("Cashier shift was not found or is not open.");
        await AuditAsync(saved.CashierShiftSessionId, "finance.cashier.close", null, saved, actorId, saved.HotelId, cancellationToken);
        return Map(saved);
    }

    public async Task<CashierShiftSessionDto> ApproveAsync(Guid cashierShiftSessionId, string reason, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new FinanceValidationException("Approval reason is required.", new() { ["reason"] = ["Reason is required."] });
        }

        var saved = await _repository.ApproveCashierShiftAsync(cashierShiftSessionId, actorId, cancellationToken)
            ?? throw new FinanceNotFoundException("Cashier shift was not found.");
        await AuditAsync(saved.CashierShiftSessionId, "finance.cashier.approve", null, new { saved, reason }, actorId, saved.HotelId, cancellationToken);
        return Map(saved);
    }

    private async Task AuditAsync(Guid id, string action, object? oldValue, object? newValue, Guid actorId, Guid? hotelId, CancellationToken cancellationToken)
    {
        if (_audit is null)
        {
            return;
        }

        await _audit.WriteAsync(new AuditLogWriteRequest
        {
            HotelId = hotelId,
            UserId = actorId,
            EntityName = "CashierShiftSession",
            EntityId = id.ToString(),
            ActionType = action,
            OldValueJson = oldValue is null ? null : JsonSerializer.Serialize(oldValue),
            NewValueJson = newValue is null ? null : JsonSerializer.Serialize(newValue)
        }, cancellationToken);
    }

    private static CashierShiftSessionDto Map(CashierShiftSessionRecord record) => new()
    {
        CashierShiftSessionId = record.CashierShiftSessionId,
        HotelId = record.HotelId,
        UserId = record.UserId,
        OutletId = record.OutletId,
        ShiftNumber = record.ShiftNumber,
        OpeningCashAmount = record.OpeningCashAmount,
        ExpectedCashAmount = record.ExpectedCashAmount,
        CountedCashAmount = record.CountedCashAmount,
        VarianceAmount = record.VarianceAmount,
        PlannedStartLocalTime = FormatLocalTime(record.PlannedStartLocalTime),
        PlannedEndLocalTime = FormatLocalTime(record.PlannedEndLocalTime),
        PlannedEndOnUtc = record.PlannedEndOnUtc,
        GraceMinutesAfterEnd = record.GraceMinutesAfterEnd,
        IsOverdue = record.IsOverdue,
        OverdueOnUtc = record.OverdueOnUtc,
        OverdueReason = record.OverdueReason,
        ShiftStatus = record.ShiftStatus
    };

    private static TimeSpan? ParseOptionalLocalTime(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (TimeSpan.TryParse(value.Trim(), out var parsed) && parsed >= TimeSpan.Zero && parsed < TimeSpan.FromDays(1))
        {
            return new TimeSpan(parsed.Hours, parsed.Minutes, 0);
        }

        throw new FinanceValidationException("Planned shift time is invalid.", new()
        {
            [fieldName] = ["Time must be a valid local time."]
        });
    }

    private static string? FormatLocalTime(TimeSpan? value) =>
        value.HasValue ? value.Value.ToString(@"hh\:mm") : null;

    private async Task<TimeZoneInfo> ResolveHotelTimeZoneAsync(Guid hotelId, CancellationToken cancellationToken)
    {
        var hotelTimeZoneId = await _repository.GetHotelTimeZoneCodeAsync(hotelId, cancellationToken);
        return ResolveTimeZone(string.IsNullOrWhiteSpace(hotelTimeZoneId) ? _options.TimeZoneId : hotelTimeZoneId);
    }

    private static DateTime CalculatePlannedEndOnUtc(DateTime startedOnUtc, TimeSpan plannedStart, TimeSpan plannedEnd, TimeZoneInfo timeZone)
    {
        var utcStart = DateTime.SpecifyKind(startedOnUtc, DateTimeKind.Utc);
        var localStart = TimeZoneInfo.ConvertTimeFromUtc(utcStart, timeZone);
        var plannedStartDate = localStart.Date;
        var crossesMidnight = plannedEnd <= plannedStart;

        if (crossesMidnight && localStart.TimeOfDay <= plannedEnd)
        {
            plannedStartDate = plannedStartDate.AddDays(-1);
        }

        var plannedEndDate = crossesMidnight ? plannedStartDate.AddDays(1) : plannedStartDate;
        var plannedEndLocal = DateTime.SpecifyKind(plannedEndDate.Add(plannedEnd), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(plannedEndLocal, timeZone);
    }

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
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

public sealed class CashierShiftOptions
{
    public string TimeZoneId { get; set; } = "India Standard Time";
    public int DefaultGraceMinutesAfterEnd { get; set; } = 30;
}
