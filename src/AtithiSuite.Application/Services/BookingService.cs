using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Availability;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IBookingService
{
    Task<BookingDto?> CreateAsync(CreateBookingRequest request, Guid customerId);
    Task<BookingDto?> ConfirmAsync(Guid bookingId, string transactionId, string provider);
    Task<(bool Success, string? Error)> CancelAsync(Guid bookingId, Guid requesterId);
    Task<int> ExpirePendingAsync(int olderThanMinutes = 30);
    Task<List<BookingSummaryDto>> GetMyBookingsAsync(Guid customerId);
    Task<BookingDto?> GetByIdAsync(Guid bookingId, Guid requesterId);
    Task<List<BookingDto>> GetByHotelAsync(Guid hotelId, Guid ownerId);
    Task<OwnerDashboardDto> GetOwnerDashboardAsync(Guid ownerId);
    Task<AdminStatsDto> GetAdminStatsAsync();
}

public class BookingService : IBookingService
{
    private const int DefaultPendingHoldMinutes = 30;

    private readonly IBookingRepository _bookingRepo;
    private readonly IHotelRepository _hotelRepo;
    private readonly IRoomRepository _roomRepo;
    private readonly IAvailabilitySearchService _availabilitySearchService;
    private readonly IBookingQuoteService _bookingQuoteService;
    private readonly IOtaAriSyncService? _otaAriSyncService;

    public BookingService(
        IBookingRepository bookingRepo,
        IHotelRepository hotelRepo,
        IRoomRepository roomRepo,
        IAvailabilitySearchService availabilitySearchService,
        IBookingQuoteService bookingQuoteService,
        IOtaAriSyncService? otaAriSyncService = null)
    {
        _bookingRepo = bookingRepo;
        _hotelRepo   = hotelRepo;
        _roomRepo    = roomRepo;
        _availabilitySearchService = availabilitySearchService;
        _bookingQuoteService = bookingQuoteService;
        _otaAriSyncService = otaAriSyncService;
    }

    public async Task<BookingDto?> CreateAsync(CreateBookingRequest req, Guid customerId)
    {
        await ExpirePendingAsync(DefaultPendingHoldMinutes);

        var roomType = await _roomRepo.GetRoomTypeByIdAsync(req.RoomTypeId);
        if (roomType is null || !roomType.IsActive || roomType.HotelId != req.HotelId) return null;
        if (req.Adults > roomType.MaxAdults) return null;

        var nights     = req.CheckOutDate.DayNumber - req.CheckInDate.DayNumber;
        if (nights <= 0) return null;

        decimal baseAmount;
        decimal gst;
        decimal total;

        if (req.RatePlanId.HasValue && req.RatePlanId.Value != Guid.Empty)
        {
            BookingQuoteResponse quote;
            try
            {
                quote = await _bookingQuoteService.QuoteAsync(new BookingQuoteRequest
                {
                    HotelId = req.HotelId,
                    RoomTypeId = req.RoomTypeId,
                    RatePlanId = req.RatePlanId.Value,
                    CheckInDate = req.CheckInDate,
                    CheckoutDate = req.CheckOutDate,
                    Adults = req.Adults <= 0 ? 1 : req.Adults,
                    Children = Math.Max(0, req.Children),
                    Rooms = req.Rooms <= 0 ? 1 : req.Rooms,
                    ExtraBeds = Math.Max(0, req.ExtraBeds),
                    PromoCode = req.PromoCode,
                    AvailabilityOptionId = req.AvailabilityOptionId
                });
            }
            catch (BookingQuoteValidationException)
            {
                return null;
            }
            catch (BookingQuoteNotFoundException)
            {
                return null;
            }

            baseAmount = quote.RoomCharges + quote.ExtraAdultAmount + quote.ExtraChildAmount + quote.ExtraBedAmount - quote.DiscountAmount;
            gst = quote.TaxAmount;
            total = quote.GrandTotalAmount;
        }
        else
        {
            var availability = await _availabilitySearchService.SearchAsync(new AvailabilitySearchRequest
            {
                HotelId = req.HotelId,
                CheckInDate = req.CheckInDate,
                CheckoutDate = req.CheckOutDate,
                Adults = req.Adults <= 0 ? 1 : req.Adults,
                Children = Math.Max(0, req.Children),
                Rooms = req.Rooms <= 0 ? 1 : req.Rooms,
                RoomTypeId = req.RoomTypeId
            });
            var selectedOption = availability.Items.FirstOrDefault();
            if (selectedOption is null) return null;

            baseAmount = selectedOption.BaseRate;
            gst = selectedOption.Tax;
            total = selectedOption.TotalAmount;
        }

        var booking = new Booking
        {
            BookingId    = Guid.NewGuid(),
            HotelId      = req.HotelId,
            UserId       = customerId,
            CheckInDate  = req.CheckInDate,
            CheckOutDate = req.CheckOutDate,
            BookingStatus = "PendingPayment",
            BaseAmount   = baseAmount,
            GstAmount    = gst,
            TotalAmount  = total,
            CreatedAt    = DateTime.UtcNow
        };

        var bookingId = await _bookingRepo.CreateAsync(booking, req.RoomTypeId);
        if (bookingId == Guid.Empty) return null;

        var result = await _bookingRepo.GetByIdAsync(booking.BookingId);
        await QueueOtaSyncQuietlyAsync(req.HotelId, "Booking", booking.BookingId, customerId);
        return result is null ? null : MapToDto(result);
    }

    public async Task<BookingDto?> ConfirmAsync(Guid bookingId, string transactionId, string provider)
    {
        var booking = await _bookingRepo.GetByIdAsync(bookingId);
        if (booking is null) return null;

        await _bookingRepo.UpdateStatusAsync(bookingId, "Confirmed");

        // Payment record is created by PaymentsController
        var updated = await _bookingRepo.GetByIdAsync(bookingId);
        if (updated is not null)
        {
            await QueueOtaSyncQuietlyAsync(updated.HotelId, "BookingConfirmation", bookingId, requesterId: updated.UserId);
        }

        return updated is null ? null : MapToDto(updated);
    }

    public async Task<(bool Success, string? Error)> CancelAsync(Guid bookingId, Guid requesterId)
    {
        var booking = await _bookingRepo.GetByIdAsync(bookingId);
        if (booking is null) return (false, "Booking not found.");
        if (booking.UserId != requesterId) return (false, "Access denied.");
        if (booking.BookingStatus is not ("PendingPayment" or "Hold" or "Confirmed"))
            return (false, "Only pending, hold, or confirmed bookings can be cancelled.");

        if (booking.BookingStatus is "PendingPayment" or "Hold")
        {
            await _bookingRepo.UpdateStatusAndReleaseInventoryAsync(bookingId, "Cancelled");
            await QueueOtaSyncQuietlyAsync(booking.HotelId, "BookingCancellation", bookingId, requesterId);
            return (true, null);
        }

        var hoursUntilCheckIn = (booking.CheckInDate.ToDateTime(TimeOnly.MinValue) - DateTime.UtcNow).TotalHours;
        if (hoursUntilCheckIn < 24)
            return (false, "Cancellation is not allowed within 24 hours of check-in.");

        await _bookingRepo.UpdateStatusAndReleaseInventoryAsync(bookingId, "Cancelled");
        await QueueOtaSyncQuietlyAsync(booking.HotelId, "BookingCancellation", bookingId, requesterId);
        return (true, null);
    }

    private async Task QueueOtaSyncQuietlyAsync(Guid hotelId, string relatedEntityType, Guid relatedEntityId, Guid requesterId)
    {
        if (_otaAriSyncService is null)
        {
            return;
        }

        try
        {
            await _otaAriSyncService.QueuePostCommitAriSyncAsync(hotelId, relatedEntityType, relatedEntityId, requesterId, CancellationToken.None);
        }
        catch
        {
            // OTA queue hooks must not roll back the core booking transaction path.
        }
    }

    public async Task<int> ExpirePendingAsync(int olderThanMinutes = DefaultPendingHoldMinutes)
    {
        if (olderThanMinutes <= 0) olderThanMinutes = DefaultPendingHoldMinutes;

        var cutoffUtc = DateTime.UtcNow.AddMinutes(-olderThanMinutes);
        return await _bookingRepo.ExpirePendingBookingsAsync(cutoffUtc);
    }

    public async Task<List<BookingSummaryDto>> GetMyBookingsAsync(Guid customerId)
    {
        var bookings = await _bookingRepo.GetByCustomerAsync(customerId);
        return bookings.Select(b => new BookingSummaryDto
        {
            BookingId    = b.BookingId,
            HotelName    = b.Hotel.Name,
            CheckInDate  = b.CheckInDate,
            CheckOutDate = b.CheckOutDate,
            Status       = b.BookingStatus,
            TotalAmount  = b.TotalAmount
        }).ToList();
    }

    public async Task<BookingDto?> GetByIdAsync(Guid bookingId, Guid requesterId)
    {
        var booking = await _bookingRepo.GetByIdAsync(bookingId);
        if (booking is null) return null;
        if (booking.UserId != requesterId) return null;
        return MapToDto(booking);
    }

    public async Task<List<BookingDto>> GetByHotelAsync(Guid hotelId, Guid ownerId)
    {
        var hotel = await _hotelRepo.GetByIdAsync(hotelId);
        if (hotel is null || hotel.OwnerId != ownerId) return new List<BookingDto>();

        var bookings = await _bookingRepo.GetByHotelAsync(hotelId);
        return bookings.Select(MapToDto).ToList();
    }

    public async Task<OwnerDashboardDto> GetOwnerDashboardAsync(Guid ownerId)
    {
        // Delegated to BookingRepository Dapper query
        return new OwnerDashboardDto();
    }

    public async Task<AdminStatsDto> GetAdminStatsAsync()
    {
        // Delegated to BookingRepository Dapper query
        return new AdminStatsDto();
    }

    private static (decimal gst, decimal total) CalculateGst(decimal baseAmount)
    {
        var rate = baseAmount < 7500m ? 0.12m : 0.18m;
        var gst  = Math.Round(baseAmount * rate, 2);
        return (gst, baseAmount + gst);
    }

    private static BookingDto MapToDto(Booking b) => new()
    {
        BookingId    = b.BookingId,
        HotelId      = b.HotelId,
        HotelName    = b.Hotel?.Name ?? string.Empty,
        City         = b.Hotel?.PrimaryAddress?.City,
        UserId       = b.UserId,
        GuestName    = b.User is null ? string.Empty : $"{b.User.FirstName} {b.User.LastName}".Trim(),
        CheckInDate  = b.CheckInDate,
        CheckOutDate = b.CheckOutDate,
        Nights       = b.CheckOutDate.DayNumber - b.CheckInDate.DayNumber,
        Status       = b.BookingStatus,
        BaseAmount   = b.BaseAmount,
        GstAmount    = b.GstAmount,
        TotalAmount  = b.TotalAmount,
        CreatedAt    = b.CreatedAt,
        Rooms        = b.BookingRooms.Select(br => new BookingRoomDto
        {
            RoomId        = br.RoomId,
            RoomNumber    = br.Room?.RoomNumber ?? string.Empty,
            RoomTypeName  = br.Room?.RoomType?.Name ?? string.Empty,
            PricePerNight = br.PricePerNight
        }).ToList(),
        Payment = b.Payment is null ? null : new PaymentDto
        {
            PaymentId     = b.Payment.PaymentId,
            Provider      = b.Payment.Provider,
            TransactionId = b.Payment.TransactionId,
            Amount        = b.Payment.Amount,
            Status        = b.Payment.Status,
            PaidAt        = b.Payment.PaidAt
        }
    };
}
