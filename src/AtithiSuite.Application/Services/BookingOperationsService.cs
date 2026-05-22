using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IBookingOperationsService
{
    Task<BookingOperationsPagedResponse> SearchAsync(Guid hotelId, BookingOperationsListQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingOperationsDetailResponse> GetDetailAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingOperationsDetailResponse> UpdateBasicAsync(Guid bookingId, BookingBasicEditRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingOperationsDetailResponse> UpdateCustomerAsync(Guid bookingId, BookingCustomerEditRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingOperationsDetailResponse> UpdateGuestsAsync(Guid bookingId, BookingGuestEditRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BookingModificationQuoteResponse> QuoteModificationAsync(Guid bookingId, BookingModificationQuoteRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class BookingOperationsService : IBookingOperationsService
{
    private static readonly HashSet<string> DateTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "CheckIn", "Checkout", "Created", "Stay", "Cancelled", "NoShow"
    };

    private static readonly HashSet<string> BookingStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Draft", "PendingPayment", "Hold", "Confirmed", "Cancelled", "CheckedIn", "CheckedOut", "NoShow", "Failed", "Expired"
    };

    private static readonly HashSet<string> PaymentStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Unpaid", "PartiallyPaid", "Paid", "RefundDue", "Refunded", "Failed"
    };

    private static readonly HashSet<string> SortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "BookingNumber", "PrimaryGuestName", "CheckInDate", "CheckoutDate", "CreatedOnUtc", "BookingStatus", "PaymentStatus", "GrandTotalAmount", "BalanceAmount"
    };

    private static readonly HashSet<string> BasicEditableStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Draft", "Hold", "PendingPayment", "Confirmed", "CheckedIn"
    };

    private readonly IBookingOperationsRepository _repository;
    private readonly ILogger<BookingOperationsService> _logger;
    private readonly IAuditLogService? _auditLogService;

    public BookingOperationsService(IBookingOperationsRepository repository, ILogger<BookingOperationsService> logger, IAuditLogService? auditLogService = null)
    {
        _repository = repository;
        _logger = logger;
        _auditLogService = auditLogService;
    }

    public async Task<BookingOperationsPagedResponse> SearchAsync(Guid hotelId, BookingOperationsListQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];

        var dateType = Normalize(query.DateType, "CheckIn");
        if (!DateTypes.Contains(dateType)) errors["dateType"] = [$"Date type '{query.DateType}' is not supported."];
        if (!query.FromDate.HasValue) errors["fromDate"] = ["From date is required."];
        if (!query.ToDate.HasValue) errors["toDate"] = ["To date is required."];

        if (query.FromDate.HasValue && query.ToDate.HasValue)
        {
            if (query.FromDate.Value > query.ToDate.Value) errors["dateRange"] = ["From date must be before or equal to to date."];
            if (query.ToDate.Value.DayNumber - query.FromDate.Value.DayNumber > 366) errors["dateRange"] = ["Date range cannot exceed one year."];
        }

        var pageNumber = query.PageNumber <= 0 ? 1 : query.PageNumber;
        var pageSize = query.PageSize <= 0 ? 25 : Math.Min(query.PageSize, 100);
        var sortBy = Normalize(query.SortBy, "CreatedOnUtc");
        if (!SortFields.Contains(sortBy)) errors["sortBy"] = [$"Sort field '{query.SortBy}' is not supported."];
        var sortDirection = string.Equals(query.SortDirection, "asc", StringComparison.OrdinalIgnoreCase) ? "asc" : "desc";

        var bookingStatus = NormalizeOptional(query.BookingStatus);
        if (bookingStatus is not null && !BookingStatuses.Contains(bookingStatus)) errors["bookingStatus"] = [$"Booking status '{query.BookingStatus}' is not supported."];

        var paymentStatus = NormalizeOptional(query.PaymentStatus);
        if (paymentStatus is not null && !PaymentStatuses.Contains(paymentStatus)) errors["paymentStatus"] = [$"Payment status '{query.PaymentStatus}' is not supported."];

        if (errors.Count > 0) throw new BookingOperationsValidationException("Booking list filters are invalid.", errors);

        var command = new BookingOperationsListCommand
        {
            HotelId = hotelId,
            DateType = dateType,
            FromDate = query.FromDate!.Value,
            ToDate = query.ToDate!.Value,
            BookingStatus = bookingStatus,
            PaymentStatus = paymentStatus,
            BookingSourceId = query.BookingSourceId,
            BookingType = NormalizeOptional(query.BookingType),
            RoomTypeId = query.RoomTypeId,
            CustomerTypeId = query.CustomerTypeId,
            Search = NormalizeOptional(query.Search),
            PageNumber = pageNumber,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDirection = sortDirection
        };

        var result = await _repository.SearchAsync(command, cancellationToken);
        return new BookingOperationsPagedResponse
        {
            Items = result.Items.Select(Map).ToList(),
            Summary = Map(result.Summary),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = result.TotalRecords
        };
    }

    public async Task<BookingOperationsDetailResponse> GetDetailAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw new BookingOperationsValidationException("Booking id is required.");

        var detail = await _repository.GetDetailAsync(bookingId, actorId, cancellationToken);
        if (detail is null) throw new BookingOperationsNotFoundException("Booking was not found.");
        return Map(detail);
    }

    public async Task<BookingOperationsDetailResponse> UpdateBasicAsync(Guid bookingId, BookingBasicEditRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw new BookingOperationsValidationException("Booking id is required.");
        var rowVersion = DecodeRowVersion(request.RowVersion, "rowVersion");

        var current = await _repository.GetDetailAsync(bookingId, actorId, cancellationToken);
        if (current is null) throw new BookingOperationsNotFoundException("Booking was not found.");
        EnsureBasicEditable(current.Booking.BookingStatus);

        var result = await _repository.UpdateBasicAsync(bookingId, new BookingOperationsBasicUpdateCommand
        {
            ActorId = actorId,
            RowVersion = rowVersion,
            SourceReferenceNumber = NormalizeOptional(request.SourceReferenceNumber),
            SpecialRequest = NormalizeOptional(request.SpecialRequest),
            Remarks = NormalizeOptional(request.Remarks),
            ExpectedArrivalTime = request.ExpectedArrivalTime
        }, cancellationToken);

        if (result.Conflict) throw new BookingOperationsConflictException(result.Message ?? "Booking was updated by another user.");
        if (!result.Updated) throw new BookingOperationsValidationException(result.Message ?? "Booking could not be updated.");
        await AuditLogWriter.WriteAsync(_auditLogService, "Booking", AuditLogWriter.Update, actorId, current.Booking.HotelId, bookingId, oldValue: new
        {
            current.Booking.SourceReferenceNumber,
            current.Booking.SpecialRequest,
            current.Booking.Remarks,
            current.Booking.ExpectedArrivalTime
        }, newValue: new
        {
            request.SourceReferenceNumber,
            request.SpecialRequest,
            request.Remarks,
            request.ExpectedArrivalTime
        }, cancellationToken: cancellationToken);

        return await GetDetailAsync(bookingId, actorId, cancellationToken);
    }

    public async Task<BookingOperationsDetailResponse> UpdateCustomerAsync(Guid bookingId, BookingCustomerEditRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Customer edit requested for booking {BookingId} by {ActorId}", bookingId, actorId);
        throw new BookingOperationsValidationException("Customer edit is not implemented in this foundation slice.");
    }

    public async Task<BookingOperationsDetailResponse> UpdateGuestsAsync(Guid bookingId, BookingGuestEditRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Guest edit requested for booking {BookingId} by {ActorId}", bookingId, actorId);
        throw new BookingOperationsValidationException("Guest edit is not implemented in this foundation slice.");
    }

    public async Task<BookingModificationQuoteResponse> QuoteModificationAsync(Guid bookingId, BookingModificationQuoteRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw new BookingOperationsValidationException("Booking id is required.");
        if (request.CheckoutDate <= request.CheckInDate) throw new BookingOperationsValidationException("Checkout date must be after check-in date.");
        if (request.NumberOfRooms <= 0) throw new BookingOperationsValidationException("At least one room is required.");

        var current = await _repository.GetModificationQuoteBaseAsync(bookingId, cancellationToken);
        if (current is null) throw new BookingOperationsNotFoundException("Booking was not found.");

        var newNights = request.CheckoutDate.DayNumber - request.CheckInDate.DayNumber;
        var oldNights = current.CheckoutDate.DayNumber - current.CheckInDate.DayNumber;
        var estimatedNewTotal = oldNights <= 0
            ? current.GrandTotalAmount
            : Math.Round(current.GrandTotalAmount / oldNights * newNights * request.NumberOfRooms, 2);

        return new BookingModificationQuoteResponse
        {
            BookingId = bookingId,
            OldStay = new BookingModificationStay { CheckInDate = current.CheckInDate, CheckoutDate = current.CheckoutDate, TotalNights = oldNights },
            NewStay = new BookingModificationStay { CheckInDate = request.CheckInDate, CheckoutDate = request.CheckoutDate, TotalNights = newNights },
            OldRoomSummary = current.RoomSummary,
            NewRoomSummary = $"{request.NumberOfRooms} room(s)",
            OldTotalAmount = current.GrandTotalAmount,
            NewTotalAmount = estimatedNewTotal,
            DifferenceAmount = estimatedNewTotal - current.GrandTotalAmount,
            TaxDifferenceAmount = 0,
            BalanceDifferenceAmount = estimatedNewTotal - current.GrandTotalAmount,
            RefundDueAmount = Math.Max(current.GrandTotalAmount - estimatedNewTotal, 0),
            AvailabilityStatus = "NotChecked",
            Warnings = ["Availability and final price recalculation will be completed by the full modification flow."],
            ExpiresOnUtc = DateTime.UtcNow.AddMinutes(10)
        };
    }

    private static void EnsureBasicEditable(string status)
    {
        if (!BasicEditableStatuses.Contains(status))
        {
            throw new BookingOperationsValidationException($"Booking status '{status}' does not allow basic edits.");
        }
    }

    private static byte[] DecodeRowVersion(string? rowVersion, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            throw new BookingOperationsValidationException($"{fieldName} is required.", new Dictionary<string, string[]>
            {
                [fieldName] = ["RowVersion is required."]
            });
        }

        try
        {
            return Convert.FromBase64String(rowVersion);
        }
        catch (FormatException)
        {
            throw new BookingOperationsValidationException($"{fieldName} is invalid.", new Dictionary<string, string[]>
            {
                [fieldName] = ["RowVersion must be a base64 value."]
            });
        }
    }

    private static string Normalize(string? value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string EncodeRowVersion(byte[] rowVersion) => rowVersion.Length == 0 ? string.Empty : Convert.ToBase64String(rowVersion);

    private static BookingOperationsListRow Map(BookingOperationsListRecord record) => new()
    {
        BookingId = record.BookingId,
        BookingNumber = record.BookingNumber,
        PrimaryGuestName = record.PrimaryGuestName,
        MobileNumber = record.MobileNumber,
        Email = record.Email,
        HotelId = record.HotelId,
        HotelName = record.HotelName,
        CheckInDate = record.CheckInDate,
        CheckoutDate = record.CheckoutDate,
        TotalNights = record.TotalNights,
        RoomSummary = record.RoomSummary,
        RoomTypeSummary = record.RoomTypeSummary,
        Rooms = record.Rooms,
        Adults = record.Adults,
        Children = record.Children,
        Infants = record.Infants,
        GrandTotalAmount = record.GrandTotalAmount,
        PaidAmount = record.PaidAmount,
        BalanceAmount = record.BalanceAmount,
        RefundDueAmount = record.RefundDueAmount,
        BookingSourceId = record.BookingSourceId,
        BookingSourceName = record.BookingSourceName,
        BookingType = record.BookingType,
        BookingStatus = record.BookingStatus,
        PaymentStatus = record.PaymentStatus,
        SourceReferenceNumber = record.SourceReferenceNumber,
        SpecialRequest = record.SpecialRequest,
        CreatedOnUtc = record.CreatedOnUtc,
        RowVersion = EncodeRowVersion(record.RowVersion)
    };

    private static BookingOperationsSummary Map(BookingOperationsSummaryRecord record) => new()
    {
        TotalBookings = record.TotalBookings,
        Confirmed = record.Confirmed,
        CheckedIn = record.CheckedIn,
        Cancelled = record.Cancelled,
        NoShow = record.NoShow,
        Unpaid = record.Unpaid,
        PartiallyPaid = record.PartiallyPaid,
        TotalRevenue = record.TotalRevenue,
        TotalPaid = record.TotalPaid,
        TotalBalance = record.TotalBalance
    };

    private static BookingOperationsDetailResponse Map(BookingOperationsDetailRecord record) => new()
    {
        Booking = new BookingOperationsHeader
        {
            BookingId = record.Booking.BookingId,
            BookingNumber = record.Booking.BookingNumber,
            HotelId = record.Booking.HotelId,
            HotelName = record.Booking.HotelName,
            BookingType = record.Booking.BookingType,
            BookingSourceId = record.Booking.BookingSourceId,
            BookingSourceName = record.Booking.BookingSourceName,
            SourceReferenceNumber = record.Booking.SourceReferenceNumber,
            BookingStatus = record.Booking.BookingStatus,
            PaymentStatus = record.Booking.PaymentStatus,
            PrimaryGuestName = record.Booking.PrimaryGuestName,
            MobileNumber = record.Booking.MobileNumber,
            CheckInDate = record.Booking.CheckInDate,
            CheckoutDate = record.Booking.CheckoutDate,
            TotalNights = record.Booking.TotalNights,
            Adults = record.Booking.Adults,
            Children = record.Booking.Children,
            Infants = record.Booking.Infants,
            SubtotalAmount = record.Booking.SubtotalAmount,
            DiscountAmount = record.Booking.DiscountAmount,
            TaxAmount = record.Booking.TaxAmount,
            GrandTotalAmount = record.Booking.GrandTotalAmount,
            PaidAmount = record.Booking.PaidAmount,
            BalanceAmount = record.Booking.BalanceAmount,
            RefundDueAmount = record.Booking.RefundDueAmount,
            CurrencyCode = record.Booking.CurrencyCode,
            ExpectedArrivalTime = record.Booking.ExpectedArrivalTime,
            SpecialRequest = record.Booking.SpecialRequest,
            Remarks = record.Booking.Remarks,
            CreatedOnUtc = record.Booking.CreatedOnUtc,
            CreatedByName = record.Booking.CreatedByName,
            RowVersion = EncodeRowVersion(record.Booking.RowVersion)
        },
        Customer = record.Customer is null ? null : new BookingOperationsCustomer
        {
            CustomerId = record.Customer.CustomerId,
            CustomerTypeId = record.Customer.CustomerTypeId,
            CustomerTypeName = record.Customer.CustomerTypeName,
            CustomerCode = record.Customer.CustomerCode,
            FirstName = record.Customer.FirstName,
            LastName = record.Customer.LastName,
            CompanyName = record.Customer.CompanyName,
            MobileNumber = record.Customer.MobileNumber,
            Email = record.Customer.Email,
            TaxRegistrationNumber = record.Customer.TaxRegistrationNumber,
            BillingName = record.Customer.BillingName,
            BillingAddress = record.Customer.BillingAddress,
            IsVip = record.Customer.IsVip,
            IsBlacklisted = record.Customer.IsBlacklisted,
            RowVersion = EncodeRowVersion(record.Customer.RowVersion)
        },
        PrimaryGuest = record.PrimaryGuest is null ? null : new BookingOperationsPrimaryGuest
        {
            GuestId = record.PrimaryGuest.GuestId,
            GuestName = record.PrimaryGuest.GuestName,
            MobileNumber = record.PrimaryGuest.MobileNumber,
            IdentityVerified = record.PrimaryGuest.IdentityVerified
        },
        Guests = record.Guests.Select(g => new BookingOperationsGuest
        {
            BookingGuestId = g.BookingGuestId,
            GuestId = g.GuestId,
            BookingRoomLineId = g.BookingRoomLineId,
            GuestTypeId = g.GuestTypeId,
            GuestCategoryId = g.GuestCategoryId,
            GuestName = g.GuestName,
            FirstName = g.FirstName,
            LastName = g.LastName,
            Gender = g.Gender,
            DateOfBirth = g.DateOfBirth,
            MobileNumber = g.MobileNumber,
            Email = g.Email,
            Nationality = g.Nationality,
            AddressLine = g.AddressLine,
            Preferences = g.Preferences,
            Remarks = g.Remarks,
            IsPrimaryGuest = g.IsPrimaryGuest,
            IdentityVerified = g.IdentityVerified,
            Status = g.Status
        }).ToList(),
        RoomLines = record.RoomLines.Select(rl => new BookingOperationsRoomLine
        {
            BookingRoomLineId = rl.BookingRoomLineId,
            LineNumber = rl.LineNumber,
            RoomTypeId = rl.RoomTypeId,
            RatePlanId = rl.RatePlanId,
            RoomTypeName = rl.RoomTypeName,
            RatePlanName = rl.RatePlanName,
            NumberOfRooms = rl.NumberOfRooms,
            Adults = rl.Adults,
            Children = rl.Children,
            ExtraBedRequired = rl.ExtraBedRequired,
            ExtraBedCount = rl.ExtraBedCount,
            RoomPreference = rl.RoomPreference,
            LineTotalAmount = rl.LineTotalAmount,
            LineStatus = rl.LineStatus
        }).ToList(),
        DailyRates = record.DailyRates.Select(r => new BookingOperationsDailyRate
        {
            DailyRateId = r.DailyRateId,
            BookingRoomLineId = r.BookingRoomLineId,
            StayDate = r.StayDate,
            RoomRate = r.RoomRate,
            ExtraAdultRate = r.ExtraAdultRate,
            ExtraChildRate = r.ExtraChildRate,
            ExtraBedRate = r.ExtraBedRate,
            DiscountAmount = r.DiscountAmount,
            TaxPercentage = r.TaxPercentage,
            TaxAmount = r.TaxAmount,
            TotalAmount = r.TotalAmount
        }).ToList(),
        Payments = record.Payments.Select(p => new BookingOperationsPayment
        {
            PaymentId = p.PaymentId,
            ReceiptNumber = p.ReceiptNumber,
            PaymentType = p.PaymentType,
            PaymentMode = p.PaymentMode,
            PaymentAmount = p.PaymentAmount,
            PaymentStatus = p.PaymentStatus,
            TransactionReference = p.TransactionReference,
            PaidOnUtc = p.PaidOnUtc,
            Remarks = p.Remarks
        }).ToList(),
        Documents = record.Documents.Select(d => new BookingOperationsDocument
        {
            DocumentId = d.DocumentId,
            GuestId = d.GuestId,
            DocumentTypeName = d.DocumentTypeName,
            DocumentNumber = d.DocumentNumber,
            FileName = d.FileName,
            FileUrl = d.FileUrl,
            Verified = d.Verified,
            VerifiedOnUtc = d.VerifiedOnUtc,
            Status = d.Status
        }).ToList(),
        StatusHistory = record.StatusHistory.Select(h => new BookingOperationsStatusHistory
        {
            Id = h.Id,
            OldStatus = h.OldStatus,
            NewStatus = h.NewStatus,
            Reason = h.Reason,
            Remarks = h.Remarks,
            ChangedBy = h.ChangedBy,
            ChangedOnUtc = h.ChangedOnUtc,
            SourceAction = h.SourceAction
        }).ToList(),
        Permissions = PermissionsFor(record.Booking.BookingStatus)
    };

    private static BookingOperationsPermissions PermissionsFor(string status)
    {
        var canBasicEdit = BasicEditableStatuses.Contains(status);
        return new BookingOperationsPermissions
        {
            CanEdit = canBasicEdit,
            CanModifyCustomer = canBasicEdit,
            CanModifyGuest = canBasicEdit,
            CanModifyStay = string.Equals(status, "Confirmed", StringComparison.OrdinalIgnoreCase),
            CanModifyRate = string.Equals(status, "Confirmed", StringComparison.OrdinalIgnoreCase),
            CanPrintVoucher = false,
            CanSendConfirmation = false
        };
    }
}

public sealed class BookingOperationsValidationException : Exception
{
    public BookingOperationsValidationException(string message, IDictionary<string, string[]>? errors = null)
        : base(message) => Errors = errors ?? new Dictionary<string, string[]>();

    public IDictionary<string, string[]> Errors { get; }
}

public sealed class BookingOperationsNotFoundException : Exception
{
    public BookingOperationsNotFoundException(string message) : base(message)
    {
    }
}

public sealed class BookingOperationsConflictException : Exception
{
    public BookingOperationsConflictException(string message) : base(message)
    {
    }
}
