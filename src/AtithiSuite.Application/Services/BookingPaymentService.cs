using AtithiSuite.Application.Caching;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IBookingPaymentService
{
    Task<PaymentSummaryResponse> GetPaymentSummaryAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPaymentsResponse> GetBookingPaymentsAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPaymentApiResponse<CollectPaymentResponse>> CollectPaymentAsync(Guid bookingId, CollectPaymentRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<PaymentReceiptResponse> GetReceiptAsync(Guid paymentId, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPaymentDueListResponse> GetBookingsDueAsync(Guid hotelId, BookingPaymentDueFilter filter, Guid actorId, CancellationToken cancellationToken = default);
    Task<RefundDueListResponse> GetRefundsDueAsync(Guid hotelId, RefundDueFilter filter, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPaymentApiResponse<ProcessRefundResponse>> ProcessRefundAsync(Guid bookingId, ProcessRefundRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingRefundsResponse> GetBookingRefundsAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default);
    Task<PaymentHistoryResponse> GetPaymentHistoryAsync(Guid hotelId, PaymentHistoryFilter filter, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingPaymentApiResponse<object>> SendReceiptAsync(Guid paymentId, SendReceiptRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class BookingPaymentService : IBookingPaymentService
{
    private static readonly HashSet<string> CollectPaymentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Advance", "BookingPayment", "BalancePayment", "Deposit", "Adjustment"
    };

    private static readonly HashSet<string> PaymentModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Cash", "Card", "UPI", "BankTransfer", "PaymentGateway", "PayAtHotel", "CorporateCredit", "TravelAgentCredit"
    };

    private static readonly HashSet<string> DigitalReferenceRequiredModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Card", "UPI", "BankTransfer", "PaymentGateway"
    };

    private static readonly HashSet<string> NormalCollectionStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Confirmed", "PendingPayment", "Hold", "CheckedIn"
    };

    private readonly IBookingPaymentRepository _repository;
    private readonly ILogger<BookingPaymentService> _logger;
    private readonly IAuditLogService? _auditLogService;
    private readonly IFileAssetService? _fileAssets;
    private readonly IReportLabelLocalizationService _labels;
    private readonly INotificationEventPublisher? _notificationPublisher;

    public BookingPaymentService(
        IBookingPaymentRepository repository,
        ILogger<BookingPaymentService> logger,
        IAuditLogService? auditLogService = null,
        IFileAssetService? fileAssets = null,
        IReportLabelLocalizationService? labels = null,
        INotificationEventPublisher? notificationPublisher = null)
    {
        _repository = repository;
        _logger = logger;
        _auditLogService = auditLogService;
        _fileAssets = fileAssets;
        _labels = labels ?? new ReportLabelLocalizationService();
        _notificationPublisher = notificationPublisher;
    }

    public async Task<PaymentSummaryResponse> GetPaymentSummaryAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw new BookingPaymentValidationException("Booking id is required.", Error("bookingId", "Booking id is required."));
        var record = await _repository.GetPaymentSummaryAsync(bookingId, cancellationToken);
        return record is null ? throw new BookingPaymentNotFoundException("Booking was not found.") : Map(record);
    }

    public async Task<BookingPaymentsResponse> GetBookingPaymentsAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw new BookingPaymentValidationException("Booking id is required.", Error("bookingId", "Booking id is required."));
        return new BookingPaymentsResponse
        {
            BookingId = bookingId,
            Items = (await _repository.GetBookingPaymentsAsync(bookingId, cancellationToken)).Select(Map).ToList()
        };
    }

    public async Task<BookingPaymentApiResponse<CollectPaymentResponse>> CollectPaymentAsync(Guid bookingId, CollectPaymentRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        _ = CacheSafety.AuthoritativeSourceMessage("BookingPayment.CollectPaymentAsync");
        var summary = await GetPaymentSummaryAsync(bookingId, actorId, cancellationToken);
        var errors = new Dictionary<string, string[]>();
        var paymentType = Normalize(request.PaymentType);
        var paymentMode = Normalize(request.PaymentMode);
        var currencyCode = Normalize(request.CurrencyCode);

        if (string.IsNullOrWhiteSpace(paymentType) || !CollectPaymentTypes.Contains(paymentType)) errors["paymentType"] = ["Payment type is not supported."];
        if (request.PaymentMethodId <= 0) errors["paymentMethodId"] = ["Payment method is required."];
        if (string.IsNullOrWhiteSpace(paymentMode) || !PaymentModes.Contains(paymentMode)) errors["paymentMode"] = ["Payment mode is not supported."];
        if (request.PaymentAmount <= 0) errors["paymentAmount"] = ["Payment amount must be greater than zero."];
        if (!string.Equals(currencyCode, summary.CurrencyCode, StringComparison.OrdinalIgnoreCase)) errors["currencyCode"] = ["Currency must match booking currency."];
        if (RequiresTransactionReference(paymentMode) && string.IsNullOrWhiteSpace(request.TransactionReference)) errors["transactionReference"] = ["Transaction reference is required for this payment mode."];
        if (!CanCollectForStatus(summary.BookingStatus, summary.BalanceAmount)) errors["bookingStatus"] = ["Booking status does not allow payment collection."];
        if (request.PaymentAmount > summary.BalanceAmount && summary.BalanceAmount > 0) errors["paymentAmount"] = ["Payment amount cannot exceed balance amount."];

        var rowVersion = DecodeRowVersion(request.BookingRowVersion, "bookingRowVersion", errors, required: !string.IsNullOrWhiteSpace(summary.RowVersion));
        if (errors.Count > 0) throw new BookingPaymentValidationException("Payment request is invalid.", errors);

        CollectPaymentResult? result;
        try
        {
            result = await _repository.CollectPaymentAsync(new CollectPaymentCommand
            {
                BookingId = bookingId,
                ActorId = actorId,
                RowVersion = rowVersion,
                PaymentType = paymentType,
                PaymentMethodId = request.PaymentMethodId,
                PaymentMode = paymentMode,
                PaymentAmount = Money(request.PaymentAmount),
                CurrencyCode = currencyCode,
                LanguageCode = LocalizationService.NormalizeLanguageCode(request.LanguageCode),
                TransactionReference = NormalizeOptional(request.TransactionReference),
                GatewayTransactionId = NormalizeOptional(request.GatewayTransactionId),
                PaidOnUtc = request.PaidOnUtc ?? DateTime.UtcNow,
                Remarks = NormalizeOptional(request.Remarks),
                IdempotencyKey = NormalizeOptional(request.IdempotencyKey)
            }, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            await PublishPaymentFailedNotificationAsync(summary, bookingId, actorId, ex.Message, cancellationToken);
            throw;
        }

        if (result is null)
        {
            await PublishPaymentFailedNotificationAsync(summary, bookingId, actorId, "Booking was not found.", cancellationToken);
            throw new BookingPaymentNotFoundException("Booking was not found.");
        }

        if (result.Conflict)
        {
            var message = result.Message ?? "Booking was updated by another user.";
            await PublishPaymentFailedNotificationAsync(summary, bookingId, actorId, message, cancellationToken);
            throw new BookingPaymentConflictException(message);
        }

        _logger.LogInformation("Payment collected for booking {BookingId} by {ActorId}", bookingId, actorId);
        await AuditLogWriter.WriteAsync(_auditLogService, "BookingPayment", AuditLogWriter.Payment, actorId, summary.HotelId, result.PaymentId, oldValue: new
        {
            summary.BookingId,
            summary.PaymentStatus,
            summary.PaidAmount,
            summary.BalanceAmount
        }, newValue: new
        {
            result.PaymentId,
            result.ReceiptNumber,
            request.PaymentType,
            request.PaymentAmount,
            result.PaidAmount,
            result.BalanceAmount,
            result.PaymentStatus
        }, cancellationToken: cancellationToken);
        await PublishPaymentNotificationAsync(summary, result, actorId, cancellationToken);

        return new BookingPaymentApiResponse<CollectPaymentResponse>
        {
            Success = true,
            Message = _labels.Message("payment.collected", "Payment collected successfully.", request.LanguageCode),
            Data = Map(result)
        };
    }

    public async Task<PaymentReceiptResponse> GetReceiptAsync(Guid paymentId, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (paymentId == Guid.Empty) throw new BookingPaymentValidationException("Payment id is required.", Error("paymentId", "Payment id is required."));
        var record = await _repository.GetReceiptAsync(paymentId, cancellationToken);
        if (record is null) throw new BookingPaymentNotFoundException("Payment was not found.");

        var receipt = MapReceipt(record);
        receipt.DownloadUrl = _fileAssets?.BuildSecureDownloadUrl(paymentId, "Receipt");
        return receipt;
    }

    public async Task<BookingPaymentDueListResponse> GetBookingsDueAsync(Guid hotelId, BookingPaymentDueFilter filter, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw new BookingPaymentValidationException("Hotel is required.", Error("hotelId", "Hotel is required."));
        var command = new BookingPaymentDueCommand
        {
            HotelId = hotelId,
            BookingStatus = NormalizeOptional(filter.BookingStatus),
            PaymentStatus = NormalizeOptional(filter.PaymentStatus),
            CheckInFrom = filter.CheckInFrom,
            CheckInTo = filter.CheckInTo,
            Search = NormalizeOptional(filter.Search),
            Page = Page(filter.Page),
            PageSize = PageSize(filter.PageSize)
        };

        var result = await _repository.GetBookingsDueAsync(command, cancellationToken);
        return new BookingPaymentDueListResponse
        {
            HotelId = hotelId,
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount
        };
    }

    public async Task<RefundDueListResponse> GetRefundsDueAsync(Guid hotelId, RefundDueFilter filter, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw new BookingPaymentValidationException("Hotel is required.", Error("hotelId", "Hotel is required."));
        var command = new RefundDueCommand
        {
            HotelId = hotelId,
            BookingStatus = NormalizeOptional(filter.BookingStatus),
            Search = NormalizeOptional(filter.Search),
            Page = Page(filter.Page),
            PageSize = PageSize(filter.PageSize),
            CancellationFrom = filter.CancellationFrom,
            CancellationTo = filter.CancellationTo,
            NoShowFrom = filter.NoShowFrom,
            NoShowTo = filter.NoShowTo
        };
        var result = await _repository.GetRefundsDueAsync(command, cancellationToken);
        return new RefundDueListResponse { HotelId = hotelId, Items = result.Items.Select(Map).ToList(), TotalCount = result.TotalCount };
    }

    public async Task<BookingPaymentApiResponse<ProcessRefundResponse>> ProcessRefundAsync(Guid bookingId, ProcessRefundRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        _ = CacheSafety.AuthoritativeSourceMessage("BookingPayment.ProcessRefundAsync");
        var summary = await GetPaymentSummaryAsync(bookingId, actorId, cancellationToken);
        var errors = new Dictionary<string, string[]>();
        var paymentMode = Normalize(request.PaymentMode);
        var currencyCode = Normalize(request.CurrencyCode);
        var remarks = NormalizeOptional(request.Remarks);

        if (request.RefundMethodId <= 0) errors["refundMethodId"] = ["Refund method is required."];
        if (string.IsNullOrWhiteSpace(paymentMode) || !PaymentModes.Contains(paymentMode)) errors["paymentMode"] = ["Payment mode is not supported."];
        if (request.RefundAmount <= 0) errors["refundAmount"] = ["Refund amount must be greater than zero."];
        if (request.RefundAmount > summary.RefundDueAmount) errors["refundAmount"] = ["Refund amount cannot exceed refund due amount."];
        if (summary.RefundDueAmount <= 0) errors["refundDueAmount"] = ["Booking has no refund due."];
        if (!string.Equals(currencyCode, summary.CurrencyCode, StringComparison.OrdinalIgnoreCase)) errors["currencyCode"] = ["Currency must match booking currency."];
        if (RequiresTransactionReference(paymentMode) && string.IsNullOrWhiteSpace(request.TransactionReference)) errors["transactionReference"] = ["Transaction reference is required for this refund mode."];
        if (remarks is null) errors["remarks"] = ["Refund reason is required."];

        var rowVersion = DecodeRowVersion(request.BookingRowVersion, "bookingRowVersion", errors, required: !string.IsNullOrWhiteSpace(summary.RowVersion));
        if (errors.Count > 0) throw new BookingPaymentValidationException("Refund request is invalid.", errors);

        var result = await _repository.ProcessRefundAsync(new ProcessRefundCommand
        {
            BookingId = bookingId,
            ActorId = actorId,
            RowVersion = rowVersion,
            RefundMethodId = request.RefundMethodId,
            PaymentMode = paymentMode,
            RefundAmount = Money(request.RefundAmount),
            CurrencyCode = currencyCode,
            TransactionReference = NormalizeOptional(request.TransactionReference),
            GatewayTransactionId = NormalizeOptional(request.GatewayTransactionId),
            Remarks = remarks,
            IdempotencyKey = NormalizeOptional(request.IdempotencyKey)
        }, cancellationToken);

        if (result is null) throw new BookingPaymentNotFoundException("Booking was not found.");
        if (result.Conflict) throw new BookingPaymentConflictException(result.Message ?? "Booking was updated by another user.");

        _logger.LogInformation("Refund processed for booking {BookingId} by {ActorId}", bookingId, actorId);
        await AuditLogWriter.WriteAsync(_auditLogService, "BookingPayment", AuditLogWriter.Refund, actorId, summary.HotelId, result.PaymentId, oldValue: new
        {
            summary.BookingId,
            summary.PaymentStatus,
            summary.RefundDueAmount
        }, newValue: new
        {
            result.PaymentId,
            result.RefundReceiptNumber,
            request.RefundAmount,
            result.RefundDueAmount,
            result.PaymentStatus,
            Reason = remarks
        }, cancellationToken: cancellationToken);

        return new BookingPaymentApiResponse<ProcessRefundResponse>
        {
            Success = true,
            Message = _labels.Message("refund.processed", "Refund processed successfully."),
            Data = Map(result)
        };
    }

    public async Task<BookingRefundsResponse> GetBookingRefundsAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw new BookingPaymentValidationException("Booking id is required.", Error("bookingId", "Booking id is required."));
        return new BookingRefundsResponse
        {
            BookingId = bookingId,
            Items = (await _repository.GetBookingRefundsAsync(bookingId, cancellationToken)).Select(Map).ToList()
        };
    }

    public async Task<PaymentHistoryResponse> GetPaymentHistoryAsync(Guid hotelId, PaymentHistoryFilter filter, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw new BookingPaymentValidationException("Hotel is required.", Error("hotelId", "Hotel is required."));
        var command = new PaymentHistoryCommand
        {
            HotelId = hotelId,
            DateFrom = filter.DateFrom,
            DateTo = filter.DateTo,
            PaymentType = NormalizeOptional(filter.PaymentType),
            PaymentMethodId = filter.PaymentMethodId,
            PaymentStatus = NormalizeOptional(filter.PaymentStatus),
            PaymentDirection = NormalizeOptional(filter.PaymentDirection),
            BookingNumber = NormalizeOptional(filter.BookingNumber),
            GuestName = NormalizeOptional(filter.GuestName),
            MobileNumber = NormalizeOptional(filter.MobileNumber),
            ReceiptNumber = NormalizeOptional(filter.ReceiptNumber),
            TransactionReference = NormalizeOptional(filter.TransactionReference),
            Page = Page(filter.Page),
            PageSize = PageSize(filter.PageSize)
        };
        var result = await _repository.GetPaymentHistoryAsync(command, cancellationToken);
        return new PaymentHistoryResponse { HotelId = hotelId, Items = result.Items.Select(Map).ToList(), TotalCount = result.TotalCount };
    }

    public async Task<BookingPaymentApiResponse<object>> SendReceiptAsync(Guid paymentId, SendReceiptRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (paymentId == Guid.Empty) throw new BookingPaymentValidationException("Payment id is required.", Error("paymentId", "Payment id is required."));
        if (string.IsNullOrWhiteSpace(request.Channel)) throw new BookingPaymentValidationException("Receipt channel is required.", Error("channel", "Receipt channel is required."));
        if (string.IsNullOrWhiteSpace(request.Recipient)) throw new BookingPaymentValidationException("Recipient is required.", Error("recipient", "Recipient is required."));

        await AuditLogWriter.WriteAsync(_auditLogService, "BookingPayment", AuditLogWriter.Print, actorId, entityId: paymentId, newValue: new { paymentId, request.Channel, request.Recipient }, cancellationToken: cancellationToken);
        return new BookingPaymentApiResponse<object>
        {
            Success = true,
            Message = _labels.Message("receipt.sendAccepted", "Receipt send request accepted."),
            Data = new { paymentId, request.Channel, request.Recipient }
        };
    }

    public static bool RequiresTransactionReference(string? paymentMode) =>
        !string.IsNullOrWhiteSpace(paymentMode) && DigitalReferenceRequiredModes.Contains(paymentMode.Trim());

    public static string DeriveBookingPaymentStatus(decimal paidAmount, decimal grandTotalAmount, decimal refundDueAmount)
    {
        if (refundDueAmount > 0) return "RefundDue";
        if (paidAmount <= 0) return "Unpaid";
        return paidAmount < grandTotalAmount ? "PartiallyPaid" : "Paid";
    }

    private static bool CanCollectForStatus(string bookingStatus, decimal balanceAmount) =>
        NormalCollectionStatuses.Contains(bookingStatus) ||
        (balanceAmount > 0 && (bookingStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) || bookingStatus.Equals("NoShow", StringComparison.OrdinalIgnoreCase)));

    private static byte[] DecodeRowVersion(string? rowVersion, string fieldName, Dictionary<string, string[]> errors, bool required = true)
    {
        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            if (required) errors[fieldName] = ["RowVersion is required."];
            return [];
        }

        try
        {
            return Convert.FromBase64String(rowVersion);
        }
        catch (FormatException)
        {
            errors[fieldName] = ["RowVersion must be a base64 value."];
            return [];
        }
    }

    private static PaymentSummaryResponse Map(BookingPaymentSummaryRecord record) => new()
    {
        BookingId = record.BookingId,
        BookingNumber = record.BookingNumber,
        HotelId = record.HotelId,
        HotelName = record.HotelName,
        GuestName = record.GuestName,
        MobileNumber = record.MobileNumber,
        CheckInDate = record.CheckInDate,
        CheckoutDate = record.CheckoutDate,
        BookingStatus = record.BookingStatus,
        PaymentStatus = record.PaymentStatus,
        CurrencyCode = record.CurrencyCode,
        GrandTotalAmount = record.GrandTotalAmount,
        PaidAmount = record.PaidAmount,
        BalanceAmount = record.BalanceAmount,
        RefundDueAmount = record.RefundDueAmount,
        RowVersion = EncodeRowVersion(record.RowVersion)
    };

    private static CollectPaymentResponse Map(CollectPaymentResult result) => new()
    {
        PaymentId = result.PaymentId,
        ReceiptNumber = result.ReceiptNumber,
        BookingNumber = result.BookingNumber,
        LanguageCode = result.LanguageCode,
        PaidAmount = result.PaidAmount,
        BalanceAmount = result.BalanceAmount,
        RefundDueAmount = result.RefundDueAmount,
        PaymentStatus = result.PaymentStatus,
        RowVersion = EncodeRowVersion(result.RowVersion)
    };

    private static BookingPaymentHistoryItem Map(BookingPaymentHistoryRecord record) => new()
    {
        PaymentId = record.PaymentId,
        ReceiptNumber = record.ReceiptNumber,
        PaymentType = record.PaymentType,
        PaymentDirection = record.PaymentDirection,
        PaymentMethodId = record.PaymentMethodId,
        PaymentMethodName = record.PaymentMethodName,
        PaymentMode = record.PaymentMode,
        PaymentAmount = record.PaymentAmount,
        CurrencyCode = record.CurrencyCode,
        LanguageCode = record.LanguageCode,
        PaymentStatus = record.PaymentStatus,
        PaidOnUtc = record.PaidOnUtc,
        TransactionReference = record.TransactionReference,
        GatewayTransactionId = record.GatewayTransactionId,
        Remarks = record.Remarks,
        CreatedByName = record.CreatedByName
    };

    private PaymentReceiptResponse MapReceipt(PaymentReceiptRecord record) => new()
    {
        PaymentId = record.PaymentId,
        ReceiptNumber = record.ReceiptNumber ?? string.Empty,
        ReceiptType = record.PaymentType.Equals("Refund", StringComparison.OrdinalIgnoreCase)
            ? "RefundReceipt"
            : record.PaymentType.Equals("Advance", StringComparison.OrdinalIgnoreCase) ? "AdvanceReceipt" : "PaymentReceipt",
        BookingNumber = record.BookingNumber,
        GuestName = record.GuestName,
        HotelName = record.HotelName,
        LanguageCode = record.LanguageCode,
        Labels = _labels.DocumentLabels("receipt", record.LanguageCode),
        Amount = record.PaymentAmount,
        CurrencyCode = record.CurrencyCode,
        PaymentType = record.PaymentType,
        PaymentDirection = record.PaymentDirection,
        PaymentMode = record.PaymentMode,
        PaymentMethodName = record.PaymentMethodName,
        TransactionReference = record.TransactionReference,
        GatewayTransactionId = record.GatewayTransactionId,
        PaidOnUtc = record.PaidOnUtc,
        Remarks = record.Remarks,
        IsTaxInvoice = false
    };

    private static BookingPaymentDueItem Map(BookingPaymentDueRecord record) => new()
    {
        BookingId = record.BookingId,
        BookingNumber = record.BookingNumber,
        GuestName = record.GuestName,
        MobileNumber = record.MobileNumber,
        CheckInDate = record.CheckInDate,
        CheckoutDate = record.CheckoutDate,
        GrandTotalAmount = record.GrandTotalAmount,
        PaidAmount = record.PaidAmount,
        BalanceAmount = record.BalanceAmount,
        BookingStatus = record.BookingStatus,
        PaymentStatus = record.PaymentStatus,
        RowVersion = EncodeRowVersion(record.RowVersion)
    };

    private static RefundDueBooking Map(RefundDueRecord record) => new()
    {
        BookingId = record.BookingId,
        BookingNumber = record.BookingNumber,
        GuestName = record.GuestName,
        MobileNumber = record.MobileNumber,
        BookingStatus = record.BookingStatus,
        PaidAmount = record.PaidAmount,
        ChargeAmount = record.ChargeAmount,
        RefundDueAmount = record.RefundDueAmount,
        PaymentStatus = record.PaymentStatus,
        RowVersion = EncodeRowVersion(record.RowVersion)
    };

    private static ProcessRefundResponse Map(ProcessRefundResult result) => new()
    {
        PaymentId = result.PaymentId,
        RefundReceiptNumber = result.RefundReceiptNumber,
        BookingNumber = result.BookingNumber,
        RefundDueAmount = result.RefundDueAmount,
        PaymentStatus = result.PaymentStatus,
        RowVersion = EncodeRowVersion(result.RowVersion)
    };

    private static BookingRefundHistoryItem Map(BookingRefundHistoryRecord record) => new()
    {
        PaymentId = record.PaymentId,
        RefundReceiptNumber = record.RefundReceiptNumber,
        PaymentMode = record.PaymentMode,
        RefundAmount = record.RefundAmount,
        CurrencyCode = record.CurrencyCode,
        PaymentStatus = record.PaymentStatus,
        PaidOnUtc = record.PaidOnUtc,
        TransactionReference = record.TransactionReference,
        Remarks = record.Remarks
    };

    private static HotelPaymentHistoryItem Map(HotelPaymentHistoryRecord record) => new()
    {
        PaymentId = record.PaymentId,
        ReceiptNumber = record.ReceiptNumber,
        BookingNumber = record.BookingNumber,
        GuestName = record.GuestName,
        PaymentType = record.PaymentType,
        PaymentDirection = record.PaymentDirection,
        PaymentMethodName = record.PaymentMethodName,
        PaymentAmount = record.PaymentAmount,
        CurrencyCode = record.CurrencyCode,
        LanguageCode = record.LanguageCode,
        PaymentStatus = record.PaymentStatus,
        PaidOnUtc = record.PaidOnUtc,
        TransactionReference = record.TransactionReference,
        CreatedByName = record.CreatedByName
    };

    private async Task PublishPaymentNotificationAsync(
        PaymentSummaryResponse summary,
        CollectPaymentResult result,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        if (_notificationPublisher is null || actorId == Guid.Empty)
        {
            return;
        }

        await _notificationPublisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = "PAYMENT_RECEIVED",
            HotelId = summary.HotelId,
            Channel = "InApp",
            RecipientType = "User",
            RecipientUserId = actorId,
            Subject = "Payment received",
            Body = $"Payment received for booking {summary.BookingNumber}.",
            RelatedEntityType = "Payment",
            RelatedEntityId = result.PaymentId,
            Priority = "Normal",
            Severity = "Success",
            DeepLink = $"/admin/bookings/{summary.BookingId:D}/payments/{result.PaymentId:D}",
            ActorId = actorId,
            IdempotencyKey = $"payment-received:{result.PaymentId:N}:{actorId:N}".ToLowerInvariant(),
            Variables = new Dictionary<string, string?>
            {
                ["BookingNumber"] = summary.BookingNumber,
                ["PaymentAmount"] = result.PaidAmount.ToString("0.00"),
                ["ReceiptNumber"] = result.ReceiptNumber
            }
        }, cancellationToken);
    }

    private async Task PublishPaymentFailedNotificationAsync(
        PaymentSummaryResponse summary,
        Guid bookingId,
        Guid actorId,
        string reason,
        CancellationToken cancellationToken)
    {
        if (_notificationPublisher is null || actorId == Guid.Empty)
        {
            return;
        }

        var safeReason = SafeNotificationText(reason);
        await _notificationPublisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = "PAYMENT_FAILED",
            HotelId = summary.HotelId,
            Channel = "InApp",
            RecipientType = "User",
            RecipientUserId = actorId,
            Subject = "Payment failed",
            Body = $"Payment failed for booking {summary.BookingNumber}. {safeReason}",
            RelatedEntityType = "Booking",
            RelatedEntityId = bookingId,
            Priority = "Urgent",
            Severity = "Error",
            DeepLink = $"/admin/bookings/{bookingId:D}/payments",
            ActorId = actorId,
            IdempotencyKey = $"payment-failed:{bookingId:N}:{actorId:N}:{DateTime.UtcNow:yyyyMMddHHmmssfff}".ToLowerInvariant(),
            Variables = new Dictionary<string, string?>
            {
                ["BookingNumber"] = summary.BookingNumber,
                ["FailureReason"] = safeReason
            }
        }, cancellationToken);
    }

    private static string Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string EncodeRowVersion(byte[] rowVersion) => rowVersion.Length == 0 ? string.Empty : Convert.ToBase64String(rowVersion);
    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    private static int Page(int page) => page <= 0 ? 1 : page;
    private static int PageSize(int pageSize) => pageSize <= 0 ? 25 : Math.Min(pageSize, 100);
    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };
    private static string SafeNotificationText(string? value)
    {
        var text = string.IsNullOrWhiteSpace(value) ? "No failure reason was returned." : value.Trim();
        return text.Length <= 200 ? text : text[..200];
    }
}

public sealed class BookingPaymentValidationException : Exception
{
    public BookingPaymentValidationException(string message, IDictionary<string, string[]>? errors = null)
        : base(message) => Errors = errors ?? new Dictionary<string, string[]>();

    public IDictionary<string, string[]> Errors { get; }
}

public sealed class BookingPaymentNotFoundException : Exception
{
    public BookingPaymentNotFoundException(string message) : base(message)
    {
    }
}

public sealed class BookingPaymentConflictException : Exception
{
    public BookingPaymentConflictException(string message) : base(message)
    {
    }
}
