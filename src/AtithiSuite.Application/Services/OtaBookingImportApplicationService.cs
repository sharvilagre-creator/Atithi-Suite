using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IOtaBookingImportApplicationService
{
    Task<OtaBookingImportApplicationResult> CreateBookingAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        Guid actorId,
        CancellationToken cancellationToken = default);

    Task<OtaBookingImportApplicationResult> CancelBookingAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        Guid bookingId,
        Guid actorId,
        CancellationToken cancellationToken = default);
}

public sealed record OtaBookingImportApplicationResult(
    bool Success,
    Guid? BookingId,
    string? BookingNumber,
    string? BookingStatus,
    string? NeedsReviewReason,
    string? SuggestedAction)
{
    public static OtaBookingImportApplicationResult Created(Guid bookingId, string? bookingNumber, string? bookingStatus) =>
        new(true, bookingId, bookingNumber, bookingStatus, null, null);

    public static OtaBookingImportApplicationResult Cancelled(Guid bookingId, string? bookingNumber, string? bookingStatus) =>
        new(true, bookingId, bookingNumber, bookingStatus, null, null);

    public static OtaBookingImportApplicationResult NeedsReview(string reason, string suggestedAction) =>
        new(false, null, null, null, reason, suggestedAction);
}

public sealed class OtaBookingImportApplicationService : IOtaBookingImportApplicationService
{
    private readonly INewReservationService _reservationService;
    private readonly IBookingLifecycleService _bookingLifecycleService;
    private readonly IOtaRepository _otaRepository;
    private readonly IOtaBookingImportLookupRepository _lookupRepository;
    private readonly ILogger<OtaBookingImportApplicationService> _logger;

    public OtaBookingImportApplicationService(
        INewReservationService reservationService,
        IBookingLifecycleService bookingLifecycleService,
        IOtaRepository otaRepository,
        IOtaBookingImportLookupRepository lookupRepository,
        ILogger<OtaBookingImportApplicationService> logger)
    {
        _reservationService = reservationService;
        _bookingLifecycleService = bookingLifecycleService;
        _otaRepository = otaRepository;
        _lookupRepository = lookupRepository;
        _logger = logger;
    }

    public async Task<OtaBookingImportApplicationResult> CreateBookingAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var requestResult = await BuildReservationRequestAsync(import, connection, cancellationToken);
        if (!requestResult.Success)
        {
            return OtaBookingImportApplicationResult.NeedsReview(requestResult.Reason!, requestResult.SuggestedAction!);
        }

        try
        {
            var booking = await _reservationService.CreateAsync(requestResult.Request!, actorId, cancellationToken);
            return OtaBookingImportApplicationResult.Created(booking.BookingId, booking.BookingNumber, booking.BookingStatus);
        }
        catch (NewReservationValidationException ex)
        {
            return NeedsReviewFromException("OTA booking could not pass PMS reservation validation.", ex.Errors);
        }
        catch (NewReservationConflictException ex)
        {
            return NeedsReviewFromException("OTA booking conflicts with PMS availability, policy, or payment rules.", ex.Errors);
        }
        catch (NewReservationNotFoundException ex)
        {
            return OtaBookingImportApplicationResult.NeedsReview(ex.Message, "Review OTA mapping, rate plan, and hotel setup, then retry import.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OTA booking import failed for reservation {ExternalReservationId}", import.ExternalReservationId);
            return OtaBookingImportApplicationResult.NeedsReview(
                "OTA booking could not be created in PMS.",
                "Review the import error, PMS booking setup, and OTA partner mapping, then retry import.");
        }
    }

    public async Task<OtaBookingImportApplicationResult> CancelBookingAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        Guid bookingId,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var reason = $"{connection.ChannelName} cancellation for OTA reservation {import.ExternalReservationId}.";
            var quote = await _bookingLifecycleService.QuoteCancellationAsync(
                bookingId,
                new CancellationQuoteRequest
                {
                    CancellationReason = reason,
                    CancelledOnUtc = DateTime.UtcNow
                },
                actorId,
                cancellationToken);

            if (string.IsNullOrWhiteSpace(quote.RowVersion))
            {
                return OtaBookingImportApplicationResult.NeedsReview(
                    "PMS booking row version was not available for OTA cancellation.",
                    "Open the booking, verify the latest status, and cancel manually if eligible.");
            }

            var cancelled = await _bookingLifecycleService.CancelAsync(
                bookingId,
                new CancelBookingRequest
                {
                    RowVersion = quote.RowVersion,
                    CancellationReason = reason,
                    CancellationRemarks = import.ExternalReservationCode
                },
                actorId,
                cancellationToken);

            return OtaBookingImportApplicationResult.Cancelled(cancelled.BookingId, cancelled.BookingNumber, cancelled.BookingStatus);
        }
        catch (BookingLifecycleValidationException ex)
        {
            return OtaBookingImportApplicationResult.NeedsReview(ex.Message, "Review the booking lifecycle status and cancel manually if eligible.");
        }
        catch (BookingLifecycleConflictException ex)
        {
            return OtaBookingImportApplicationResult.NeedsReview(ex.Message, "Refresh the booking and retry the OTA cancellation.");
        }
        catch (BookingLifecycleNotFoundException ex)
        {
            return OtaBookingImportApplicationResult.NeedsReview(ex.Message, "Link the OTA reservation to the correct PMS booking, then retry cancellation.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OTA cancellation failed for booking {BookingId}, reservation {ExternalReservationId}", bookingId, import.ExternalReservationId);
            return OtaBookingImportApplicationResult.NeedsReview(
                "OTA cancellation could not be applied to the PMS booking.",
                "Review the booking lifecycle, cancellation policy, and import error, then retry.");
        }
    }

    private async Task<ReservationRequestBuildResult> BuildReservationRequestAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        CancellationToken cancellationToken)
    {
        if (import.CheckInDate is null || import.CheckoutDate is null || import.CheckoutDate <= import.CheckInDate)
        {
            return ReservationRequestBuildResult.NeedsReview("OTA stay dates are missing or invalid.", "Correct the OTA payload or create the PMS booking manually.");
        }

        var guestName = Normalize(import.GuestName);
        if (guestName is null)
        {
            return ReservationRequestBuildResult.NeedsReview("OTA guest name is missing.", "Add guest details or create the PMS booking manually.");
        }

        var guestMobile = Normalize(import.GuestMobile);
        if (guestMobile is null)
        {
            return ReservationRequestBuildResult.NeedsReview("OTA guest mobile number is missing.", "Add guest contact details or create the PMS booking manually.");
        }

        var roomMapping = await ResolveRoomMappingAsync(import, cancellationToken);
        if (roomMapping is null)
        {
            return ReservationRequestBuildResult.NeedsReview("OTA room type is not mapped to a PMS room type.", "Complete OTA room mapping, then retry import.");
        }

        var rateMapping = await ResolveRateMappingAsync(import, roomMapping, cancellationToken);
        if (rateMapping is null)
        {
            return ReservationRequestBuildResult.NeedsReview("OTA rate plan is not mapped to a PMS rate plan.", "Complete OTA rate mapping, then retry import.");
        }

        var bookingSourceId = await ResolveBookingSourceIdAsync(cancellationToken);
        if (bookingSourceId is null)
        {
            return ReservationRequestBuildResult.NeedsReview("OTA booking source master is not configured.", "Create an active booking source with code OTA, then retry import.");
        }

        var customerTypeId = await ResolveCustomerTypeIdAsync(cancellationToken);
        if (customerTypeId is null)
        {
            return ReservationRequestBuildResult.NeedsReview("OTA customer type master is not configured.", "Create an active customer type with code OTA, then retry import.");
        }

        var guestTypeId = await ResolveGuestTypeIdAsync(cancellationToken);
        if (guestTypeId is null)
        {
            return ReservationRequestBuildResult.NeedsReview("Default adult guest type master is not configured.", "Create an active ADULT guest type, then retry import.");
        }

        var travelAgentId = await ResolveTravelAgentIdAsync(connection, cancellationToken);
        if (travelAgentId is null)
        {
            return ReservationRequestBuildResult.NeedsReview(
                $"{connection.ChannelName} OTA partner master is not configured for this hotel.",
                "Create an active Travel Agents / OTA master row for this channel, then retry import.");
        }

        var (firstName, lastName) = SplitGuestName(guestName);
        var adults = Math.Max(1, import.Adults ?? 1);
        var children = Math.Max(0, import.Children ?? 0);
        var request = new NewReservationRequest
        {
            HotelId = import.HotelId,
            BookingType = "OTA",
            BookingSourceId = bookingSourceId.Value,
            TravelAgentId = travelAgentId,
            SourceReferenceNumber = import.ExternalReservationId,
            RoomTypeId = roomMapping.RoomTypeId,
            RatePlanId = rateMapping.RatePlanId,
            CheckInDate = import.CheckInDate.Value,
            CheckoutDate = import.CheckoutDate.Value,
            Adults = adults,
            Children = children,
            Rooms = 1,
            TotalRooms = 1,
            CurrencyCode = string.IsNullOrWhiteSpace(import.CurrencyCode) ? "INR" : import.CurrencyCode.Trim(),
            PaymentOption = IsExternallySettled(import.PaymentCollectType) ? "TravelAgentCredit" : "PayAtHotel",
            BookingAction = "ConfirmBooking",
            ConfirmBooking = true,
            SendEmail = false,
            SendSms = false,
            SendWhatsApp = false,
            SpecialRequests = BuildSpecialRequest(import),
            Remarks = $"Imported from {connection.ChannelName} reservation {import.ExternalReservationId}.",
            Customer = new NewReservationCustomerInput
            {
                CustomerTypeId = customerTypeId.Value,
                FirstName = firstName,
                LastName = lastName,
                Phone = guestMobile,
                MobileNumber = guestMobile,
                Email = Normalize(import.GuestEmail)
            },
            Guests =
            [
                new()
                {
                    GuestInputId = 1,
                    GuestTypeId = guestTypeId.Value,
                    FirstName = firstName,
                    LastName = lastName,
                    IsPrimary = true,
                    IsPrimaryGuest = true,
                    IsBooker = true,
                    IsPayer = true,
                    Phone = guestMobile,
                    MobileNumber = guestMobile,
                    Email = Normalize(import.GuestEmail),
                    RoomLineIndex = 0,
                    RoomLineNumber = 1
                }
            ],
            RoomLines =
            [
                new()
                {
                    LineNumber = 1,
                    RoomTypeId = roomMapping.RoomTypeId,
                    RatePlanId = rateMapping.RatePlanId,
                    NumberOfRooms = 1,
                    Adults = adults,
                    Children = children
                }
            ]
        };

        return ReservationRequestBuildResult.Ok(request);
    }

    private async Task<OtaRoomTypeMappingRecord?> ResolveRoomMappingAsync(OtaReservationImportRecord import, CancellationToken cancellationToken)
    {
        var roomMappings = await _otaRepository.ListRoomTypeMappingsAsync(import.OtaConnectionId, cancellationToken);
        var active = roomMappings.Where(item => item.IsActive).ToList();
        if (!string.IsNullOrWhiteSpace(import.ExternalRoomTypeCode))
        {
            return active.FirstOrDefault(item => item.ExternalRoomTypeCode.Equals(import.ExternalRoomTypeCode, StringComparison.OrdinalIgnoreCase));
        }

        return active.Count == 1 ? active[0] : null;
    }

    private async Task<OtaRatePlanMappingRecord?> ResolveRateMappingAsync(
        OtaReservationImportRecord import,
        OtaRoomTypeMappingRecord roomMapping,
        CancellationToken cancellationToken)
    {
        var rateMappings = await _otaRepository.ListRatePlanMappingsAsync(import.OtaConnectionId, cancellationToken);
        var active = rateMappings.Where(item => item.IsActive).ToList();
        if (!string.IsNullOrWhiteSpace(import.ExternalRatePlanCode))
        {
            return active.FirstOrDefault(item =>
                item.ExternalRatePlanCode.Equals(import.ExternalRatePlanCode, StringComparison.OrdinalIgnoreCase) &&
                (string.IsNullOrWhiteSpace(item.ExternalRoomTypeCode) ||
                 string.IsNullOrWhiteSpace(import.ExternalRoomTypeCode) ||
                 item.ExternalRoomTypeCode.Equals(import.ExternalRoomTypeCode, StringComparison.OrdinalIgnoreCase)));
        }

        var roomScoped = active.Where(item =>
            item.OtaRoomTypeMappingId == roomMapping.OtaRoomTypeMappingId ||
            (!string.IsNullOrWhiteSpace(item.ExternalRoomTypeCode) &&
             item.ExternalRoomTypeCode.Equals(roomMapping.ExternalRoomTypeCode, StringComparison.OrdinalIgnoreCase))).ToList();
        return roomScoped.Count == 1 ? roomScoped[0] : active.Count == 1 ? active[0] : null;
    }

    private async Task<int?> ResolveBookingSourceIdAsync(CancellationToken cancellationToken)
    {
        return await _lookupRepository.ResolveBookingSourceIdAsync(cancellationToken);
    }

    private async Task<int?> ResolveCustomerTypeIdAsync(CancellationToken cancellationToken)
    {
        return await _lookupRepository.ResolveCustomerTypeIdAsync(cancellationToken);
    }

    private async Task<int?> ResolveGuestTypeIdAsync(CancellationToken cancellationToken)
    {
        return await _lookupRepository.ResolveGuestTypeIdAsync(cancellationToken);
    }

    private async Task<Guid?> ResolveTravelAgentIdAsync(OtaHotelConnectionRecord connection, CancellationToken cancellationToken)
    {
        return await _lookupRepository.ResolveTravelAgentIdAsync(
            connection.HotelId,
            connection.ChannelCode,
            connection.ChannelName,
            connection.ExternalHotelCode,
            cancellationToken);
    }

    private static OtaBookingImportApplicationResult NeedsReviewFromException(string prefix, Dictionary<string, string[]> errors)
    {
        var detail = errors.SelectMany(item => item.Value).FirstOrDefault();
        var reason = string.IsNullOrWhiteSpace(detail) ? prefix : $"{prefix} {detail}";
        return OtaBookingImportApplicationResult.NeedsReview(reason, "Correct PMS booking prerequisites, then retry OTA import.");
    }

    private static (string FirstName, string? LastName) SplitGuestName(string guestName)
    {
        var parts = guestName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length == 0
            ? ("OTA Guest", null)
            : (parts[0], parts.Length > 1 ? parts[1] : null);
    }

    private static string? BuildSpecialRequest(OtaReservationImportRecord import)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(import.ExternalReservationCode))
        {
            parts.Add($"OTA code: {import.ExternalReservationCode}");
        }

        if (import.TotalAmount.HasValue)
        {
            parts.Add($"OTA amount: {import.TotalAmount.Value:0.00} {import.CurrencyCode}");
        }

        if (!string.IsNullOrWhiteSpace(import.PaymentCollectType))
        {
            parts.Add($"Payment collect: {import.PaymentCollectType}");
        }

        return parts.Count == 0 ? null : string.Join("; ", parts);
    }

    private static bool IsExternallySettled(string? paymentCollectType)
    {
        var normalized = Normalize(paymentCollectType)?.Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant();
        return normalized is "OTACOLLECT" or "PREPAID" or "CORPORATECOLLECT" or "TRAVELAGENTCOLLECT";
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record ReservationRequestBuildResult(
        bool Success,
        NewReservationRequest? Request,
        string? Reason,
        string? SuggestedAction)
    {
        public static ReservationRequestBuildResult Ok(NewReservationRequest request) =>
            new(true, request, null, null);

        public static ReservationRequestBuildResult NeedsReview(string reason, string suggestedAction) =>
            new(false, null, reason, suggestedAction);
    }
}

public sealed class UnavailableOtaBookingImportApplicationService : IOtaBookingImportApplicationService
{
    public Task<OtaBookingImportApplicationResult> CreateBookingAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        Guid actorId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(OtaBookingImportApplicationResult.NeedsReview(
            "PMS booking import service is not available.",
            "Retry after OTA booking import service registration is restored."));

    public Task<OtaBookingImportApplicationResult> CancelBookingAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        Guid bookingId,
        Guid actorId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(OtaBookingImportApplicationResult.NeedsReview(
            "PMS booking cancellation service is not available.",
            "Retry after OTA booking import service registration is restored."));
}
