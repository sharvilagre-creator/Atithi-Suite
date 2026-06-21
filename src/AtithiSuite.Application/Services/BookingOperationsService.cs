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
        "BookingNumber",
        "PrimaryGuestName",
        "RoomSummary",
        "RoomTypeSummary",
        "RoomNumberSummary",
        "BedTypeSummary",
        "MobileNumber",
        "CheckInDate",
        "CheckoutDate",
        "CreatedOnUtc",
        "BookingStatus",
        "PaymentStatus",
        "RoomChargesAmount",
        "ExtraChargesAmount",
        "TaxAmount",
        "GrandTotalAmount",
        "BalanceAmount"
    };

    private static readonly HashSet<string> BasicEditableStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Draft", "Hold", "PendingPayment", "Confirmed", "CheckedIn"
    };

    private static readonly HashSet<string> SafeIdentityEditableStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Draft", "Hold", "PendingPayment", "Confirmed", "CheckedIn"
    };

    private static readonly HashSet<string> CollectPaymentStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Draft", "Hold", "PendingPayment", "Confirmed", "CheckedIn", "CheckedOut"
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
        if (bookingId == Guid.Empty) throw new BookingOperationsValidationException("Booking id is required.");
        var bookingRowVersion = DecodeRowVersion(request.BookingRowVersion, "bookingRowVersion");
        var customerRowVersion = DecodeRowVersion(request.CustomerRowVersion, "customerRowVersion");

        var current = await _repository.GetDetailAsync(bookingId, actorId, cancellationToken);
        if (current is null) throw new BookingOperationsNotFoundException("Booking was not found.");
        EnsureSafeIdentityEditable(current.Booking.BookingStatus);
        if (current.Customer is null) throw new BookingOperationsValidationException("Booking has no customer to update.");
        ValidateCustomerEdit(request);

        var result = await _repository.UpdateCustomerAsync(bookingId, new BookingOperationsCustomerUpdateCommand
        {
            ActorId = actorId,
            BookingRowVersion = bookingRowVersion,
            CustomerRowVersion = customerRowVersion,
            CustomerTypeId = request.CustomerTypeId,
            FirstName = NormalizeOptional(request.FirstName),
            LastName = NormalizeOptional(request.LastName),
            CompanyName = NormalizeOptional(request.CompanyName),
            MobileNumber = NormalizeOptional(request.MobileNumber),
            Email = NormalizeOptional(request.Email),
            TaxRegistrationNumber = NormalizeOptional(request.TaxRegistrationNumber),
            BillingName = NormalizeOptional(request.BillingName),
            BillingAddress = NormalizeOptional(request.BillingAddress),
            SourceReferenceNumber = NormalizeOptional(request.SourceReferenceNumber)
        }, cancellationToken);

        if (result.Conflict) throw new BookingOperationsConflictException(result.Message ?? "Booking or customer was updated by another user.");
        if (!result.Updated) throw new BookingOperationsValidationException(result.Message ?? "Customer could not be updated.");
        await AuditLogWriter.WriteAsync(_auditLogService, "BookingCustomer", AuditLogWriter.Update, actorId, current.Booking.HotelId, bookingId, oldValue: new
        {
            current.Customer.FirstName,
            current.Customer.LastName,
            current.Customer.MobileNumber,
            current.Customer.Email,
            current.Customer.BillingName,
            current.Customer.BillingAddress
        }, newValue: new
        {
            request.FirstName,
            request.LastName,
            request.MobileNumber,
            request.Email,
            request.BillingName,
            request.BillingAddress
        }, cancellationToken: cancellationToken);

        return await GetDetailAsync(bookingId, actorId, cancellationToken);
    }

    public async Task<BookingOperationsDetailResponse> UpdateGuestsAsync(Guid bookingId, BookingGuestEditRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw new BookingOperationsValidationException("Booking id is required.");
        var bookingRowVersion = DecodeRowVersion(request.BookingRowVersion, "bookingRowVersion");

        var current = await _repository.GetDetailAsync(bookingId, actorId, cancellationToken);
        if (current is null) throw new BookingOperationsNotFoundException("Booking was not found.");
        EnsureSafeIdentityEditable(current.Booking.BookingStatus);
        ValidateGuestEdit(request, current);

        var result = await _repository.UpdateGuestsAsync(bookingId, new BookingOperationsGuestUpdateCommand
        {
            ActorId = actorId,
            BookingRowVersion = bookingRowVersion,
            VehicleNumber = NormalizeOptional(request.VehicleNumber),
            CheckInRemarks = NormalizeOptional(request.CheckInRemarks),
            Guests = request.Guests.Select(g => new BookingOperationsGuestUpdateItemCommand
            {
                BookingGuestId = g.BookingGuestId!.Value,
                GuestId = g.GuestId!.Value,
                GuestTypeId = g.GuestTypeId,
                GuestCategoryId = g.GuestCategoryId,
                IsPrimaryGuest = g.IsPrimaryGuest,
                IdentityVerified = g.IdentityVerified,
                Status = Normalize(g.Status, "Active"),
                FirstName = Normalize(g.FirstName, string.Empty),
                LastName = NormalizeOptional(g.LastName),
                Gender = NormalizeOptional(g.Gender),
                DateOfBirth = g.DateOfBirth,
                MobileNumber = NormalizeOptional(g.MobileNumber),
                Email = NormalizeOptional(g.Email),
                Nationality = NormalizeOptional(g.Nationality),
                AddressLine = NormalizeOptional(g.AddressLine),
                City = NormalizeOptional(g.City),
                State = NormalizeOptional(g.State),
                Country = NormalizeOptional(g.Country),
                PostalCode = NormalizeOptional(g.PostalCode),
                Preferences = NormalizeOptional(g.Preferences),
                Remarks = NormalizeOptional(g.Remarks),
                DocumentId = g.DocumentId,
                DocumentTypeId = g.DocumentTypeId,
                DocumentNumber = NormalizeOptional(g.DocumentNumber),
                DocumentFileName = NormalizeOptional(g.DocumentFileName),
                DocumentFileUrl = NormalizeOptional(g.DocumentFileUrl),
                DocumentFileStoragePath = NormalizeOptional(g.DocumentFileStoragePath)
            }).ToList()
        }, cancellationToken);

        if (result.Conflict) throw new BookingOperationsConflictException(result.Message ?? "Booking was updated by another user.");
        if (!result.Updated) throw new BookingOperationsValidationException(result.Message ?? "Guest details could not be updated.");
        await AuditLogWriter.WriteAsync(_auditLogService, "BookingGuests", AuditLogWriter.Update, actorId, current.Booking.HotelId, bookingId, oldValue: new
        {
            Guests = current.Guests.Select(g => new { g.BookingGuestId, g.GuestId, g.GuestName, g.MobileNumber, g.IdentityVerified }),
            current.Booking.VehicleNumber,
            current.Booking.CheckInRemarks
        }, newValue: request, cancellationToken: cancellationToken);

        return await GetDetailAsync(bookingId, actorId, cancellationToken);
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

    private static void EnsureSafeIdentityEditable(string status)
    {
        if (!SafeIdentityEditableStatuses.Contains(status))
        {
            throw new BookingOperationsValidationException($"Booking status '{status}' does not allow customer or guest edits.");
        }
    }

    private static void ValidateCustomerEdit(BookingCustomerEditRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.MobileNumber)) errors["mobileNumber"] = ["Mobile number is required."];
        if (request.Email is { Length: > 0 } && !request.Email.Contains('@')) errors["email"] = ["Email is invalid."];
        if (request.CustomerTypeId is <= 0) errors["customerTypeId"] = ["Customer type is invalid."];
        if (errors.Count > 0) throw new BookingOperationsValidationException("Customer edit is invalid.", errors);
    }

    private static void ValidateGuestEdit(BookingGuestEditRequest request, BookingOperationsDetailRecord current)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.Guests.Count == 0)
        {
            errors["guests"] = ["At least one guest is required."];
        }

        var currentBookingGuestIds = current.Guests.Select(g => g.BookingGuestId).ToHashSet();
        var currentGuestIds = current.Guests.Select(g => g.GuestId).ToHashSet();
        var activePrimaryCount = request.Guests.Count(g => g.IsPrimaryGuest && !string.Equals(g.Status, "Cancelled", StringComparison.OrdinalIgnoreCase));
        if (activePrimaryCount != 1) errors["primaryGuest"] = ["Exactly one active primary guest is required."];

        for (var index = 0; index < request.Guests.Count; index++)
        {
            var guest = request.Guests[index];
            var prefix = $"guests[{index}]";
            if (!guest.BookingGuestId.HasValue || !currentBookingGuestIds.Contains(guest.BookingGuestId.Value)) errors[$"{prefix}.bookingGuestId"] = ["Booking guest id is invalid."];
            if (!guest.GuestId.HasValue || !currentGuestIds.Contains(guest.GuestId.Value)) errors[$"{prefix}.guestId"] = ["Guest id is invalid."];
            if (string.IsNullOrWhiteSpace(guest.FirstName)) errors[$"{prefix}.firstName"] = ["First name is required."];
            if (guest.IsPrimaryGuest && string.IsNullOrWhiteSpace(guest.MobileNumber)) errors[$"{prefix}.mobileNumber"] = ["Primary guest mobile number is required."];
            if (guest.DateOfBirth.HasValue && guest.DateOfBirth.Value > DateOnly.FromDateTime(DateTime.UtcNow)) errors[$"{prefix}.dateOfBirth"] = ["Date of birth cannot be a future date."];
            if (guest.Email is { Length: > 0 } && !guest.Email.Contains('@')) errors[$"{prefix}.email"] = ["Email is invalid."];
            if (guest.DocumentTypeId.HasValue && string.IsNullOrWhiteSpace(guest.DocumentNumber)) errors[$"{prefix}.documentNumber"] = ["Document number is required when document type is selected."];
            if (!guest.DocumentTypeId.HasValue && !string.IsNullOrWhiteSpace(guest.DocumentNumber)) errors[$"{prefix}.documentTypeId"] = ["Document type is required when document number is entered."];
        }

        if (errors.Count > 0) throw new BookingOperationsValidationException("Guest edit is invalid.", errors);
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
        RoomNumberSummary = record.RoomNumberSummary,
        BedTypeSummary = record.BedTypeSummary,
        Rooms = record.Rooms,
        Adults = record.Adults,
        Children = record.Children,
        Infants = record.Infants,
        RoomChargesAmount = record.RoomChargesAmount,
        ExtraChargesAmount = record.ExtraChargesAmount,
        TaxAmount = record.TaxAmount,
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
            VehicleNumber = record.Booking.VehicleNumber,
            CheckInRemarks = record.Booking.CheckInRemarks,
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
            City = g.City,
            State = g.State,
            Country = g.Country,
            PostalCode = g.PostalCode,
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
        RoomAssignments = record.RoomAssignments.Select(ra => new BookingOperationsRoomAssignment
        {
            AssignmentId = ra.AssignmentId,
            BookingId = ra.BookingId,
            BookingRoomLineId = ra.BookingRoomLineId,
            RoomId = ra.RoomId,
            GuestId = ra.GuestId,
            RoomNumber = ra.RoomNumber,
            RoomTypeName = ra.RoomTypeName,
            FloorName = ra.FloorName,
            GuestName = ra.GuestName,
            AssignedFromDate = ra.AssignedFromDate,
            AssignedToDate = ra.AssignedToDate,
            AssignmentStatus = ra.AssignmentStatus,
            AssignedOnUtc = ra.AssignedOnUtc,
            Remarks = ra.Remarks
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
            DocumentTypeId = d.DocumentTypeId,
            DocumentTypeName = d.DocumentTypeName,
            DocumentNumber = d.DocumentNumber,
            FileName = d.FileName,
            FileUrl = d.FileUrl,
            FileStoragePath = d.FileStoragePath,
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
        var canSafeIdentityEdit = SafeIdentityEditableStatuses.Contains(status);
        return new BookingOperationsPermissions
        {
            CanEdit = canBasicEdit,
            CanEditNotes = canBasicEdit,
            CanModifyCustomer = canSafeIdentityEdit,
            CanModifyGuest = canSafeIdentityEdit,
            CanEditGuestIdentity = canSafeIdentityEdit,
            CanModifyStay = string.Equals(status, "Confirmed", StringComparison.OrdinalIgnoreCase),
            CanModifyRate = string.Equals(status, "Confirmed", StringComparison.OrdinalIgnoreCase),
            CanCollectPayment = CollectPaymentStatuses.Contains(status),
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
