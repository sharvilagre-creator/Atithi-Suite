using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.NewReservation;

internal sealed class RecordingNewReservationRepository : INewReservationRepository
{
    private readonly NewReservationCreateResult _createResult;

    public RecordingNewReservationRepository(NewReservationCreateResult? createResult = null)
    {
        _createResult = createResult ?? NewReservationTestData.CreateResult();
    }

    public int CreateCalls { get; private set; }
    public NewReservationCreateCommand? LastCreateCommand { get; private set; }
    public int ConfirmCalls { get; private set; }

    public Task<NewReservationCreateResult> CreateAsync(NewReservationCreateCommand command, CancellationToken cancellationToken = default)
    {
        CreateCalls++;
        LastCreateCommand = command;
        return Task.FromResult(_createResult);
    }

    public Task<NewReservationConfirmResult?> ConfirmAsync(NewReservationConfirmCommand command, CancellationToken cancellationToken = default)
    {
        ConfirmCalls++;
        return Task.FromResult<NewReservationConfirmResult?>(new NewReservationConfirmResult
        {
            BookingId = command.BookingId,
            BookingNumber = "BK-000123",
            BookingStatus = "Confirmed",
            AmountPaid = command.AmountPaid,
            PaidAmount = command.AmountPaid,
            BalanceAmount = 0
        });
    }
}

internal sealed class StubBookingQuoteService : IBookingQuoteService
{
    private readonly BookingQuoteResponse? _response;
    private readonly Exception? _exception;

    public StubBookingQuoteService(BookingQuoteResponse response) => _response = response;
    public StubBookingQuoteService(Exception exception) => _exception = exception;

    public int Calls { get; private set; }

    public Task<BookingQuoteResponse> QuoteAsync(BookingQuoteRequest request, CancellationToken cancellationToken = default)
    {
        Calls++;
        if (_exception is not null) throw _exception;
        return Task.FromResult(_response!);
    }
}

internal static class NewReservationTestData
{
    public static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid RoomTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid RatePlanId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid CustomerId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    public static readonly Guid BookingId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    public static readonly Guid BookingRoomLineId = Guid.Parse("66666666-6666-6666-6666-666666666661");
    public static readonly Guid RoomId = Guid.Parse("77777777-7777-7777-7777-777777777771");
    public static readonly Guid SecondRoomId = Guid.Parse("77777777-7777-7777-7777-777777777772");

    public static NewReservationRequest Request() => new()
    {
        HotelId = HotelId,
        BookingType = "Phone",
        BookingSourceId = 2,
        RoomTypeId = RoomTypeId,
        RatePlanId = RatePlanId,
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 4),
        Adults = 2,
        Children = 1,
        Rooms = 1,
        ExtraBeds = 1,
        Customer = new NewReservationCustomerInput
        {
            CustomerTypeId = 1,
            FirstName = "Asha",
            LastName = "Patel",
            Phone = "+91-9876543210",
            MobileNumber = "+91-9876543210",
            Email = "asha@example.com"
        },
        Guests =
        [
            new NewReservationGuestInput
            {
                FirstName = "Asha",
                LastName = "Patel",
                GuestTypeId = 1,
                IsPrimary = true,
                IsPrimaryGuest = true,
                RoomLineIndex = 0
            }
        ],
        Payment = new NewReservationPaymentInput
        {
            PaymentStatus = "Partial",
            PaymentMethodId = 1,
            Amount = 4000,
            TransactionReference = "CASH-1"
        }
    };

    public static BookingQuoteResponse Quote() => new()
    {
        QuoteId = $"{RoomTypeId}:{RatePlanId}:2026-06-01:2026-06-04:1",
        HotelId = HotelId,
        RoomTypeId = RoomTypeId,
        RatePlanId = RatePlanId,
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 4),
        Nights = 3,
        Rooms = 1,
        Adults = 2,
        Children = 1,
        ExtraBeds = 1,
        CurrencyCode = "INR",
        RoomCharges = 9000,
        ExtraAdultAmount = 1500,
        ExtraChildAmount = 600,
        ExtraBedAmount = 3000,
        DiscountAmount = 0,
        TaxAmount = 1692,
        GrandTotalAmount = 15792,
        AdvanceRequiredAmount = 3158.40m,
        BalanceAmount = 12633.60m,
        NightlyBreakdown =
        [
            Night(new DateOnly(2026, 6, 1)),
            Night(new DateOnly(2026, 6, 2)),
            Night(new DateOnly(2026, 6, 3))
        ]
    };

    public static NewReservationCreateResult CreateResult() => new()
    {
        BookingId = BookingId,
        BookingNumber = "BK-000123",
        HotelId = HotelId,
        CustomerId = CustomerId,
        BookingStatus = "PendingPayment",
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 4),
        Amounts = new NewReservationAmountCommand
        {
            CurrencyCode = "INR",
            RoomCharges = 9000,
            ExtraAdultAmount = 1500,
            ExtraChildAmount = 600,
            ExtraBedAmount = 3000,
            TaxAmount = 1692,
            GrandTotalAmount = 15792,
            AdvanceRequiredAmount = 3158.40m,
            BalanceAmount = 12633.60m
        }
    };

    private static NightlyQuoteBreakdown Night(DateOnly date) => new()
    {
        Date = date,
        BaseRate = 3000,
        Rooms = 1,
        RoomCharge = 3000,
        ExtraAdults = 1,
        ExtraAdultRate = 500,
        ExtraAdultAmount = 500,
        ExtraChildren = 1,
        ExtraChildRate = 200,
        ExtraChildAmount = 200,
        ExtraBeds = 1,
        ExtraBedRate = 1000,
        ExtraBedAmount = 1000,
        TaxAmount = 564,
        TotalAmount = 5264
    };
}
