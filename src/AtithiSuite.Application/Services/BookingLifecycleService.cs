using AtithiSuite.Application.Caching;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IBookingLifecycleService
{
    Task<CancellationQuoteResponse> QuoteCancellationAsync(Guid bookingId, CancellationQuoteRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<CancelBookingResponse> CancelAsync(Guid bookingId, CancelBookingRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<NoShowCandidatesResponse> GetNoShowCandidatesAsync(Guid hotelId, DateOnly selectedDate, Guid actorId, CancellationToken cancellationToken = default);
    Task<NoShowQuoteResponse> QuoteNoShowAsync(Guid bookingId, NoShowQuoteRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<MarkNoShowResponse> MarkNoShowAsync(Guid bookingId, MarkNoShowRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class BookingLifecycleService : IBookingLifecycleService
{
    private static readonly HashSet<string> CancellableStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Draft", "Hold", "PendingPayment", "Confirmed"
    };

    private readonly IBookingLifecycleRepository _repository;
    private readonly ILogger<BookingLifecycleService> _logger;
    private readonly IAuditLogService? _auditLogService;
    private readonly IReportLabelLocalizationService _labels;
    private readonly IOtaAriSyncService? _otaAriSyncService;

    public BookingLifecycleService(
        IBookingLifecycleRepository repository,
        ILogger<BookingLifecycleService> logger,
        IAuditLogService? auditLogService = null,
        IReportLabelLocalizationService? labels = null,
        IOtaAriSyncService? otaAriSyncService = null)
    {
        _repository = repository;
        _logger = logger;
        _auditLogService = auditLogService;
        _labels = labels ?? new ReportLabelLocalizationService();
        _otaAriSyncService = otaAriSyncService;
    }

    public async Task<CancellationQuoteResponse> QuoteCancellationAsync(Guid bookingId, CancellationQuoteRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var reason = RequireText(request.CancellationReason, "cancellationReason", "Cancellation reason is required.");
        var booking = await GetBookingAsync(bookingId, cancellationToken);
        EnsureCancellable(booking.BookingStatus);
        var calculation = Calculate(booking, isNoShow: false, request.CancelledOnUtc ?? DateTime.UtcNow);

        _logger.LogInformation("Cancellation quote requested for booking {BookingId} by {ActorId}", bookingId, actorId);
        return MapCancellationQuote(booking, calculation, reason);
    }

    public async Task<CancelBookingResponse> CancelAsync(Guid bookingId, CancelBookingRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        _ = CacheSafety.AuthoritativeSourceMessage("BookingLifecycle.CancelAsync");
        var reason = RequireText(request.CancellationReason, "cancellationReason", "Cancellation reason is required.");
        var rowVersion = DecodeRowVersion(request.RowVersion, "rowVersion");
        var booking = await GetBookingAsync(bookingId, cancellationToken);
        EnsureCancellable(booking.BookingStatus);
        var calculation = Calculate(booking, isNoShow: false, DateTime.UtcNow);

        var result = await _repository.CancelAsync(new BookingCancellationCommand
        {
            BookingId = bookingId,
            ActorId = actorId,
            RowVersion = rowVersion,
            CancellationReason = reason,
            CancellationRemarks = NormalizeOptional(request.CancellationRemarks),
            CancellationPolicyId = calculation.PolicyId,
            CancellationCharge = calculation.ChargeAmount,
            RefundDueAmount = calculation.RefundDueAmount,
            BalanceToCollect = calculation.BalanceToCollect
        }, cancellationToken);

        if (result is null) throw new BookingLifecycleNotFoundException("Booking was not found.");
        if (result.Conflict) throw new BookingLifecycleConflictException(result.Message ?? "Booking was updated by another user.");

        _logger.LogInformation("Booking {BookingId} cancelled by {ActorId}", bookingId, actorId);
        await AuditLogWriter.WriteAsync(_auditLogService, "Booking", AuditLogWriter.StatusChange, actorId, booking.HotelId, bookingId, oldValue: new
        {
            booking.BookingStatus,
            booking.PaymentStatus,
            booking.PaidAmount,
            booking.BalanceAmount
        }, newValue: new
        {
            result.BookingStatus,
            result.PaymentStatus,
            result.CancellationCharge,
            result.RefundDueAmount,
            result.BalanceToCollect,
            result.InventoryReleased,
            Reason = reason
        }, cancellationToken: cancellationToken);

        await QueueOtaSyncQuietlyAsync(booking.HotelId, "BookingCancellation", bookingId, actorId, cancellationToken);

        return new CancelBookingResponse
        {
            BookingId = result.BookingId,
            BookingNumber = result.BookingNumber,
            BookingStatus = result.BookingStatus,
            PaymentStatus = result.PaymentStatus,
            GrandTotalAmount = result.GrandTotalAmount,
            PaidAmount = result.PaidAmount,
            CancellationCharge = result.CancellationCharge,
            RefundDueAmount = result.RefundDueAmount,
            BalanceToCollect = result.BalanceToCollect,
            InventoryReleased = result.InventoryReleased,
            CancelledOnUtc = result.CancelledOnUtc,
            StatusHistoryId = result.StatusHistoryId,
            SnapshotId = result.SnapshotId,
            RowVersion = EncodeRowVersion(result.RowVersion)
        };
    }

    public async Task<NoShowCandidatesResponse> GetNoShowCandidatesAsync(Guid hotelId, DateOnly selectedDate, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw new BookingLifecycleValidationException("Hotel is required.", Error("hotelId", "Hotel is required."));
        if (selectedDate == default) throw new BookingLifecycleValidationException("Date is required.", Error("date", "Date is required."));

        var rows = await _repository.GetNoShowCandidatesAsync(hotelId, selectedDate, cancellationToken);
        return new NoShowCandidatesResponse
        {
            HotelId = hotelId,
            SelectedDate = selectedDate,
            Items = rows.Select(row => new NoShowCandidateResponse
            {
                BookingId = row.BookingId,
                BookingNumber = row.BookingNumber,
                GuestName = row.GuestName,
                MobileNumber = row.MobileNumber,
                CheckInDate = row.CheckInDate,
                CheckoutDate = row.CheckoutDate,
                ExpectedArrivalTime = row.ExpectedArrivalTime,
                PaymentStatus = row.PaymentStatus,
                BookingStatus = row.BookingStatus,
                PaidAmount = row.PaidAmount,
                BalanceAmount = row.BalanceAmount,
                RowVersion = EncodeRowVersion(row.RowVersion)
            }).ToList()
        };
    }

    public async Task<NoShowQuoteResponse> QuoteNoShowAsync(Guid bookingId, NoShowQuoteRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var booking = await GetBookingAsync(bookingId, cancellationToken);
        EnsureNoShowAllowed(booking);
        var calculation = Calculate(booking, isNoShow: true, request.MarkedOnUtc ?? DateTime.UtcNow);

        _logger.LogInformation("No-show quote requested for booking {BookingId} by {ActorId}", bookingId, actorId);
        return MapNoShowQuote(booking, calculation);
    }

    public async Task<MarkNoShowResponse> MarkNoShowAsync(Guid bookingId, MarkNoShowRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        _ = CacheSafety.AuthoritativeSourceMessage("BookingLifecycle.MarkNoShowAsync");
        var reason = RequireText(request.NoShowReason ?? request.NoShowRemarks, "noShowReason", "No-show reason is required.");
        var rowVersion = DecodeRowVersion(request.RowVersion, "rowVersion");
        var booking = await GetBookingAsync(bookingId, cancellationToken);
        EnsureNoShowAllowed(booking);
        var calculation = Calculate(booking, isNoShow: true, DateTime.UtcNow);

        var result = await _repository.MarkNoShowAsync(new BookingNoShowCommand
        {
            BookingId = bookingId,
            ActorId = actorId,
            RowVersion = rowVersion,
            NoShowReason = reason,
            NoShowRemarks = NormalizeOptional(request.NoShowRemarks),
            NoShowPolicyId = calculation.PolicyId,
            NoShowCharge = calculation.ChargeAmount,
            RefundDueAmount = calculation.RefundDueAmount,
            BalanceToCollect = calculation.BalanceToCollect
        }, cancellationToken);

        if (result is null) throw new BookingLifecycleNotFoundException("Booking was not found.");
        if (result.Conflict) throw new BookingLifecycleConflictException(result.Message ?? "Booking was updated by another user.");

        _logger.LogInformation("Booking {BookingId} marked no-show by {ActorId}", bookingId, actorId);
        await AuditLogWriter.WriteAsync(_auditLogService, "Booking", AuditLogWriter.StatusChange, actorId, booking.HotelId, bookingId, oldValue: new
        {
            booking.BookingStatus,
            booking.PaymentStatus,
            booking.PaidAmount,
            booking.BalanceAmount
        }, newValue: new
        {
            result.BookingStatus,
            result.PaymentStatus,
            result.NoShowCharge,
            result.RefundDueAmount,
            result.BalanceToCollect,
            result.InventoryReleased,
            Reason = reason
        }, cancellationToken: cancellationToken);

        await QueueOtaSyncQuietlyAsync(booking.HotelId, "BookingNoShow", bookingId, actorId, cancellationToken);

        return new MarkNoShowResponse
        {
            BookingId = result.BookingId,
            BookingNumber = result.BookingNumber,
            BookingStatus = result.BookingStatus,
            PaymentStatus = result.PaymentStatus,
            GrandTotalAmount = result.GrandTotalAmount,
            PaidAmount = result.PaidAmount,
            NoShowCharge = result.NoShowCharge,
            RefundDueAmount = result.RefundDueAmount,
            BalanceToCollect = result.BalanceToCollect,
            InventoryReleased = result.InventoryReleased,
            MarkedOnUtc = result.MarkedOnUtc,
            StatusHistoryId = result.StatusHistoryId,
            SnapshotId = result.SnapshotId,
            RowVersion = EncodeRowVersion(result.RowVersion)
        };
    }

    private async Task<BookingLifecycleQuoteRecord> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        if (bookingId == Guid.Empty) throw new BookingLifecycleValidationException("Booking id is required.", Error("bookingId", "Booking id is required."));
        var booking = await _repository.GetQuoteBaseAsync(bookingId, cancellationToken);
        return booking ?? throw new BookingLifecycleNotFoundException("Booking was not found.");
    }

    private void EnsureCancellable(string status)
    {
        if (!CancellableStatuses.Contains(status))
        {
            throw new BookingLifecycleValidationException(
                _labels.Message("booking.cancellationNotAllowed", $"Booking status '{status}' does not allow cancellation."),
                Error("bookingStatus", _labels.Message("booking.cancellationNotAllowed", "Booking status does not allow cancellation.")));
        }
    }

    private void EnsureNoShowAllowed(BookingLifecycleQuoteRecord booking)
    {
        if (!booking.BookingStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase))
        {
            throw new BookingLifecycleValidationException(
                _labels.Message("booking.noShowConfirmedOnly", "Only confirmed bookings can be marked no-show."),
                Error("bookingStatus", _labels.Message("booking.noShowConfirmedOnly", "Only confirmed bookings can be marked no-show.")));
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (booking.CheckInDate > today)
        {
            throw new BookingLifecycleValidationException(
                _labels.Message("booking.noShowFutureNotAllowed", "Future bookings cannot be marked no-show."),
                Error("checkInDate", _labels.Message("booking.noShowFutureNotAllowed", "Check-in date must be today or past.")));
        }
    }

    private static LifecycleCalculation Calculate(BookingLifecycleQuoteRecord booking, bool isNoShow, DateTime actionOnUtc)
    {
        var policyId = isNoShow
            ? booking.NoShowPolicyId ?? booking.RatePlanNoShowPolicyId ?? booking.DefaultNoShowPolicyId ?? booking.PolicyId
            : booking.CancellationPolicyId ?? booking.RatePlanCancellationPolicyId ?? booking.DefaultCancellationPolicyId ?? booking.PolicyId;

        var policyName = isNoShow
            ? booking.NoShowPolicyName ?? booking.PolicyName
            : booking.CancellationPolicyName ?? booking.PolicyName;
        var policyStatus = isNoShow
            ? booking.NoShowPolicyStatus ?? booking.PolicyStatus
            : booking.CancellationPolicyStatus ?? booking.PolicyStatus;

        if (!policyId.HasValue || string.IsNullOrWhiteSpace(policyName))
        {
            throw new BookingLifecycleValidationException("Cancellation/no-show policy is not available.", Error("policy", "Policy is required."));
        }

        if (!string.IsNullOrWhiteSpace(policyStatus) && !policyStatus.Equals("Active", StringComparison.OrdinalIgnoreCase))
        {
            throw new BookingLifecycleValidationException("Cancellation/no-show policy is not active.", Error("policy", "Policy must be active."));
        }

        var charge = isNoShow
            ? ChargeFromPolicy(booking.NoShowChargeType, booking.NoShowChargeValue, booking.GrandTotalAmount, booking)
            : CancellationCharge(booking, actionOnUtc);

        if (!booking.RefundAllowed)
        {
            charge = Math.Max(charge, booking.PaidAmount);
        }

        charge = Money(Math.Min(charge, booking.GrandTotalAmount));
        var refundDue = Money(Math.Max(0m, booking.PaidAmount - charge));
        var balanceToCollect = Money(Math.Max(0m, charge - booking.PaidAmount));

        return new LifecycleCalculation(policyId, policyName ?? string.Empty, charge, refundDue, balanceToCollect);
    }

    private static decimal CancellationCharge(BookingLifecycleQuoteRecord booking, DateTime actionOnUtc)
    {
        if (booking.FreeCancellationBeforeHours > 0)
        {
            var freeUntil = booking.CheckInDate.ToDateTime(TimeOnly.MinValue).AddHours(-booking.FreeCancellationBeforeHours);
            if (actionOnUtc < freeUntil)
            {
                return 0m;
            }
        }

        return ChargeFromPolicy(booking.CancellationChargeType, booking.CancellationChargeValue, booking.GrandTotalAmount, booking);
    }

    private static decimal ChargeFromPolicy(string? chargeType, decimal chargeValue, decimal grandTotal, BookingLifecycleQuoteRecord booking)
    {
        if (string.IsNullOrWhiteSpace(chargeType) || chargeType.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            return 0m;
        }

        if (chargeType.Equals("Flat", StringComparison.OrdinalIgnoreCase))
        {
            return Money(chargeValue);
        }

        if (chargeType.Equals("Percentage", StringComparison.OrdinalIgnoreCase))
        {
            return Money(grandTotal * chargeValue / 100m);
        }

        if (chargeType.Equals("OneNight", StringComparison.OrdinalIgnoreCase) || chargeType.Equals("OneNightCharge", StringComparison.OrdinalIgnoreCase))
        {
            var nights = Math.Max(1, booking.CheckoutDate.DayNumber - booking.CheckInDate.DayNumber);
            return Money(grandTotal / nights);
        }

        return 0m;
    }

    private static CancellationQuoteResponse MapCancellationQuote(BookingLifecycleQuoteRecord booking, LifecycleCalculation calculation, string reason) => new()
    {
        BookingId = booking.BookingId,
        BookingNumber = booking.BookingNumber,
        GuestName = booking.GuestName,
        CheckInDate = booking.CheckInDate,
        CheckoutDate = booking.CheckoutDate,
        BookingStatus = booking.BookingStatus,
        PaymentStatus = booking.PaymentStatus,
        GrandTotalAmount = booking.GrandTotalAmount,
        PaidAmount = booking.PaidAmount,
        CancellationCharge = calculation.ChargeAmount,
        RefundDueAmount = calculation.RefundDueAmount,
        BalanceToCollect = calculation.BalanceToCollect,
        InventoryWillBeReleased = booking.BookingStatus.Equals("Confirmed", StringComparison.OrdinalIgnoreCase),
        PolicyId = calculation.PolicyId,
        PolicyName = calculation.PolicyName,
        RowVersion = EncodeRowVersion(booking.RowVersion),
        Warnings = string.IsNullOrWhiteSpace(reason) ? ["Cancellation reason is required before confirm."] : []
    };

    private static NoShowQuoteResponse MapNoShowQuote(BookingLifecycleQuoteRecord booking, LifecycleCalculation calculation) => new()
    {
        BookingId = booking.BookingId,
        BookingNumber = booking.BookingNumber,
        GuestName = booking.GuestName,
        CheckInDate = booking.CheckInDate,
        CheckoutDate = booking.CheckoutDate,
        BookingStatus = booking.BookingStatus,
        PaymentStatus = booking.PaymentStatus,
        GrandTotalAmount = booking.GrandTotalAmount,
        PaidAmount = booking.PaidAmount,
        NoShowCharge = calculation.ChargeAmount,
        RefundDueAmount = calculation.RefundDueAmount,
        BalanceToCollect = calculation.BalanceToCollect,
        InventoryWillBeReleased = true,
        PolicyId = calculation.PolicyId,
        PolicyName = calculation.PolicyName,
        RowVersion = EncodeRowVersion(booking.RowVersion)
    };

    private static string RequireText(string? value, string field, string message)
    {
        var normalized = NormalizeOptional(value);
        if (normalized is null)
        {
            throw new BookingLifecycleValidationException(message, Error(field, message));
        }

        return normalized;
    }

    private static byte[] DecodeRowVersion(string? rowVersion, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            throw new BookingLifecycleValidationException("RowVersion is required.", Error(fieldName, "RowVersion is required."));
        }

        try
        {
            return Convert.FromBase64String(rowVersion);
        }
        catch (FormatException)
        {
            throw new BookingLifecycleValidationException("RowVersion is invalid.", Error(fieldName, "RowVersion must be a base64 value."));
        }
    }

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string EncodeRowVersion(byte[] rowVersion) => rowVersion.Length == 0 ? string.Empty : Convert.ToBase64String(rowVersion);
    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };

    private async Task QueueOtaSyncQuietlyAsync(Guid hotelId, string relatedEntityType, Guid relatedEntityId, Guid actorId, CancellationToken cancellationToken)
    {
        if (_otaAriSyncService is null)
        {
            return;
        }

        try
        {
            await _otaAriSyncService.QueuePostCommitAriSyncAsync(hotelId, relatedEntityType, relatedEntityId, actorId, cancellationToken);
        }
        catch
        {
            // OTA queue hooks should never hide the completed booking lifecycle action.
        }
    }

    private sealed record LifecycleCalculation(int? PolicyId, string PolicyName, decimal ChargeAmount, decimal RefundDueAmount, decimal BalanceToCollect);
}

public sealed class BookingLifecycleValidationException : Exception
{
    public BookingLifecycleValidationException(string message, IDictionary<string, string[]>? errors = null)
        : base(message) => Errors = errors ?? new Dictionary<string, string[]>();

    public IDictionary<string, string[]> Errors { get; }
}

public sealed class BookingLifecycleNotFoundException : Exception
{
    public BookingLifecycleNotFoundException(string message) : base(message)
    {
    }
}

public sealed class BookingLifecycleConflictException : Exception
{
    public BookingLifecycleConflictException(string message) : base(message)
    {
    }
}
