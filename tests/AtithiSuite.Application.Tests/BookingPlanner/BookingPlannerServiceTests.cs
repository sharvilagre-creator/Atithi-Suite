using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.BookingPlanner;

public sealed class BookingPlannerServiceTests
{
    private static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid ActorId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid RoomId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid RoomTypeId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid BookingId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid BookingRoomLineId = Guid.Parse("77777777-7777-7777-7777-777777777777");
    private static readonly Guid RoomAssignmentId = Guid.Parse("88888888-8888-8888-8888-888888888888");
    private static readonly byte[] RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];

    [Fact]
    public async Task GetPlannerAsync_RejectsInvalidRangeAndFilters()
    {
        var service = new BookingPlannerService(new StubBookingPlannerRepository());

        var ex = await Assert.ThrowsAsync<BookingPlannerValidationException>(() =>
            service.GetPlannerAsync(HotelId, new BookingPlannerQuery
            {
                FromDate = new DateOnly(2026, 5, 1),
                ToDate = new DateOnly(2026, 8, 1),
                View = "timeline",
                BookingStatus = "Waiting",
                PaymentStatus = "Maybe"
            }, ActorId));

        Assert.Contains("dateRange", ex.Errors.Keys);
        Assert.Contains("view", ex.Errors.Keys);
        Assert.Contains("bookingStatus", ex.Errors.Keys);
        Assert.Contains("paymentStatus", ex.Errors.Keys);
    }

    [Fact]
    public async Task GetPlannerAsync_NormalizesFiltersAndMapsPlannerReadModel()
    {
        var repository = new StubBookingPlannerRepository();
        var service = new BookingPlannerService(repository);

        var response = await service.GetPlannerAsync(HotelId, new BookingPlannerQuery
        {
            FromDate = new DateOnly(2026, 5, 10),
            ToDate = new DateOnly(2026, 5, 16),
            View = " Week ",
            RoomTypeId = RoomTypeId,
            FloorId = 1,
            PaymentStatus = " Paid ",
            Search = " Raj "
        }, ActorId);

        Assert.Equal("week", repository.LastPlannerCommand?.View);
        Assert.Equal(RoomTypeId, repository.LastPlannerCommand?.RoomTypeId);
        Assert.Equal(1, repository.LastPlannerCommand?.FloorId);
        Assert.Equal("Paid", repository.LastPlannerCommand?.PaymentStatus);
        Assert.Equal("Raj", repository.LastPlannerCommand?.Search);
        Assert.Equal("A Wing", response.Rooms.Single().BuildingName);
        Assert.True(response.Rooms.Single().CanAssign);
        Assert.Equal("Raj Patel", response.Bookings.Single().GuestName);
        Assert.Equal(RoomAssignmentId, response.Bookings.Single().RoomAssignmentId);
        Assert.Equal(Convert.ToBase64String(RowVersion), response.Bookings.Single().BookingRowVersion);
        Assert.True(response.Bookings.Single().CanDrag);
        Assert.Equal(125000, response.Summary.Revenue);
    }

    [Fact]
    public async Task GetDaySummaryAsync_ReturnsArrivalsDeparturesInHouseAndRoomStatuses()
    {
        var repository = new StubBookingPlannerRepository();
        var service = new BookingPlannerService(repository);

        var response = await service.GetDaySummaryAsync(HotelId, new BookingPlannerDaySummaryQuery
        {
            Date = new DateOnly(2026, 5, 10),
            PaymentStatus = "Partial"
        }, ActorId);

        Assert.Equal(new DateOnly(2026, 5, 10), repository.LastDayCommand?.Date);
        Assert.Equal("Partial", repository.LastDayCommand?.PaymentStatus);
        Assert.Single(response.Arrivals);
        Assert.Single(response.Departures);
        Assert.Single(response.InHouseGuests);
        Assert.Equal("Upcoming Guest", response.Rooms.Single().UpcomingGuestName);
        Assert.Equal("A Wing", response.Rooms.Single().BuildingName);
    }

    [Fact]
    public async Task GetMonthSummaryAsync_ValidatesMonthAndMapsDailyRows()
    {
        var service = new BookingPlannerService(new StubBookingPlannerRepository());

        var invalid = await Assert.ThrowsAsync<BookingPlannerValidationException>(() =>
            service.GetMonthSummaryAsync(HotelId, new BookingPlannerMonthSummaryQuery { Year = 1999, Month = 13 }, ActorId));

        Assert.Contains("year", invalid.Errors.Keys);
        Assert.Contains("month", invalid.Errors.Keys);

        var response = await service.GetMonthSummaryAsync(HotelId, new BookingPlannerMonthSummaryQuery
        {
            Year = 2026,
            Month = 5
        }, ActorId);

        Assert.Equal(new DateOnly(2026, 5, 1), response.FromDate);
        Assert.Equal(new DateOnly(2026, 5, 31), response.ToDate);
        Assert.Equal(2, response.DailySummaries.Single().Arrivals);
        Assert.Equal(77.5m, response.Summary.OccupancyPercentage);
    }

    private sealed class StubBookingPlannerRepository : IBookingPlannerRepository
    {
        public BookingPlannerCommand? LastPlannerCommand { get; private set; }
        public BookingPlannerDaySummaryCommand? LastDayCommand { get; private set; }
        public BookingPlannerMonthSummaryCommand? LastMonthCommand { get; private set; }

        public Task<BookingPlannerResult> GetPlannerAsync(BookingPlannerCommand command, CancellationToken cancellationToken = default)
        {
            LastPlannerCommand = command;
            return Task.FromResult(new BookingPlannerResult
            {
                Rooms = [Room()],
                Bookings = [Booking()],
                RoomBlocks = [Block("OwnerBlocked")],
                MaintenanceBlocks = [Block("Maintenance")],
                DailySummaries =
                [
                    new BookingPlannerDailySummaryRecord
                    {
                        BusinessDate = new DateOnly(2026, 5, 10),
                        TotalBookings = 3,
                        Arrivals = 2,
                        Departures = 1,
                        InHouse = 4,
                        AvailableRooms = 8,
                        OccupancyPercentage = 77.5m,
                        Revenue = 125000
                    }
                ],
                Summary = Summary()
            });
        }

        public Task<BookingPlannerDaySummaryResult> GetDaySummaryAsync(BookingPlannerDaySummaryCommand command, CancellationToken cancellationToken = default)
        {
            LastDayCommand = command;
            return Task.FromResult(new BookingPlannerDaySummaryResult
            {
                Summary = Summary(),
                Arrivals = [Booking()],
                Departures = [Booking()],
                InHouseGuests = [Booking()],
                Rooms =
                [
                    new BookingPlannerRoomStatusRecord
                    {
                        RoomId = RoomId,
                        RoomNumber = "101",
                        RoomTypeId = RoomTypeId,
                        RoomTypeName = "Deluxe",
                        BuildingId = 10,
                        BuildingName = "A Wing",
                        FloorId = 1,
                        FloorName = "First Floor",
                        OccupancyStatus = "Vacant",
                        HousekeepingStatus = "Clean",
                        MaintenanceStatus = "None",
                        OperationalStatus = "Active",
                        IsAvailableForBooking = true,
                        CanAssign = true,
                        CurrentBookingId = BookingId,
                        CurrentBookingNumber = "BK-2026-000001",
                        CurrentGuestName = "Raj Patel",
                        CurrentCheckoutDate = new DateOnly(2026, 5, 12),
                        UpcomingBookingId = Guid.Parse("66666666-6666-6666-6666-666666666666"),
                        UpcomingBookingNumber = "BK-2026-000002",
                        UpcomingGuestName = "Upcoming Guest",
                        UpcomingCheckInDate = new DateOnly(2026, 5, 14)
                    }
                ]
            });
        }

        public Task<BookingPlannerMonthSummaryResult> GetMonthSummaryAsync(BookingPlannerMonthSummaryCommand command, CancellationToken cancellationToken = default)
        {
            LastMonthCommand = command;
            return Task.FromResult(new BookingPlannerMonthSummaryResult
            {
                Summary = Summary(),
                DailySummaries =
                [
                    new BookingPlannerDailySummaryRecord
                    {
                        BusinessDate = new DateOnly(2026, 5, 10),
                        TotalBookings = 3,
                        Arrivals = 2,
                        Departures = 1,
                        InHouse = 4,
                        AvailableRooms = 8,
                        OccupancyPercentage = 77.5m,
                        Revenue = 125000
                    }
                ]
            });
        }

        public Task<BookingPlannerMovePreviewRecord> PreviewMoveAsync(BookingPlannerMovePreviewCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new BookingPlannerMovePreviewRecord
            {
                CanMove = true,
                MovementType = "RoomChange",
                OldTotalAmount = 10000,
                NewTotalAmount = 10000,
                InventoryImpact = "Available",
                PreviewToken = "preview-token"
            });

        public Task<BookingPlannerMoveApplyRecord> MoveAsync(BookingPlannerMoveCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new BookingPlannerMoveApplyRecord
            {
                BookingId = BookingId,
                BookingNumber = "BK-2026-000001",
                NewRoomNumber = "205",
                NewCheckInDate = command.NewCheckInDate,
                NewCheckoutDate = command.NewCheckoutDate,
                NewGrandTotal = 10000,
                PaymentStatus = "Paid",
                BookingRowVersion = RowVersion
            });

        public Task<BookingPlannerResizePreviewRecord> PreviewResizeAsync(BookingPlannerResizePreviewCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new BookingPlannerResizePreviewRecord
            {
                CanResize = true,
                ResizeType = "ExtendStay",
                OldNights = 3,
                NewNights = 5,
                OldTotalAmount = 12000,
                NewTotalAmount = 20000,
                InventoryAvailable = true,
                PreviewToken = "preview-token"
            });

        public Task<BookingPlannerResizeApplyRecord> ResizeAsync(BookingPlannerResizeCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new BookingPlannerResizeApplyRecord
            {
                BookingId = BookingId,
                BookingNumber = "BK-2026-000001",
                NewCheckInDate = command.NewCheckInDate,
                NewCheckoutDate = command.NewCheckoutDate,
                NewNights = command.NewCheckoutDate.DayNumber - command.NewCheckInDate.DayNumber,
                NewGrandTotal = 20000,
                PaymentStatus = "PartiallyPaid",
                BookingRowVersion = RowVersion
            });

        public Task<BookingPlannerQuickViewRecord?> GetQuickViewAsync(Guid bookingId, Guid hotelId, Guid actorId, CancellationToken cancellationToken = default) =>
            Task.FromResult<BookingPlannerQuickViewRecord?>(new BookingPlannerQuickViewRecord
            {
                BookingId = bookingId,
                BookingNumber = "BK-2026-000001",
                GuestName = "Raj Patel",
                BookingStatus = "Confirmed",
                PaymentStatus = "Paid",
                CheckInDate = new DateOnly(2026, 5, 10),
                CheckoutDate = new DateOnly(2026, 5, 13),
                BookingRowVersion = RowVersion,
                AllowedActions = ["QuickView", "EditBooking"]
            });

        public Task<IReadOnlyList<BookingPlannerModificationHistoryRecord>> GetModificationHistoryAsync(BookingPlannerModificationHistoryCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BookingPlannerModificationHistoryRecord>>(Array.Empty<BookingPlannerModificationHistoryRecord>());

        public Task<BookingPlannerSplitPreviewRecord> PreviewSplitAsync(BookingPlannerSplitPreviewCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new BookingPlannerSplitPreviewRecord
            {
                CanSplit = true,
                SplitDate = command.SplitDate,
                Segments =
                [
                    new BookingPlannerSegmentRecord { RoomAssignmentId = RoomAssignmentId, RoomNumber = "101", FromDate = new DateOnly(2026, 5, 10), ToDate = command.SplitDate },
                    new BookingPlannerSegmentRecord { RoomNumber = "205", FromDate = command.SplitDate, ToDate = new DateOnly(2026, 5, 15) }
                ],
                PreviewToken = "preview-token"
            });

        public Task<BookingPlannerSplitApplyRecord> SplitAsync(BookingPlannerSplitCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new BookingPlannerSplitApplyRecord
            {
                Success = true,
                Message = "Room stay split successfully.",
                Segments =
                [
                    new BookingPlannerSegmentRecord { RoomAssignmentId = RoomAssignmentId, RoomNumber = "101", FromDate = new DateOnly(2026, 5, 10), ToDate = command.SplitDate },
                    new BookingPlannerSegmentRecord { RoomNumber = "205", FromDate = command.SplitDate, ToDate = new DateOnly(2026, 5, 15) }
                ]
            });

        public Task<BookingPlannerMergePreviewRecord> PreviewMergeAsync(BookingPlannerMergePreviewCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new BookingPlannerMergePreviewRecord
            {
                CanMerge = true,
                MergedFromDate = new DateOnly(2026, 5, 10),
                MergedToDate = new DateOnly(2026, 5, 15),
                TargetRoomNumber = "205",
                PreviewToken = "preview-token"
            });

        public Task<BookingPlannerMergeApplyRecord> MergeAsync(BookingPlannerMergeCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new BookingPlannerMergeApplyRecord
            {
                Success = true,
                Message = "Room segments merged successfully.",
                Segment = new BookingPlannerSegmentRecord { RoomAssignmentId = RoomAssignmentId, RoomNumber = "205", FromDate = new DateOnly(2026, 5, 10), ToDate = new DateOnly(2026, 5, 15) }
            });

        private static BookingPlannerRoomRecord Room() => new()
        {
            RoomId = RoomId,
            RoomNumber = "101",
            RoomTypeId = RoomTypeId,
            RoomTypeName = "Deluxe",
            BuildingId = 10,
            BuildingName = "A Wing",
            FloorId = 1,
            FloorName = "First Floor",
            OccupancyStatus = "Vacant",
            HousekeepingStatus = "Clean",
            MaintenanceStatus = "None",
            OperationalStatus = "Active",
            IsAvailableForBooking = true,
            CanAssign = true
        };

        private static BookingPlannerBookingRecord Booking() => new()
        {
            BookingId = BookingId,
            BookingRoomLineId = BookingRoomLineId,
            RoomAssignmentId = RoomAssignmentId,
            BookingNumber = "BK-2026-000001",
            GuestName = "Raj Patel",
            MobileNumber = "9876543210",
            RoomId = RoomId,
            RoomNumber = "101",
            RoomTypeId = RoomTypeId,
            RoomTypeName = "Deluxe",
            CheckInDate = new DateOnly(2026, 5, 10),
            CheckoutDate = new DateOnly(2026, 5, 12),
            Nights = 2,
            BookingStatus = "Confirmed",
            PaymentStatus = "Paid",
            GrandTotalAmount = 10640,
            PaidAmount = 10640,
            BalanceAmount = 0,
            BookingSourceId = 1,
            BookingSourceName = "Direct",
            SpecialRequest = "Late arrival",
            AssignmentStatus = "Assigned",
            BookingRowVersion = RowVersion,
            CanDrag = true,
            CanResize = true,
            CanSplit = true,
            CanMerge = true
        };

        private static BookingPlannerBlockRecord Block(string blockType) => new()
        {
            Id = Guid.NewGuid(),
            RoomId = RoomId,
            RoomNumber = "101",
            BlockType = blockType,
            Reason = "AC repair",
            FromDate = new DateOnly(2026, 5, 10),
            ToDate = new DateOnly(2026, 5, 12),
            BlockStatus = "Active"
        };

        private static BookingPlannerSummaryRecord Summary() => new()
        {
            Arrivals = 8,
            Departures = 5,
            InHouse = 42,
            AvailableRooms = 14,
            BlockedRooms = 1,
            MaintenanceRooms = 1,
            OccupancyPercentage = 77.5m,
            Revenue = 125000
        };
    }
}
