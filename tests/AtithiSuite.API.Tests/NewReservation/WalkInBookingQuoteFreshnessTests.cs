using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public class WalkInBookingQuoteFreshnessTests
{
    [Fact]
    public async Task SubmitAsync_WhenSubmittedQuoteIsStale_ThrowsConflict()
    {
        var request = WalkInRequest();
        request.QuoteId = "stale-quote";
        var reservationService = new StubWalkInReservationService();
        var service = new WalkInBookingService(
            new StubWalkInRepository(),
            new StubBookingQuoteService(NewReservationTestData.Quote()),
            reservationService,
            NullLogger<WalkInBookingService>.Instance);

        var ex = await Assert.ThrowsAsync<WalkInBookingConflictException>(() =>
            service.SubmitAsync(request, Guid.NewGuid()));

        Assert.Contains("quoteId", ex.Errors.Keys);
        Assert.Contains("Recalculate price", ex.Errors["quoteId"][0]);
        Assert.Equal(0, reservationService.CreateCalls);
    }

    [Fact]
    public async Task SubmitAsync_WhenSubmittedQuoteIsMissing_ThrowsConflict()
    {
        var request = WalkInRequest();
        request.QuoteId = null;
        var reservationService = new StubWalkInReservationService();
        var service = new WalkInBookingService(
            new StubWalkInRepository(),
            new StubBookingQuoteService(NewReservationTestData.Quote()),
            reservationService,
            NullLogger<WalkInBookingService>.Instance);

        var ex = await Assert.ThrowsAsync<WalkInBookingConflictException>(() =>
            service.SubmitAsync(request, Guid.NewGuid()));

        Assert.Contains("quoteId", ex.Errors.Keys);
        Assert.Contains("Recalculate price", ex.Errors["quoteId"][0]);
        Assert.Equal(0, reservationService.CreateCalls);
    }

    [Fact]
    public async Task SubmitAsync_WhenQuoteTokenIsMissing_ThrowsConflict()
    {
        var request = WalkInRequest();
        var reservationService = new StubWalkInReservationService();
        var service = CreateService(reservationService);

        var ex = await Assert.ThrowsAsync<WalkInBookingConflictException>(() =>
            service.SubmitAsync(request, Guid.NewGuid()));

        Assert.Contains("quoteToken", ex.Errors.Keys);
        Assert.Contains("Recalculate price", ex.Errors["quoteToken"][0]);
        Assert.Equal(0, reservationService.CreateCalls);
    }

    [Fact]
    public async Task SubmitAsync_WhenQuoteTokenExpired_ThrowsConflict()
    {
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 6, 1, 6, 0, 0, TimeSpan.Zero));
        var roomHolds = new InMemoryWalkInRoomHoldService(clock);
        var reservationService = new StubWalkInReservationService();
        var service = CreateService(reservationService, clock, roomHolds);
        var request = WalkInRequest();
        ApplyQuote(request, await service.QuoteAsync(QuoteRequest()));

        clock.Advance(TimeSpan.FromMinutes(11));

        var ex = await Assert.ThrowsAsync<WalkInBookingConflictException>(() =>
            service.SubmitAsync(request, Guid.NewGuid()));

        Assert.Contains("quoteToken", ex.Errors.Keys);
        Assert.Contains("expired", ex.Errors["quoteToken"][0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, reservationService.CreateCalls);
    }

    [Fact]
    public async Task SubmitAsync_WhenRoomHoldIsMissing_ThrowsConflict()
    {
        var reservationService = new StubWalkInReservationService();
        var service = CreateService(reservationService);
        var request = WalkInRequest();
        ApplyQuote(request, await service.QuoteAsync(QuoteRequest()));
        request.RoomHoldId = null;
        request.RoomHoldToken = null;
        request.RoomHolds = [];

        var ex = await Assert.ThrowsAsync<WalkInBookingConflictException>(() =>
            service.SubmitAsync(request, Guid.NewGuid()));

        Assert.Contains("roomHold", ex.Errors.Keys);
        Assert.Contains("Hold the selected room", ex.Errors["roomHold"][0]);
        Assert.Equal(0, reservationService.CreateCalls);
    }

    [Fact]
    public async Task SubmitAsync_WithFreshQuoteTokenAndRoomHold_CreatesReservation()
    {
        var reservationService = new StubWalkInReservationService();
        var service = CreateService(reservationService);
        var request = WalkInRequest();
        ApplyQuote(request, await service.QuoteAsync(QuoteRequest()));

        await service.SubmitAsync(request, Guid.NewGuid());

        Assert.Equal(1, reservationService.CreateCalls);
    }

    [Fact]
    public async Task SubmitAsync_WithMultipleRoomLines_CreatesReservationWithEachRoomId()
    {
        var reservationService = new StubWalkInReservationService();
        var service = CreateService(
            reservationService,
            repository: new StubWalkInRepository(includeSecondRoom: true),
            quote: MultiRoomQuote());
        var request = WalkInRequest();
        request.Adults = 2;
        request.Children = 0;
        request.ExtraBedRequired = false;
        request.ExtraBedCount = 0;
        request.RoomLines =
        [
            new()
            {
                LineNumber = 1,
                RoomTypeId = NewReservationTestData.RoomTypeId,
                RatePlanId = NewReservationTestData.RatePlanId,
                RoomId = NewReservationTestData.RoomId,
                Adults = 1
            },
            new()
            {
                LineNumber = 2,
                RoomTypeId = NewReservationTestData.RoomTypeId,
                RatePlanId = NewReservationTestData.RatePlanId,
                RoomId = NewReservationTestData.SecondRoomId,
                Adults = 1
            }
        ];
        ApplyQuote(request, await service.QuoteAsync(MultiRoomQuoteRequest()));

        await service.SubmitAsync(request, Guid.NewGuid());

        Assert.Equal(1, reservationService.CreateCalls);
        Assert.NotNull(reservationService.LastCreateRequest);
        Assert.Equal(2, reservationService.LastCreateRequest.Rooms);
        Assert.Collection(
            reservationService.LastCreateRequest.RoomLines,
            line => Assert.Equal(NewReservationTestData.RoomId, line.RoomId),
            line => Assert.Equal(NewReservationTestData.SecondRoomId, line.RoomId));
    }

    [Fact]
    public async Task SubmitAsync_WithMixedRoomTypes_CreatesSingleBookingWithMixedRoomLines()
    {
        var reservationService = new StubWalkInReservationService();
        var service = CreateService(
            reservationService,
            repository: new StubWalkInRepository(includeSecondRoom: true),
            quote: MixedRoomQuote());
        var request = WalkInRequest();
        request.Adults = 2;
        request.Children = 0;
        request.ExtraBedRequired = false;
        request.ExtraBedCount = 0;
        request.RoomLines =
        [
            new()
            {
                LineNumber = 1,
                RoomTypeId = NewReservationTestData.RoomTypeId,
                RatePlanId = NewReservationTestData.RatePlanId,
                RoomId = NewReservationTestData.RoomId,
                Adults = 1
            },
            new()
            {
                LineNumber = 2,
                RoomTypeId = NewReservationTestData.SecondRoomTypeId,
                RatePlanId = NewReservationTestData.SecondRatePlanId,
                RoomId = NewReservationTestData.SecondRoomId,
                Adults = 1
            }
        ];
        ApplyQuote(request, await service.QuoteAsync(MixedRoomQuoteRequest()));

        await service.SubmitAsync(request, Guid.NewGuid());

        Assert.Equal(1, reservationService.CreateCalls);
        Assert.NotNull(reservationService.LastCreateRequest);
        Assert.Equal(2, reservationService.LastCreateRequest.Rooms);
        Assert.Collection(
            reservationService.LastCreateRequest.RoomLines,
            line =>
            {
                Assert.Equal(NewReservationTestData.RoomTypeId, line.RoomTypeId);
                Assert.Equal(NewReservationTestData.RatePlanId, line.RatePlanId);
                Assert.Equal(NewReservationTestData.RoomId, line.RoomId);
            },
            line =>
            {
                Assert.Equal(NewReservationTestData.SecondRoomTypeId, line.RoomTypeId);
                Assert.Equal(NewReservationTestData.SecondRatePlanId, line.RatePlanId);
                Assert.Equal(NewReservationTestData.SecondRoomId, line.RoomId);
            });
    }

    [Fact]
    public async Task QuoteAsync_WithInvalidRawRoomLineAdults_ThrowsValidation()
    {
        var service = CreateService(
            new StubWalkInReservationService(),
            repository: new StubWalkInRepository(includeSecondRoom: true),
            quote: MultiRoomQuote());
        var request = MultiRoomQuoteRequest();
        request.Adults = 2;
        request.RoomLines[0].Adults = 0;

        var ex = await Assert.ThrowsAsync<WalkInBookingValidationException>(() =>
            service.QuoteAsync(request));

        Assert.Contains("roomLines[0].adults", ex.Errors.Keys);
    }

    [Fact]
    public async Task QuoteAsync_WhenLaterRoomHoldFails_ConsumesEarlierNewHolds()
    {
        var roomHolds = new FailingSecondRoomHoldService();
        var service = CreateService(
            new StubWalkInReservationService(),
            roomHolds: roomHolds,
            repository: new StubWalkInRepository(includeSecondRoom: true),
            quote: MultiRoomQuote());

        var ex = await Assert.ThrowsAsync<WalkInBookingConflictException>(() =>
            service.QuoteAsync(MultiRoomQuoteRequest()));

        Assert.Contains("second room", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(2, roomHolds.CreateCalls);
        Assert.Single(roomHolds.ConsumedHoldIds);
        Assert.Equal(roomHolds.CreatedHoldIds[0], roomHolds.ConsumedHoldIds[0]);
    }

    [Fact]
    public async Task CheckAvailabilityAsync_WhenRoomIsHeld_FiltersRoomUnlessHoldTokenMatches()
    {
        var service = CreateService(new StubWalkInReservationService());
        var quote = await service.QuoteAsync(QuoteRequest());

        await Assert.ThrowsAsync<WalkInBookingConflictException>(() =>
            service.CheckAvailabilityAsync(AvailabilityRequest()));

        var availability = await service.CheckAvailabilityAsync(AvailabilityRequest(quote.RoomHoldToken));

        Assert.Contains(availability.AvailableRooms, room => room.RoomId == NewReservationTestData.RoomId);
    }

    private static WalkInBookingRequest WalkInRequest() => new()
    {
        HotelId = NewReservationTestData.HotelId,
        QuoteId = NewReservationTestData.Quote().QuoteId,
        BookingSourceId = 5,
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 4),
        Adults = 2,
        Children = 1,
        Infants = 0,
        RoomTypeId = NewReservationTestData.RoomTypeId,
        RatePlanId = NewReservationTestData.RatePlanId,
        RoomId = NewReservationTestData.RoomId,
        ExtraBedRequired = true,
        ExtraBedCount = 1,
        Guest = new WalkInGuestInput
        {
            FirstName = "Asha",
            LastName = "Patel",
            MobileNumber = "+91-9876543210",
            CustomerTypeId = 1,
            GuestTypeId = 1,
            DocumentTypeId = 1,
            DocumentNumber = "DOC123"
        },
        Payment = new WalkInPaymentInput
        {
            PaymentOption = "PayAtHotel",
            PaymentMode = "PayAtHotel",
            PaymentAmount = 0
        },
        Action = "ConfirmAndCheckIn"
    };

    private static WalkInQuoteRequest QuoteRequest() => new()
    {
        HotelId = NewReservationTestData.HotelId,
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 4),
        Adults = 2,
        Children = 1,
        Infants = 0,
        RoomTypeId = NewReservationTestData.RoomTypeId,
        RatePlanId = NewReservationTestData.RatePlanId,
        RoomId = NewReservationTestData.RoomId,
        ExtraBedRequired = true,
        ExtraBedCount = 1,
        PaymentOption = "PayAtHotel"
    };

    private static WalkInQuoteRequest MultiRoomQuoteRequest() => new()
    {
        HotelId = NewReservationTestData.HotelId,
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 4),
        Adults = 2,
        Children = 0,
        Infants = 0,
        RoomTypeId = NewReservationTestData.RoomTypeId,
        RatePlanId = NewReservationTestData.RatePlanId,
        RoomId = NewReservationTestData.RoomId,
        ExtraBedRequired = false,
        ExtraBedCount = 0,
        PaymentOption = "PayAtHotel",
        RoomLines =
        [
            new()
            {
                LineNumber = 1,
                RoomTypeId = NewReservationTestData.RoomTypeId,
                RatePlanId = NewReservationTestData.RatePlanId,
                RoomId = NewReservationTestData.RoomId,
                Adults = 1
            },
            new()
            {
                LineNumber = 2,
                RoomTypeId = NewReservationTestData.RoomTypeId,
                RatePlanId = NewReservationTestData.RatePlanId,
                RoomId = NewReservationTestData.SecondRoomId,
                Adults = 1
            }
        ]
    };

    private static WalkInQuoteRequest MixedRoomQuoteRequest() => new()
    {
        HotelId = NewReservationTestData.HotelId,
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 4),
        Adults = 2,
        Children = 0,
        Infants = 0,
        RoomTypeId = NewReservationTestData.RoomTypeId,
        RatePlanId = NewReservationTestData.RatePlanId,
        RoomId = NewReservationTestData.RoomId,
        ExtraBedRequired = false,
        ExtraBedCount = 0,
        PaymentOption = "PayAtHotel",
        RoomLines =
        [
            new()
            {
                LineNumber = 1,
                RoomTypeId = NewReservationTestData.RoomTypeId,
                RatePlanId = NewReservationTestData.RatePlanId,
                RoomId = NewReservationTestData.RoomId,
                Adults = 1
            },
            new()
            {
                LineNumber = 2,
                RoomTypeId = NewReservationTestData.SecondRoomTypeId,
                RatePlanId = NewReservationTestData.SecondRatePlanId,
                RoomId = NewReservationTestData.SecondRoomId,
                Adults = 1
            }
        ]
    };

    private static BookingQuoteResponse MultiRoomQuote() => new()
    {
        QuoteId = $"{NewReservationTestData.RoomTypeId}:{NewReservationTestData.RatePlanId}:2026-06-01:2026-06-04:2",
        HotelId = NewReservationTestData.HotelId,
        RoomTypeId = NewReservationTestData.RoomTypeId,
        RatePlanId = NewReservationTestData.RatePlanId,
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 4),
        Nights = 3,
        Rooms = 2,
        Adults = 2,
        Children = 0,
        ExtraBeds = 0,
        CurrencyCode = "INR",
        RoomCharges = 18000,
        GrandTotalAmount = 18000,
        AdvanceRequiredAmount = 0,
        BalanceAmount = 18000,
    };

    private static BookingQuoteResponse MixedRoomQuote() => new()
    {
        QuoteId = $"multi:1:{NewReservationTestData.RoomTypeId}:{NewReservationTestData.RatePlanId};2:{NewReservationTestData.SecondRoomTypeId}:{NewReservationTestData.SecondRatePlanId}",
        HotelId = NewReservationTestData.HotelId,
        RoomTypeId = NewReservationTestData.RoomTypeId,
        RatePlanId = NewReservationTestData.RatePlanId,
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 4),
        Nights = 3,
        Rooms = 2,
        Adults = 2,
        Children = 0,
        ExtraBeds = 0,
        CurrencyCode = "INR",
        RoomCharges = 22000,
        GrandTotalAmount = 22000,
        AdvanceRequiredAmount = 0,
        BalanceAmount = 22000,
    };

    private static WalkInAvailabilityRequest AvailabilityRequest(string? holdToken = null) => new()
    {
        HotelId = NewReservationTestData.HotelId,
        CheckInDate = new DateOnly(2026, 6, 1),
        CheckoutDate = new DateOnly(2026, 6, 4),
        Adults = 2,
        Children = 1,
        Infants = 0,
        RoomTypeId = NewReservationTestData.RoomTypeId,
        RatePlanId = NewReservationTestData.RatePlanId,
        RoomHoldToken = holdToken
    };

    private static void ApplyQuote(WalkInBookingRequest request, WalkInQuoteResponse quote)
    {
        request.QuoteId = quote.QuoteId;
        request.QuoteToken = quote.QuoteToken;
        request.RoomHoldId = quote.RoomHoldId;
        request.RoomHoldToken = quote.RoomHoldToken;
        request.RoomHolds = quote.RoomHolds
            .Select(hold => new WalkInRoomHoldInput
            {
                RoomId = hold.RoomId,
                HoldId = hold.HoldId,
                HoldToken = hold.HoldToken
            })
            .ToList();
    }

    private static WalkInBookingService CreateService(
        StubWalkInReservationService reservationService,
        TimeProvider? clock = null,
        IWalkInRoomHoldService? roomHolds = null,
        IWalkInBookingRepository? repository = null,
        BookingQuoteResponse? quote = null)
    {
        clock ??= new MutableTimeProvider(new DateTimeOffset(2026, 6, 1, 6, 0, 0, TimeSpan.Zero));
        return new WalkInBookingService(
            repository ?? new StubWalkInRepository(),
            new StubBookingQuoteService(quote ?? NewReservationTestData.Quote()),
            reservationService,
            NullLogger<WalkInBookingService>.Instance,
            Options.Create(new WalkInBookingOptions
            {
                QuoteTokenSecret = "unit-test-walk-in-token-secret",
                QuoteTokenMinutes = 10,
                RoomHoldMinutes = 10
            }),
            roomHolds ?? new InMemoryWalkInRoomHoldService(clock),
            clock);
    }

    private sealed class StubWalkInRepository : IWalkInBookingRepository
    {
        private readonly bool _includeSecondRoom;

        public StubWalkInRepository(bool includeSecondRoom = false) => _includeSecondRoom = includeSecondRoom;

        public Task<IReadOnlyList<WalkInAssignableRoomResult>> GetAssignableRoomsAsync(WalkInAvailabilityCommand command, CancellationToken cancellationToken = default)
        {
            var rooms = new List<WalkInAssignableRoomResult>
            {
                new()
                {
                    RoomId = NewReservationTestData.RoomId,
                    RoomTypeId = command.RoomTypeId,
                    RoomNumber = "101",
                    RoomDisplayName = "101",
                    RoomTypeName = "Suite Room",
                    BedTypeName = "King",
                    IsAvailableForBooking = true
                }
            };
            if (_includeSecondRoom)
            {
                rooms.Add(new WalkInAssignableRoomResult
                {
                    RoomId = NewReservationTestData.SecondRoomId,
                    RoomTypeId = command.RoomTypeId,
                    RoomNumber = "102",
                    RoomDisplayName = "102",
                    RoomTypeName = "Suite Room",
                    BedTypeName = "King",
                    IsAvailableForBooking = true
                });
            }

            return Task.FromResult<IReadOnlyList<WalkInAssignableRoomResult>>(rooms);
        }

        public Task<IReadOnlyList<WalkInGuestSearchResultRecord>> SearchGuestsAsync(WalkInGuestSearchCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WalkInGuestSearchResultRecord>>(Array.Empty<WalkInGuestSearchResultRecord>());
    }

    private sealed class StubWalkInReservationService : INewReservationService
    {
        public int CreateCalls { get; private set; }
        public NewReservationRequest? LastCreateRequest { get; private set; }

        public Task<NewReservationResponse> CreateAsync(NewReservationRequest request, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            CreateCalls++;
            LastCreateRequest = request;
            return Task.FromResult(new NewReservationResponse
            {
                BookingId = NewReservationTestData.BookingId,
                BookingNumber = "BK-000123",
                HotelId = NewReservationTestData.HotelId,
                CustomerId = NewReservationTestData.CustomerId,
                PrimaryGuestId = Guid.Parse("88888888-8888-8888-8888-888888888888"),
                BookingStatus = "CheckedIn",
                PaymentStatus = "Unpaid",
                CheckInDate = new DateOnly(2026, 6, 1),
                CheckoutDate = new DateOnly(2026, 6, 4),
                Nights = 3,
                TotalNights = 3,
                CurrencyCode = "INR",
                GrandTotalAmount = NewReservationTestData.Quote().GrandTotalAmount,
                PaidAmount = 0,
                BalanceAmount = NewReservationTestData.Quote().GrandTotalAmount
            });
        }

        public Task<ConfirmReservationResponse> ConfirmAsync(Guid bookingId, ConfirmReservationRequest request, Guid actorUserId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FailingSecondRoomHoldService : IWalkInRoomHoldService
    {
        public int CreateCalls { get; private set; }
        public List<Guid> CreatedHoldIds { get; } = [];
        public List<Guid> ConsumedHoldIds { get; } = [];

        public WalkInRoomHold CreateOrRefresh(WalkInRoomHoldCommand command)
        {
            CreateCalls++;
            if (CreateCalls == 2)
            {
                throw new WalkInBookingConflictException("Selected second room is temporarily held.");
            }

            var hold = new WalkInRoomHold(
                Guid.NewGuid(),
                $"hold-token-{CreateCalls}",
                command.HotelId,
                command.RoomId,
                command.CheckInDate,
                command.CheckoutDate,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow.AddMinutes(10));
            CreatedHoldIds.Add(hold.HoldId);
            return hold;
        }

        public bool IsRoomHeldByAnother(WalkInRoomHoldLookup lookup) => false;

        public void EnsureHoldIsValid(WalkInRoomHoldValidationCommand command)
        {
        }

        public void Consume(Guid? holdId, string? holdToken)
        {
            if (holdId.HasValue)
            {
                ConsumedHoldIds.Add(holdId.Value);
            }
        }
    }

    private sealed class MutableTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow;

        public MutableTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan duration) => _utcNow = _utcNow.Add(duration);
    }
}
