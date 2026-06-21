using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IGuestFolioService
{
    Task<ChargeTypeListResponse> GetChargeTypesAsync(Guid hotelId, ChargeTypeListQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<GuestFolioApiResponse<ChargeTypeDto>> CreateChargeTypeAsync(Guid hotelId, UpsertChargeTypeRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<GuestFolioApiResponse<ChargeTypeDto>> UpdateChargeTypeAsync(int chargeTypeId, UpsertChargeTypeRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<GuestFolioApiResponse<object>> DeactivateChargeTypeAsync(int chargeTypeId, Guid actorId, CancellationToken cancellationToken = default);
    Task<GuestFolioListResponse> GetFoliosAsync(Guid hotelId, GuestFolioListQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<GuestFolioDetailResponse> GetFolioByBookingAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default);
    Task<GuestFolioApiResponse<PostFolioChargeResponse>> PostChargeAsync(Guid folioId, PostFolioChargeRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<GuestFolioApiResponse<VoidFolioChargeResponse>> VoidChargeAsync(Guid chargeId, VoidFolioChargeRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<FolioStatementResponse> GetStatementAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class GuestFolioService : IGuestFolioService
{
    private static readonly HashSet<string> Categories = new(StringComparer.OrdinalIgnoreCase)
    {
        "Room", "FoodAndBeverage", "Laundry", "MiniBar", "Transport", "Spa", "Parking", "Damage", "Service", "Adjustment", "Other"
    };

    private static readonly HashSet<string> ChargeSources = new(StringComparer.OrdinalIgnoreCase)
    {
        "Manual", "POS", "Laundry", "MiniBar", "Restaurant", "RoomService", "Spa", "Transport", "System", "NightAudit"
    };

    private readonly IGuestFolioRepository _repository;
    private readonly ILogger<GuestFolioService> _logger;
    private readonly IAuditLogService? _auditLogService;
    private readonly IReportLabelLocalizationService _labels;

    public GuestFolioService(IGuestFolioRepository repository, ILogger<GuestFolioService> logger, IAuditLogService? auditLogService = null, IReportLabelLocalizationService? labels = null)
    {
        _repository = repository;
        _logger = logger;
        _auditLogService = auditLogService;
        _labels = labels ?? new ReportLabelLocalizationService();
    }

    public async Task<ChargeTypeListResponse> GetChargeTypesAsync(Guid hotelId, ChargeTypeListQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw new GuestFolioValidationException("Hotel is required.", Error("hotelId", "Hotel is required."));
        var result = await _repository.GetChargeTypesAsync(new ChargeTypeListCommand
        {
            HotelId = hotelId,
            Category = NormalizeOptional(query.Category),
            Status = NormalizeOptional(query.Status),
            Search = NormalizeOptional(query.Search),
            Page = Math.Max(1, query.Page),
            PageSize = Math.Clamp(query.PageSize <= 0 ? 25 : query.PageSize, 1, 100)
        }, cancellationToken);
        return new ChargeTypeListResponse { HotelId = hotelId, Items = result.Items.Select(Map).ToList(), TotalCount = result.TotalCount };
    }

    public async Task<GuestFolioApiResponse<ChargeTypeDto>> CreateChargeTypeAsync(Guid hotelId, UpsertChargeTypeRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw new GuestFolioValidationException("Hotel is required.", Error("hotelId", "Hotel is required."));
        var command = BuildChargeTypeCommand(request, actorId);
        await EnsureChargeTypeCodeIsUniqueAsync(command.ChargeTypeCode, null, cancellationToken);
        var record = await _repository.CreateChargeTypeAsync(command, cancellationToken);
        return new GuestFolioApiResponse<ChargeTypeDto> { Success = true, Message = _labels.Message("folio.chargeTypeCreated", "Charge type created successfully."), Data = Map(record!) };
    }

    public async Task<GuestFolioApiResponse<ChargeTypeDto>> UpdateChargeTypeAsync(int chargeTypeId, UpsertChargeTypeRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (chargeTypeId <= 0) throw new GuestFolioValidationException("Charge type is required.", Error("chargeTypeId", "Charge type is required."));
        var command = BuildChargeTypeCommand(request, actorId);
        await EnsureChargeTypeCodeIsUniqueAsync(command.ChargeTypeCode, chargeTypeId, cancellationToken);
        var record = await _repository.UpdateChargeTypeAsync(chargeTypeId, command, cancellationToken);
        return record is null
            ? throw new GuestFolioNotFoundException("Charge type was not found.")
            : new GuestFolioApiResponse<ChargeTypeDto> { Success = true, Message = _labels.Message("folio.chargeTypeUpdated", "Charge type updated successfully."), Data = Map(record) };
    }

    public async Task<GuestFolioApiResponse<object>> DeactivateChargeTypeAsync(int chargeTypeId, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (chargeTypeId <= 0) throw new GuestFolioValidationException("Charge type is required.", Error("chargeTypeId", "Charge type is required."));
        var deactivated = await _repository.DeactivateChargeTypeAsync(chargeTypeId, actorId, cancellationToken);
        if (!deactivated) throw new GuestFolioNotFoundException("Charge type was not found.");
        return new GuestFolioApiResponse<object> { Success = true, Message = _labels.Message("folio.chargeTypeDeactivated", "Charge type deactivated successfully."), Data = new { chargeTypeId } };
    }

    public async Task<GuestFolioListResponse> GetFoliosAsync(Guid hotelId, GuestFolioListQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw new GuestFolioValidationException("Hotel is required.", Error("hotelId", "Hotel is required."));
        var result = await _repository.GetFoliosAsync(new GuestFolioListCommand
        {
            HotelId = hotelId,
            FolioStatus = NormalizeOptional(query.FolioStatus),
            BookingStatus = NormalizeOptional(query.BookingStatus),
            CheckInFrom = query.CheckInFrom,
            CheckInTo = query.CheckInTo,
            CheckoutFrom = query.CheckoutFrom,
            CheckoutTo = query.CheckoutTo,
            GuestName = NormalizeOptional(query.GuestName),
            MobileNumber = NormalizeOptional(query.MobileNumber),
            RoomNumber = NormalizeOptional(query.RoomNumber),
            BookingNumber = NormalizeOptional(query.BookingNumber),
            BalanceStatus = NormalizeOptional(query.BalanceStatus),
            Page = Page(query.Page),
            PageSize = PageSize(query.PageSize)
        }, cancellationToken);
        return new GuestFolioListResponse { HotelId = hotelId, Items = result.Items.Select(Map).ToList(), TotalCount = result.TotalCount };
    }

    public async Task<GuestFolioDetailResponse> GetFolioByBookingAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (bookingId == Guid.Empty) throw new GuestFolioValidationException("Booking is required.", Error("bookingId", "Booking is required."));
        var record = await _repository.GetFolioByBookingAsync(bookingId, actorId, cancellationToken);
        return record is null ? throw new GuestFolioNotFoundException("Folio was not found.") : Map(record);
    }

    public async Task<GuestFolioApiResponse<PostFolioChargeResponse>> PostChargeAsync(Guid folioId, PostFolioChargeRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (folioId == Guid.Empty) errors["folioId"] = ["Folio is required."];
        if (request.ChargeTypeId <= 0) errors["chargeTypeId"] = ["Charge type is required."];
        if (string.IsNullOrWhiteSpace(request.Description)) errors["description"] = ["Description is required."];
        if (request.Quantity <= 0) errors["quantity"] = ["Quantity must be greater than zero."];
        if (request.UnitAmount < 0) errors["unitAmount"] = ["Unit amount cannot be negative."];
        if (request.DiscountAmount < 0) errors["discountAmount"] = ["Discount amount cannot be negative."];
        if (request.DiscountAmount > request.Quantity * request.UnitAmount) errors["discountAmount"] = ["Discount cannot exceed gross amount."];
        var chargeSource = Normalize(request.ChargeSource);
        if (!ChargeSources.Contains(chargeSource)) errors["chargeSource"] = ["Charge source is not supported."];
        var rowVersion = DecodeRowVersion(request.FolioRowVersion, "folioRowVersion", errors, required: false);
        if (errors.Count > 0) throw new GuestFolioValidationException("Charge request is invalid.", errors);

        var result = await _repository.PostChargeAsync(new PostFolioChargeCommand
        {
            FolioId = folioId,
            ActorId = actorId,
            FolioRowVersion = rowVersion,
            ChargeTypeId = request.ChargeTypeId,
            RoomId = request.RoomId,
            GuestId = request.GuestId,
            ServiceDate = request.ServiceDate,
            Description = Normalize(request.Description),
            Quantity = Money(request.Quantity),
            UnitAmount = Money(request.UnitAmount),
            DiscountAmount = Money(request.DiscountAmount),
            TaxProfileId = request.TaxProfileId,
            ChargeSource = chargeSource,
            SourceReferenceNumber = NormalizeOptional(request.SourceReferenceNumber),
            Remarks = NormalizeOptional(request.Remarks)
        }, cancellationToken);

        if (result is null) throw new GuestFolioNotFoundException("Folio was not found.");
        if (result.Conflict) throw new GuestFolioConflictException(result.Message ?? "Folio was updated by another user.");
        _logger.LogInformation("Folio charge posted for folio {FolioId} by {ActorId}", folioId, actorId);
        await AuditLogWriter.WriteAsync(_auditLogService, "FolioCharge", AuditLogWriter.Create, actorId, entityId: result.ChargeId, newValue: new
        {
            FolioId = folioId,
            result.ChargeId,
            request.ChargeTypeId,
            request.Description,
            request.Quantity,
            request.UnitAmount,
            request.DiscountAmount,
            request.ChargeSource
        }, cancellationToken: cancellationToken);
        return new GuestFolioApiResponse<PostFolioChargeResponse> { Success = true, Message = _labels.Message("folio.chargePosted", "Charge posted successfully."), Data = Map(result) };
    }

    public async Task<GuestFolioApiResponse<VoidFolioChargeResponse>> VoidChargeAsync(Guid chargeId, VoidFolioChargeRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (chargeId == Guid.Empty) errors["chargeId"] = ["Charge is required."];
        if (string.IsNullOrWhiteSpace(request.VoidReason)) errors["voidReason"] = ["Void reason is required."];
        var rowVersion = DecodeRowVersion(request.ChargeRowVersion, "chargeRowVersion", errors, required: false);
        if (errors.Count > 0) throw new GuestFolioValidationException("Void request is invalid.", errors);

        var result = await _repository.VoidChargeAsync(new VoidFolioChargeCommand
        {
            ChargeId = chargeId,
            ActorId = actorId,
            ChargeRowVersion = rowVersion,
            VoidReason = Normalize(request.VoidReason)
        }, cancellationToken);
        if (result is null) throw new GuestFolioNotFoundException("Charge was not found.");
        if (result.Conflict) throw new GuestFolioConflictException(result.Message ?? "Charge cannot be voided.");
        await AuditLogWriter.WriteAsync(_auditLogService, "FolioCharge", AuditLogWriter.Update, actorId, entityId: chargeId, newValue: new
        {
            ChargeId = chargeId,
            result.ChargeStatus,
            request.VoidReason
        }, cancellationToken: cancellationToken);
        return new GuestFolioApiResponse<VoidFolioChargeResponse> { Success = true, Message = _labels.Message("folio.chargeVoided", "Charge voided successfully."), Data = Map(result) };
    }

    public async Task<FolioStatementResponse> GetStatementAsync(Guid bookingId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var detail = await GetFolioByBookingAsync(bookingId, actorId, cancellationToken);
        var lines = new List<FolioStatementLineDto>();
        var balance = 0m;

        foreach (var roomCharge in detail.RoomCharges.OrderBy(c => c.StayDate))
        {
            balance = Money(balance + roomCharge.TotalAmount);
            lines.Add(new FolioStatementLineDto { Date = roomCharge.StayDate, Description = roomCharge.Description, Debit = roomCharge.TotalAmount, Balance = balance });
        }

        foreach (var charge in detail.Charges.Where(c => c.ChargeStatus.Equals("Posted", StringComparison.OrdinalIgnoreCase)).OrderBy(c => c.ServiceDate ?? DateOnly.FromDateTime(c.ChargeDateUtc)))
        {
            var date = charge.ServiceDate ?? DateOnly.FromDateTime(charge.ChargeDateUtc);
            balance = Money(balance + charge.NetAmount);
            lines.Add(new FolioStatementLineDto { Date = date, Description = charge.Description, Debit = charge.NetAmount, Balance = balance });
        }

        foreach (var payment in detail.Payments.Where(p => p.PaymentStatus.Equals("Success", StringComparison.OrdinalIgnoreCase)).OrderBy(p => p.PaidOnUtc ?? DateTime.MinValue))
        {
            var credit = payment.PaymentDirection.Equals("Out", StringComparison.OrdinalIgnoreCase) ? -payment.Amount : payment.Amount;
            balance = Money(balance - credit);
            lines.Add(new FolioStatementLineDto { Date = DateOnly.FromDateTime(payment.PaidOnUtc ?? DateTime.UtcNow), Description = payment.ReceiptNumber ?? payment.PaymentType, Credit = credit, Balance = balance });
        }

        return new FolioStatementResponse
        {
            BookingId = detail.BookingId,
            BookingNumber = detail.BookingNumber,
            FolioId = detail.FolioId,
            FolioNumber = detail.FolioNumber,
            FolioStatus = detail.FolioStatus,
            HotelId = detail.HotelId,
            HotelName = detail.HotelName,
            GuestName = detail.GuestName,
            MobileNumber = detail.MobileNumber,
            RoomNumber = detail.RoomNumber,
            RoomTypeName = detail.RoomTypeName,
            CheckInDate = detail.CheckInDate,
            CheckoutDate = detail.CheckoutDate,
            BookingStatus = detail.BookingStatus,
            PaymentStatus = detail.PaymentStatus,
            CurrencyCode = detail.CurrencyCode,
            RowVersion = detail.RowVersion,
            Summary = detail.Summary,
            RoomCharges = detail.RoomCharges,
            Charges = detail.Charges,
            Payments = detail.Payments,
            Lines = lines.OrderBy(line => line.Date).ToList()
        };
    }

    private static UpsertChargeTypeCommand BuildChargeTypeCommand(UpsertChargeTypeRequest request, Guid actorId)
    {
        var errors = new Dictionary<string, string[]>();
        var code = Normalize(request.ChargeTypeCode).ToUpperInvariant();
        var name = Normalize(request.ChargeTypeName);
        var category = Normalize(request.ChargeCategory);
        var status = Normalize(request.Status);

        if (string.IsNullOrWhiteSpace(code)) errors["chargeTypeCode"] = ["Charge type code is required."];
        if (string.IsNullOrWhiteSpace(name)) errors["chargeTypeName"] = ["Charge type name is required."];
        if (!Categories.Contains(category)) errors["chargeCategory"] = ["Charge category is not supported."];
        if (!status.Equals("Active", StringComparison.OrdinalIgnoreCase) && !status.Equals("Inactive", StringComparison.OrdinalIgnoreCase)) errors["status"] = ["Status must be Active or Inactive."];
        if (request.DefaultRate < 0) errors["defaultRate"] = ["Default rate cannot be negative."];
        if (errors.Count > 0) throw new GuestFolioValidationException("Charge type request is invalid.", errors);

        return new UpsertChargeTypeCommand
        {
            ActorId = actorId,
            ChargeTypeCode = code,
            ChargeTypeName = name,
            ChargeCategory = category,
            DefaultTaxProfileId = request.DefaultTaxProfileId,
            DefaultRate = request.DefaultRate.HasValue ? Money(request.DefaultRate.Value) : null,
            IsTaxable = request.IsTaxable,
            AllowManualRate = request.AllowManualRate,
            RequiresQuantity = request.RequiresQuantity,
            IsRefundable = request.IsRefundable,
            DisplayOrder = request.DisplayOrder,
            Status = status,
            Description = NormalizeOptional(request.Description)
        };
    }

    private async Task EnsureChargeTypeCodeIsUniqueAsync(string code, int? currentId, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetChargeTypesAsync(new ChargeTypeListCommand { Search = code }, cancellationToken);
        if (existing.Items.Any(item => item.ChargeTypeCode.Equals(code, StringComparison.OrdinalIgnoreCase) && item.Id != currentId))
        {
            throw new GuestFolioConflictException("Charge type code already exists.");
        }
    }

    private static ChargeTypeDto Map(ChargeTypeRecord record) => new()
    {
        Id = record.Id,
        ChargeTypeCode = record.ChargeTypeCode,
        ChargeTypeName = record.ChargeTypeName,
        ChargeCategory = record.ChargeCategory,
        DefaultTaxProfileId = record.DefaultTaxProfileId,
        DefaultRate = record.DefaultRate,
        IsTaxable = record.IsTaxable,
        AllowManualRate = record.AllowManualRate,
        RequiresQuantity = record.RequiresQuantity,
        IsRefundable = record.IsRefundable,
        DisplayOrder = record.DisplayOrder,
        Status = record.Status,
        Description = record.Description
    };

    private static GuestFolioListItemDto Map(GuestFolioListItemRecord record) => new()
    {
        FolioId = record.FolioId,
        BookingId = record.BookingId,
        FolioNumber = record.FolioNumber,
        BookingNumber = record.BookingNumber,
        GuestName = record.GuestName,
        MobileNumber = record.MobileNumber,
        RoomNumber = record.RoomNumber,
        CheckInDate = record.CheckInDate,
        CheckoutDate = record.CheckoutDate,
        BookingStatus = record.BookingStatus,
        FolioStatus = record.FolioStatus,
        CurrencyCode = record.CurrencyCode,
        RoomCharges = record.RoomCharges,
        ExtraCharges = record.ExtraCharges,
        Payments = record.Payments,
        Balance = record.Balance
    };

    private static GuestFolioDetailResponse Map(GuestFolioDetailRecord record) => new()
    {
        BookingId = record.BookingId,
        BookingNumber = record.BookingNumber,
        FolioId = record.FolioId,
        FolioNumber = record.FolioNumber,
        FolioStatus = record.FolioStatus,
        HotelId = record.HotelId,
        HotelName = record.HotelName,
        GuestName = record.GuestName,
        GuestAddress = record.GuestAddress,
        MobileNumber = record.MobileNumber,
        RoomNumber = record.RoomNumber,
        RoomTypeName = record.RoomTypeName,
        CheckInDate = record.CheckInDate,
        CheckoutDate = record.CheckoutDate,
        BookingStatus = record.BookingStatus,
        PaymentStatus = record.PaymentStatus,
        CurrencyCode = record.CurrencyCode,
        RowVersion = EncodeRowVersion(record.RowVersion),
        Summary = new GuestFolioSummaryDto
        {
            RoomCharges = record.Summary.RoomCharges,
            ExtraCharges = record.Summary.ExtraCharges,
            TaxAmount = record.Summary.TaxAmount,
            DiscountAmount = record.Summary.DiscountAmount,
            TotalCharges = record.Summary.TotalCharges,
            Payments = record.Summary.Payments,
            Balance = record.Summary.Balance
        },
        RoomCharges = record.RoomCharges.Select(c => new FolioRoomChargeDto { StayDate = c.StayDate, Description = c.Description, RoomRate = c.RoomRate, DiscountAmount = c.DiscountAmount, TaxAmount = c.TaxAmount, TotalAmount = c.TotalAmount }).ToList(),
        Charges = record.Charges.Select(c => new FolioChargeDto { ChargeId = c.ChargeId, ChargeDateUtc = c.ChargeDateUtc, ServiceDate = c.ServiceDate, ChargeTypeId = c.ChargeTypeId, ChargeTypeName = c.ChargeTypeName, Description = c.Description, Quantity = c.Quantity, UnitAmount = c.UnitAmount, GrossAmount = c.GrossAmount, DiscountAmount = c.DiscountAmount, TaxPercentage = c.TaxPercentage, TaxAmount = c.TaxAmount, NetAmount = c.NetAmount, ChargeSource = c.ChargeSource, ChargeStatus = c.ChargeStatus, SourceReferenceNumber = c.SourceReferenceNumber, PostedByName = c.PostedByName, RowVersion = EncodeRowVersion(c.RowVersion) }).ToList(),
        Payments = record.Payments.Select(p => new FolioPaymentDto { PaymentId = p.PaymentId, ReceiptNumber = p.ReceiptNumber, PaymentType = p.PaymentType, PaymentMethod = p.PaymentMethod, PaymentDirection = p.PaymentDirection, Amount = p.Amount, PaymentStatus = p.PaymentStatus, PaidOnUtc = p.PaidOnUtc, Reference = p.Reference }).ToList()
    };

    private static PostFolioChargeResponse Map(PostFolioChargeResult result) => new()
    {
        ChargeId = result.ChargeId,
        GrossAmount = result.GrossAmount,
        TaxAmount = result.TaxAmount,
        NetAmount = result.NetAmount,
        FolioBalance = result.FolioBalance,
        FolioRowVersion = EncodeRowVersion(result.FolioRowVersion)
    };

    private static VoidFolioChargeResponse Map(VoidFolioChargeResult result) => new()
    {
        ChargeId = result.ChargeId,
        ChargeStatus = result.ChargeStatus,
        FolioBalance = result.FolioBalance,
        FolioRowVersion = EncodeRowVersion(result.FolioRowVersion)
    };

    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };
    private static string Normalize(string? value) => value?.Trim() ?? string.Empty;
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int Page(int page) => page < 1 ? 1 : page;
    private static int PageSize(int pageSize) => pageSize < 1 ? 25 : Math.Min(pageSize, 100);
    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    private static string EncodeRowVersion(byte[]? rowVersion) => rowVersion is { Length: > 0 } ? Convert.ToBase64String(rowVersion) : string.Empty;

    private static byte[] DecodeRowVersion(string? value, string fieldName, Dictionary<string, string[]> errors, bool required)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            if (required) errors[fieldName] = ["Row version is required."];
            return [];
        }

        try { return Convert.FromBase64String(value); }
        catch (FormatException)
        {
            errors[fieldName] = ["Row version is invalid."];
            return [];
        }
    }
}

public sealed class GuestFolioValidationException : Exception
{
    public GuestFolioValidationException(string message, IDictionary<string, string[]> errors) : base(message) => Errors = errors;
    public IDictionary<string, string[]> Errors { get; }
}

public sealed class GuestFolioNotFoundException : Exception
{
    public GuestFolioNotFoundException(string message) : base(message) { }
}

public sealed class GuestFolioConflictException : Exception
{
    public GuestFolioConflictException(string message) : base(message) { }
}
