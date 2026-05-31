using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface ICheckoutService
{
    Task<DepartureListResponse> GetDeparturesAsync(Guid hotelId, DepartureListQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<CheckoutReadinessDto> GetReadinessAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default);
    Task<InvoicePreviewResponse> PreviewInvoiceAsync(Guid bookingId, InvoiceBillingRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<CheckoutApiResponse<CheckoutConfirmationDto>> ConfirmCheckoutAsync(Guid bookingId, ConfirmCheckoutRequest request, Guid actorId, bool hasBalanceOverridePermission, CancellationToken cancellationToken = default);
    Task<InvoiceDetailDto> GetInvoiceAsync(Guid invoiceId, Guid actorId, CancellationToken cancellationToken = default);
    Task<InvoiceListResponse> GetInvoicesAsync(Guid hotelId, InvoiceListQuery query, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class CheckoutService : ICheckoutService
{
    private static readonly HashSet<string> BookingStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "CheckedIn",
        "CheckedOut"
    };

    private static readonly HashSet<string> PaymentStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Unpaid",
        "PartiallyPaid",
        "Paid",
        "RefundDue",
        "Refunded",
        "Failed"
    };

    private static readonly HashSet<string> FolioStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Open",
        "Closed",
        "Voided",
        "Transferred"
    };

    private static readonly HashSet<string> InvoiceTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "TaxInvoice",
        "BillOfSupply",
        "Proforma"
    };

    private static readonly HashSet<string> BillingToValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "Guest",
        "Corporate",
        "TravelAgent",
        "OTA",
        "Company"
    };

    private static readonly HashSet<string> InvoiceStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Draft",
        "Issued",
        "Paid",
        "PartiallyPaid",
        "Cancelled",
        "Voided"
    };

    private readonly ICheckoutRepository _repository;
    private readonly ILogger<CheckoutService> _logger;
    private readonly IAuditLogService? _auditLogService;
    private readonly IFileAssetService? _fileAssets;
    private readonly IReportLabelLocalizationService _labels;

    public CheckoutService(ICheckoutRepository repository, ILogger<CheckoutService> logger, IAuditLogService? auditLogService = null, IFileAssetService? fileAssets = null, IReportLabelLocalizationService? labels = null)
    {
        _repository = repository;
        _logger = logger;
        _auditLogService = auditLogService;
        _fileAssets = fileAssets;
        _labels = labels ?? new ReportLabelLocalizationService();
    }

    public async Task<DepartureListResponse> GetDeparturesAsync(Guid hotelId, DepartureListQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];

        var bookingStatus = NormalizeOptional(query.BookingStatus);
        if (!string.IsNullOrWhiteSpace(bookingStatus) && !BookingStatuses.Contains(bookingStatus))
        {
            errors["bookingStatus"] = ["Booking status is not valid for departures."];
        }

        var paymentStatus = NormalizeOptional(query.PaymentStatus);
        if (!string.IsNullOrWhiteSpace(paymentStatus) && !PaymentStatuses.Contains(paymentStatus))
        {
            errors["paymentStatus"] = ["Payment status is not supported."];
        }

        var folioStatus = NormalizeOptional(query.FolioStatus);
        if (!string.IsNullOrWhiteSpace(folioStatus) && !FolioStatuses.Contains(folioStatus))
        {
            errors["folioStatus"] = ["Folio status is not supported."];
        }

        if (errors.Count > 0) throw new CheckoutValidationException("Departure query is invalid.", errors);

        var pageNumber = Page(query.PageNumber);
        var pageSize = PageSize(query.PageSize);
        var departureDate = query.DepartureDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var result = await _repository.GetDeparturesAsync(new DepartureListCommand
        {
            HotelId = hotelId,
            DepartureDate = departureDate,
            BookingStatus = bookingStatus,
            PaymentStatus = paymentStatus,
            FolioStatus = folioStatus,
            BalanceStatus = NormalizeOptional(query.BalanceStatus),
            RoomTypeId = query.RoomTypeId,
            FloorId = query.FloorId,
            Search = NormalizeOptional(query.Search),
            PageNumber = pageNumber,
            PageSize = pageSize
        }, cancellationToken);

        return new DepartureListResponse
        {
            HotelId = result.HotelId,
            DepartureDate = result.DepartureDate,
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<CheckoutReadinessDto> GetReadinessAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty)
        {
            throw new CheckoutValidationException("Checkout readiness request is invalid.", Error("bookingId", "Booking is required."));
        }

        var result = await _repository.GetReadinessAsync(bookingId, actorId, cancellationToken);
        return result is null ? throw new CheckoutNotFoundException("Booking was not found.") : Map(result);
    }

    public async Task<InvoicePreviewResponse> PreviewInvoiceAsync(Guid bookingId, InvoiceBillingRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        ValidateBillingRequest(bookingId, request);
        var result = await _repository.PreviewInvoiceAsync(bookingId, BuildBillingCommand(request), actorId, cancellationToken);
        return result is null
            ? throw new CheckoutNotFoundException("Booking was not found.")
            : new InvoicePreviewResponse
            {
                InvoicePreview = MapPreview(result),
                BookingRowVersion = EncodeRowVersion(result.BookingRowVersion),
                FolioRowVersion = EncodeRowVersion(result.FolioRowVersion)
            };
    }

    public async Task<CheckoutApiResponse<CheckoutConfirmationDto>> ConfirmCheckoutAsync(Guid bookingId, ConfirmCheckoutRequest request, Guid actorId, bool hasBalanceOverridePermission, CancellationToken cancellationToken = default)
    {
        var errors = ValidateBillingRequest(bookingId, request, throwOnErrors: false);
        var bookingRowVersion = DecodeRowVersion(request.BookingRowVersion, "bookingRowVersion", errors, required: false);
        var folioRowVersion = DecodeRowVersion(request.FolioRowVersion, "folioRowVersion", errors, required: false);

        if (request.BalanceAllowed && string.IsNullOrWhiteSpace(request.BalanceAllowedReason))
        {
            errors["balanceAllowedReason"] = ["Reason is required when checkout is allowed with balance."];
        }

        if (errors.Count > 0)
        {
            throw new CheckoutValidationException("Checkout request is invalid.", errors);
        }

        try
        {
            var result = await _repository.ConfirmCheckoutAsync(new CheckoutCommand
            {
                BookingId = bookingId,
                ActorId = actorId,
                BookingRowVersion = bookingRowVersion,
                FolioRowVersion = folioRowVersion,
                InvoiceType = Normalize(request.InvoiceType, "TaxInvoice"),
                BillingTo = Normalize(request.BillingTo, "Guest"),
                BillingName = Normalize(request.BillingName),
                BillingEmail = NormalizeOptional(request.BillingEmail),
                BillingPhone = NormalizeOptional(request.BillingPhone),
                BillingAddress = NormalizeOptional(request.BillingAddress),
                TaxRegistrationNumber = NormalizeOptional(request.TaxRegistrationNumber),
                PlaceOfSupply = NormalizeOptional(request.PlaceOfSupply),
                InvoiceDateUtc = request.InvoiceDateUtc,
                LanguageCode = LocalizationService.NormalizeLanguageCode(request.LanguageCode),
                Notes = NormalizeOptional(request.Notes),
                FooterText = NormalizeOptional(request.FooterText),
                RoomKeysReturned = request.RoomKeysReturned,
                MiniBarChecked = request.MiniBarChecked,
                HousekeepingNotified = request.HousekeepingNotified,
                BalanceAllowed = request.BalanceAllowed,
                HasBalanceOverridePermission = hasBalanceOverridePermission,
                BalanceAllowedReason = NormalizeOptional(request.BalanceAllowedReason),
                Remarks = NormalizeOptional(request.Remarks)
            }, cancellationToken);

            if (result is null)
            {
                throw new CheckoutNotFoundException("Booking was not found.");
            }

            if (result.Conflict)
            {
                throw new CheckoutConflictException(result.Message ?? "Checkout could not be completed.");
            }

            _logger.LogInformation("Booking {BookingId} checked out with invoice {InvoiceNumber}", bookingId, result.InvoiceNumber);
            await AuditLogWriter.WriteAsync(_auditLogService, "Checkout", AuditLogWriter.StatusChange, actorId, entityId: bookingId, newValue: new
            {
                result.BookingId,
                result.BookingNumber,
                result.BookingStatus,
                result.FolioStatus,
                result.InvoiceId,
                result.InvoiceNumber,
                result.InvoiceStatus,
                result.RoomStatus,
                result.HousekeepingStatus,
                request.RoomKeysReturned,
                request.HousekeepingNotified
            }, cancellationToken: cancellationToken);
            await AuditLogWriter.WriteAsync(_auditLogService, "Invoice", AuditLogWriter.Create, actorId, entityId: result.InvoiceId, newValue: new
            {
                result.InvoiceId,
                result.InvoiceNumber,
                result.InvoiceStatus,
                result.BookingId,
                result.BookingNumber
            }, cancellationToken: cancellationToken);

            return new CheckoutApiResponse<CheckoutConfirmationDto>
            {
                Success = true,
                Message = _labels.Message("checkout.completed", "Checkout completed successfully.", request.LanguageCode),
                Data = Map(result)
            };
        }
        catch (CheckoutRepositoryException ex) when (ex.IsConflict)
        {
            throw new CheckoutConflictException(ex.Message);
        }
    }

    public async Task<InvoiceDetailDto> GetInvoiceAsync(Guid invoiceId, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (invoiceId == Guid.Empty)
        {
            throw new CheckoutValidationException("Invoice request is invalid.", Error("invoiceId", "Invoice is required."));
        }

        var result = await _repository.GetInvoiceAsync(invoiceId, cancellationToken);
        if (result is null)
        {
            throw new CheckoutNotFoundException("Invoice was not found.");
        }

        await AuditLogWriter.WriteAsync(_auditLogService, "Invoice", AuditLogWriter.Download, actorId, result.HotelId, invoiceId, newValue: new
        {
            InvoiceId = invoiceId,
            result.BookingId,
            result.BookingNumber,
            result.InvoiceNumber,
            result.GrandTotalAmount
        }, cancellationToken: cancellationToken);

        var invoice = MapDetail(result);
        invoice.DownloadUrl = _fileAssets?.BuildSecureDownloadUrl(invoiceId, "Invoice");
        return invoice;
    }

    public async Task<InvoiceListResponse> GetInvoicesAsync(Guid hotelId, InvoiceListQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];

        var invoiceStatus = NormalizeOptional(query.InvoiceStatus);
        if (!string.IsNullOrWhiteSpace(invoiceStatus) && !InvoiceStatuses.Contains(invoiceStatus))
        {
            errors["invoiceStatus"] = ["Invoice status is not supported."];
        }

        var billingTo = NormalizeOptional(query.BillingTo);
        if (!string.IsNullOrWhiteSpace(billingTo) && !BillingToValues.Contains(billingTo))
        {
            errors["billingTo"] = ["Billing target is not supported."];
        }

        if (query.FromDate.HasValue && query.ToDate.HasValue && query.ToDate < query.FromDate)
        {
            errors["toDate"] = ["To date must be on or after from date."];
        }

        if (errors.Count > 0) throw new CheckoutValidationException("Invoice query is invalid.", errors);

        var pageNumber = Page(query.PageNumber);
        var pageSize = PageSize(query.PageSize);
        var result = await _repository.GetInvoicesAsync(new InvoiceListCommand
        {
            HotelId = hotelId,
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            InvoiceStatus = invoiceStatus,
            BillingTo = billingTo,
            Search = NormalizeOptional(query.Search),
            PageNumber = pageNumber,
            PageSize = pageSize
        }, cancellationToken);

        return new InvoiceListResponse
        {
            HotelId = hotelId,
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    private static Dictionary<string, string[]> ValidateBillingRequest(Guid bookingId, InvoiceBillingRequest request, bool throwOnErrors = true)
    {
        var errors = new Dictionary<string, string[]>();
        if (bookingId == Guid.Empty) errors["bookingId"] = ["Booking is required."];

        var invoiceType = Normalize(request.InvoiceType, "TaxInvoice");
        if (!InvoiceTypes.Contains(invoiceType)) errors["invoiceType"] = ["Invoice type is not supported."];

        var billingTo = Normalize(request.BillingTo, "Guest");
        if (!BillingToValues.Contains(billingTo)) errors["billingTo"] = ["Billing target is not supported."];

        if (string.IsNullOrWhiteSpace(request.BillingName)) errors["billingName"] = ["Billing name is required."];

        if (throwOnErrors && errors.Count > 0)
        {
            throw new CheckoutValidationException("Invoice billing request is invalid.", errors);
        }

        return errors;
    }

    private static InvoiceBillingCommand BuildBillingCommand(InvoiceBillingRequest request) => new()
    {
        InvoiceType = Normalize(request.InvoiceType, "TaxInvoice"),
        BillingTo = Normalize(request.BillingTo, "Guest"),
        BillingName = Normalize(request.BillingName),
        BillingEmail = NormalizeOptional(request.BillingEmail),
        BillingPhone = NormalizeOptional(request.BillingPhone),
        BillingAddress = NormalizeOptional(request.BillingAddress),
        TaxRegistrationNumber = NormalizeOptional(request.TaxRegistrationNumber),
        PlaceOfSupply = NormalizeOptional(request.PlaceOfSupply),
        InvoiceDateUtc = request.InvoiceDateUtc,
        LanguageCode = LocalizationService.NormalizeLanguageCode(request.LanguageCode),
        Notes = NormalizeOptional(request.Notes),
        FooterText = NormalizeOptional(request.FooterText)
    };

    private static DepartureListItemDto Map(DepartureListItemResult result) => new()
    {
        BookingId = result.BookingId,
        BookingNumber = result.BookingNumber,
        GuestName = result.GuestName,
        MobileNumber = result.MobileNumber,
        RoomNumber = result.RoomNumber,
        RoomTypeName = result.RoomTypeName,
        BedTypeName = result.BedTypeName,
        CheckInDate = result.CheckInDate,
        CheckoutDate = result.CheckoutDate,
        Nights = result.Nights,
        FolioTotal = result.FolioTotal,
        PaidAmount = result.PaidAmount,
        BalanceAmount = result.BalanceAmount,
        PaymentStatus = result.PaymentStatus,
        FolioStatus = result.FolioStatus,
        BookingStatus = result.BookingStatus,
        CurrencyCode = result.CurrencyCode,
        CanCheckout = result.BookingStatus.Equals("CheckedIn", StringComparison.OrdinalIgnoreCase) &&
            result.FolioStatus.Equals("Open", StringComparison.OrdinalIgnoreCase),
        BookingRowVersion = EncodeRowVersion(result.BookingRowVersion),
        FolioRowVersion = EncodeRowVersion(result.FolioRowVersion)
    };

    private static CheckoutReadinessDto Map(CheckoutReadinessResult result) => new()
    {
        BookingId = result.BookingId,
        BookingNumber = result.BookingNumber,
        CanCheckout = result.CanCheckout,
        BookingRowVersion = EncodeRowVersion(result.BookingRowVersion),
        FolioRowVersion = EncodeRowVersion(result.FolioRowVersion),
        Issues = result.Issues.Select(Map).ToList(),
        Warnings = result.Warnings.Select(Map).ToList(),
        Checklist = result.Checklist.Select(Map).ToList(),
        Summary = Map(result.Summary)
    };

    private static CheckoutIssueDto Map(CheckoutIssueResult result) => new()
    {
        Code = result.Code,
        Message = result.Message,
        Severity = result.Severity,
        CanOverride = result.CanOverride,
        RequiredPermission = result.RequiredPermission
    };

    private static CheckoutChecklistItemDto Map(CheckoutChecklistItemResult result) => new()
    {
        Code = result.Code,
        Label = result.Label,
        Status = result.Status,
        Message = result.Message
    };

    private static CheckoutSummaryDto Map(CheckoutSummaryResult result) => new()
    {
        FolioId = result.FolioId,
        FolioNumber = result.FolioNumber,
        FolioStatus = result.FolioStatus,
        CurrencyCode = result.CurrencyCode,
        RoomCharges = result.RoomCharges,
        ExtraCharges = result.ExtraCharges,
        TaxAmount = result.TaxAmount,
        DiscountAmount = result.DiscountAmount,
        TotalCharges = result.TotalCharges,
        PaidAmount = result.PaidAmount,
        BalanceAmount = result.BalanceAmount,
        BookingStatus = result.BookingStatus,
        PaymentStatus = result.PaymentStatus,
        RoomNumbers = result.RoomNumbers,
        RoomTypeNames = result.RoomTypeNames,
        CheckInDate = result.CheckInDate,
        CheckoutDate = result.CheckoutDate,
        ActualCheckInOnUtc = result.ActualCheckInOnUtc
    };

    private InvoicePreviewDto MapPreview(InvoicePreviewResult result) => new()
    {
        InvoiceId = result.InvoiceId,
        InvoiceNumber = result.InvoiceNumber,
        InvoiceType = result.InvoiceType,
        BillingTo = result.BillingTo,
        BillingName = result.BillingName,
        BillingEmail = result.BillingEmail,
        BillingPhone = result.BillingPhone,
        BillingAddress = result.BillingAddress,
        TaxRegistrationNumber = result.TaxRegistrationNumber,
        PlaceOfSupply = result.PlaceOfSupply,
        InvoiceDateUtc = result.InvoiceDateUtc,
        CurrencyCode = result.CurrencyCode,
        LanguageCode = result.LanguageCode,
        Labels = _labels.DocumentLabels("invoice", result.LanguageCode),
        SubTotalAmount = result.SubTotalAmount,
        DiscountAmount = result.DiscountAmount,
        TaxableAmount = result.TaxableAmount,
        TaxAmount = result.TaxAmount,
        RoundOffAmount = result.RoundOffAmount,
        GrandTotalAmount = result.GrandTotalAmount,
        PaidAmount = result.PaidAmount,
        BalanceAmount = result.BalanceAmount,
        InvoiceStatus = result.InvoiceStatus,
        Notes = result.Notes,
        FooterText = result.FooterText,
        Lines = result.Lines.Select(Map).ToList(),
        TaxBreakdowns = result.TaxBreakdowns.Select(Map).ToList()
    };

    private static InvoiceLineDto Map(InvoiceLineResult result) => new()
    {
        Id = result.Id,
        LineType = result.LineType,
        ServiceDate = result.ServiceDate,
        Description = result.Description,
        Quantity = result.Quantity,
        UnitAmount = result.UnitAmount,
        GrossAmount = result.GrossAmount,
        DiscountAmount = result.DiscountAmount,
        TaxProfileId = result.TaxProfileId,
        TaxPercentage = result.TaxPercentage,
        TaxAmount = result.TaxAmount,
        NetAmount = result.NetAmount,
        DisplayOrder = result.DisplayOrder
    };

    private static InvoiceTaxBreakdownDto Map(InvoiceTaxBreakdownResult result) => new()
    {
        TaxProfileId = result.TaxProfileId,
        TaxName = result.TaxName,
        TaxPercentage = result.TaxPercentage,
        TaxableAmount = result.TaxableAmount,
        TaxAmount = result.TaxAmount
    };

    private static CheckoutConfirmationDto Map(CheckoutResult result) => new()
    {
        BookingId = result.BookingId,
        BookingNumber = result.BookingNumber,
        BookingStatus = result.BookingStatus,
        InvoiceId = result.InvoiceId,
        InvoiceNumber = result.InvoiceNumber,
        InvoiceStatus = result.InvoiceStatus,
        FolioStatus = result.FolioStatus,
        RoomStatus = result.RoomStatus,
        HousekeepingStatus = result.HousekeepingStatus,
        CheckedOutOnUtc = result.CheckedOutOnUtc
    };

    private static InvoiceListItemDto Map(InvoiceListItemResult result) => new()
    {
        InvoiceId = result.InvoiceId,
        InvoiceNumber = result.InvoiceNumber,
        BookingId = result.BookingId,
        BookingNumber = result.BookingNumber,
        GuestName = result.GuestName,
        BillingName = result.BillingName,
        InvoiceDateUtc = result.InvoiceDateUtc,
        BillingTo = result.BillingTo,
        CurrencyCode = result.CurrencyCode,
        LanguageCode = result.LanguageCode,
        GrandTotalAmount = result.GrandTotalAmount,
        PaidAmount = result.PaidAmount,
        BalanceAmount = result.BalanceAmount,
        InvoiceStatus = result.InvoiceStatus
    };

    private InvoiceDetailDto MapDetail(InvoiceDetailResult result)
    {
        var preview = MapPreview(result);
        return new InvoiceDetailDto
        {
            InvoiceId = preview.InvoiceId,
            InvoiceIdValue = result.InvoiceIdValue,
            InvoiceNumber = preview.InvoiceNumber,
            InvoiceType = preview.InvoiceType,
            BillingTo = preview.BillingTo,
            BillingName = preview.BillingName,
            BillingEmail = preview.BillingEmail,
            BillingPhone = preview.BillingPhone,
            BillingAddress = preview.BillingAddress,
            TaxRegistrationNumber = preview.TaxRegistrationNumber,
            PlaceOfSupply = preview.PlaceOfSupply,
            InvoiceDateUtc = preview.InvoiceDateUtc,
            CurrencyCode = preview.CurrencyCode,
            LanguageCode = preview.LanguageCode,
            Labels = preview.Labels,
            SubTotalAmount = preview.SubTotalAmount,
            DiscountAmount = preview.DiscountAmount,
            TaxableAmount = preview.TaxableAmount,
            TaxAmount = preview.TaxAmount,
            RoundOffAmount = preview.RoundOffAmount,
            GrandTotalAmount = preview.GrandTotalAmount,
            PaidAmount = preview.PaidAmount,
            BalanceAmount = preview.BalanceAmount,
            InvoiceStatus = preview.InvoiceStatus,
            Notes = preview.Notes,
            FooterText = preview.FooterText,
            Lines = preview.Lines,
            TaxBreakdowns = preview.TaxBreakdowns,
            HotelId = result.HotelId,
            HotelName = result.HotelName,
            HotelAddress = result.HotelAddress,
            HotelTaxNumber = result.HotelTaxNumber,
            BookingId = result.BookingId,
            BookingNumber = result.BookingNumber,
            GuestName = result.GuestName,
            MobileNumber = result.MobileNumber,
            RoomNumbers = result.RoomNumbers,
            CheckInDate = result.CheckInDate,
            CheckoutDate = result.CheckoutDate,
            Payments = result.Payments.Select(payment => new InvoicePaymentDto
            {
                PaymentId = payment.PaymentId,
                ReceiptNumber = payment.ReceiptNumber,
                PaymentType = payment.PaymentType,
                PaymentDirection = payment.PaymentDirection,
                PaymentMethodName = payment.PaymentMethodName,
                PaymentAmount = payment.PaymentAmount,
                PaymentStatus = payment.PaymentStatus,
                PaidOnUtc = payment.PaidOnUtc,
                TransactionReference = payment.TransactionReference
            }).ToList()
        };
    }

    private static byte[] DecodeRowVersion(string? value, string fieldName, Dictionary<string, string[]> errors, bool required)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            if (required) errors[fieldName] = ["Row version is required."];
            return [];
        }

        try
        {
            return Convert.FromBase64String(value);
        }
        catch (FormatException)
        {
            errors[fieldName] = ["Row version must be a base64 value."];
            return [];
        }
    }

    private static string EncodeRowVersion(byte[]? rowVersion) =>
        rowVersion is { Length: > 0 } ? Convert.ToBase64String(rowVersion) : string.Empty;

    private static string Normalize(string? value, string fallback = "") =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int Page(int page) => page < 1 ? 1 : page;
    private static int PageSize(int pageSize) => pageSize is < 1 or > 200 ? 50 : pageSize;
    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };
}

public sealed class CheckoutValidationException : Exception
{
    public CheckoutValidationException(string message, IDictionary<string, string[]> errors) : base(message) => Errors = errors;
    public IDictionary<string, string[]> Errors { get; }
}

public sealed class CheckoutConflictException : Exception
{
    public CheckoutConflictException(string message) : base(message)
    {
    }
}

public sealed class CheckoutNotFoundException : Exception
{
    public CheckoutNotFoundException(string message) : base(message)
    {
    }
}
