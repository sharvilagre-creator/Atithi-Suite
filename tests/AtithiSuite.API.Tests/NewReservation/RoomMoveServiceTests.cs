using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.API.Tests.NewReservation;

public sealed class RoomMoveServiceTests
{
    [Fact]
    public async Task MoveRoomAsync_RejectsMissingReason()
    {
        var service = new RoomMoveService(new StubRoomMoveRepository(), NullLogger<RoomMoveService>.Instance);

        var ex = await Assert.ThrowsAsync<RoomMoveValidationException>(() =>
            service.MoveRoomAsync(Guid.NewGuid(), new RoomMoveRequest
            {
                CurrentRoomAssignmentId = Guid.NewGuid(),
                NewRoomId = Guid.NewGuid(),
                MoveReason = ""
            }, Guid.NewGuid()));

        Assert.Contains("moveReason", ex.Errors.Keys);
    }

    [Fact]
    public async Task MoveRoomAsync_RejectsNegativePricingImpact()
    {
        var service = new RoomMoveService(new StubRoomMoveRepository(), NullLogger<RoomMoveService>.Instance);

        var ex = await Assert.ThrowsAsync<RoomMoveValidationException>(() =>
            service.MoveRoomAsync(Guid.NewGuid(), new RoomMoveRequest
            {
                CurrentRoomAssignmentId = Guid.NewGuid(),
                NewRoomId = Guid.NewGuid(),
                MoveReason = "AC Problem",
                ChargeAmount = -1
            }, Guid.NewGuid()));

        Assert.Contains("chargeAmount", ex.Errors.Keys);
    }

    [Fact]
    public async Task MoveRoomAsync_MapsSuccessfulResult()
    {
        var repository = new StubRoomMoveRepository();
        var service = new RoomMoveService(repository, NullLogger<RoomMoveService>.Instance);

        var response = await service.MoveRoomAsync(NewReservationTestData.BookingId, new RoomMoveRequest
        {
            CurrentRoomAssignmentId = NewReservationTestData.BookingRoomLineId,
            NewRoomId = NewReservationTestData.RoomId,
            MoveReason = "AC Problem",
            MarkOldRoomDirty = true,
            NotifyHousekeeping = true
        }, Guid.NewGuid());

        Assert.True(response.Success);
        Assert.Equal("101", response.Data.OldRoomNumber);
        Assert.Equal("205", response.Data.NewRoomNumber);
    }

    private sealed class StubRoomMoveRepository : IRoomMoveRepository
    {
        public Task<RoomMoveOptionsResult?> GetOptionsAsync(RoomMoveOptionsQueryCore query, CancellationToken cancellationToken = default) =>
            Task.FromResult<RoomMoveOptionsResult?>(new RoomMoveOptionsResult
            {
                BookingId = query.BookingId,
                BookingNumber = "BK-000777",
                HotelId = NewReservationTestData.HotelId,
                GuestName = "Asha Patel",
                BookingStatus = "CheckedIn",
                CurrentAssignment = new CurrentRoomMoveAssignmentResult
                {
                    AssignmentId = NewReservationTestData.BookingRoomLineId,
                    RoomId = Guid.Parse("77777777-7777-7777-7777-777777777701"),
                    RoomNumber = "101",
                    RoomTypeId = NewReservationTestData.RoomTypeId,
                    RoomTypeName = "Deluxe"
                },
                AvailableRooms =
                [
                    new RoomMoveAvailableRoomResult
                    {
                        RoomId = NewReservationTestData.RoomId,
                        RoomNumber = "205",
                        RoomTypeId = NewReservationTestData.RoomTypeId,
                        RoomTypeName = "Deluxe",
                        IsEligible = true,
                        IsAvailableForBooking = true
                    }
                ]
            });

        public Task<RoomMoveCommandResult?> MoveRoomAsync(RoomMoveCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<RoomMoveCommandResult?>(new RoomMoveCommandResult
            {
                RoomMoveHistoryId = Guid.NewGuid(),
                BookingId = command.BookingId,
                BookingNumber = "BK-000777",
                BookingStatus = "CheckedIn",
                OldRoomNumber = "101",
                NewRoomNumber = "205",
                OldAssignmentStatus = "Changed",
                NewAssignmentStatus = "CheckedIn",
                OldRoomStatusAfterMove = "Vacant/Dirty",
                NewRoomStatusAfterMove = "Occupied/Clean",
                MovedOnUtc = DateTime.UtcNow
            });

        public Task<RoomMoveHistoryResult?> GetHistoryAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            Task.FromResult<RoomMoveHistoryResult?>(new RoomMoveHistoryResult { BookingId = bookingId, BookingNumber = "BK-000777" });
    }
}
