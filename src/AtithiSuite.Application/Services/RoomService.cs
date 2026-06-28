using AtithiSuite.Application.DTOs.Room;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IRoomService
{
    Task<Guid> CreateRoomTypeAsync(CreateRoomTypeRequest request, Guid ownerId);
    Task<Guid> CreateRoomAsync(CreateRoomRequest request, Guid ownerId);
}

public class RoomService : IRoomService
{
    private readonly IRoomRepository _roomRepo;
    private readonly IHotelRepository _hotelRepo;

    public RoomService(IRoomRepository roomRepo, IHotelRepository hotelRepo)
    {
        _roomRepo = roomRepo;
        _hotelRepo = hotelRepo;
    }

    public async Task<Guid> CreateRoomTypeAsync(CreateRoomTypeRequest req, Guid ownerId)
    {
        var hotel = await _hotelRepo.GetByIdAsync(req.HotelId);
        if (hotel is null || hotel.OwnerId != ownerId)
        {
            throw new UnauthorizedAccessException("Hotel not found or not owned by you.");
        }

        var roomType = new RoomType
        {
            RoomTypeId = Guid.NewGuid(),
            HotelId = req.HotelId,
            Name = req.Name,
            MaxAdults = (byte)req.MaxAdults,
            MaxChildren = (byte)req.MaxChildren,
            BasePrice = req.BasePrice,
            IsActive = true
        };

        return await _roomRepo.CreateRoomTypeAsync(roomType);
    }

    public async Task<Guid> CreateRoomAsync(CreateRoomRequest req, Guid ownerId)
    {
        var roomType = await _roomRepo.GetRoomTypeByIdAsync(req.RoomTypeId);
        if (roomType is null)
        {
            throw new KeyNotFoundException("Room type not found.");
        }

        var hotel = await _hotelRepo.GetByIdAsync(roomType.HotelId);
        if (hotel is null || hotel.OwnerId != ownerId)
        {
            throw new UnauthorizedAccessException("Hotel not found or not owned by you.");
        }

        var room = new Room
        {
            RoomId = Guid.NewGuid(),
            RoomTypeId = req.RoomTypeId,
            HotelId = roomType.HotelId,
            RoomNumber = req.RoomNumber,
            Floor = req.Floor.HasValue ? (byte?)req.Floor.Value : null,
            IsActive = true
        };

        await _roomRepo.CreateRoomAsync(room);
        await _roomRepo.AdjustFutureRoomInventoryAsync(roomType.HotelId, room.RoomTypeId, 1, DateOnly.FromDateTime(DateTime.UtcNow.Date));

        return room.RoomId;
    }
}
