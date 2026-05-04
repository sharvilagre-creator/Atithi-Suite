using AtithiSuite.Application.DTOs.Room;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IRoomService
{
    Task<Guid> CreateRoomTypeAsync(CreateRoomTypeRequest request, Guid ownerId);
    Task<Guid> CreateRoomAsync(CreateRoomRequest request, Guid ownerId);
    Task<bool> BlockDatesAsync(Guid roomId, BlockDatesRequest request, Guid ownerId);
    Task<List<RoomAvailabilityDto>> GetAvailabilityAsync(Guid roomId, int year, int month);
}

public class RoomService : IRoomService
{
    private readonly IRoomRepository _roomRepo;
    private readonly IHotelRepository _hotelRepo;

    public RoomService(IRoomRepository roomRepo, IHotelRepository hotelRepo)
    {
        _roomRepo  = roomRepo;
        _hotelRepo = hotelRepo;
    }

    public async Task<Guid> CreateRoomTypeAsync(CreateRoomTypeRequest req, Guid ownerId)
    {
        // Verify ownership
        var hotel = await _hotelRepo.GetByIdAsync(req.HotelId);
        if (hotel is null || hotel.OwnerId != ownerId)
            throw new UnauthorizedAccessException("Hotel not found or not owned by you.");

        var roomType = new RoomType
        {
            RoomTypeId  = Guid.NewGuid(),
            HotelId     = req.HotelId,
            Name        = req.Name,
            MaxAdults   = (byte)req.MaxAdults,
            MaxChildren = (byte)req.MaxChildren,
            BasePrice   = req.BasePrice,
            IsActive    = true
        };

        return await _roomRepo.CreateRoomTypeAsync(roomType);
    }

    public async Task<Guid> CreateRoomAsync(CreateRoomRequest req, Guid ownerId)
    {
        var roomType = await _roomRepo.GetRoomTypeByIdAsync(req.RoomTypeId);
        if (roomType is null) throw new KeyNotFoundException("Room type not found.");

        var hotel = await _hotelRepo.GetByIdAsync(roomType.HotelId);
        if (hotel is null || hotel.OwnerId != ownerId)
            throw new UnauthorizedAccessException("Hotel not found or not owned by you.");

        var room = new Room
        {
            RoomId     = Guid.NewGuid(),
            RoomTypeId = req.RoomTypeId,
            RoomNumber = req.RoomNumber,
            Floor      = req.Floor.HasValue ? (byte?)req.Floor.Value : null,
            IsActive   = true
        };

        await _roomRepo.CreateRoomAsync(room);
        // Generate 365 days of availability (Dapper bulk insert)
        await _roomRepo.GenerateAvailabilityAsync(room.RoomId);

        return room.RoomId;
    }

    public async Task<bool> BlockDatesAsync(Guid roomId, BlockDatesRequest req, Guid ownerId)
    {
        var room = await _roomRepo.GetRoomByIdAsync(roomId);
        if (room is null) return false;

        var roomType = await _roomRepo.GetRoomTypeByIdAsync(room.RoomTypeId);
        var hotel    = roomType is null ? null : await _hotelRepo.GetByIdAsync(roomType.HotelId);
        if (hotel is null || hotel.OwnerId != ownerId) return false;

        if (req.Block)
            await _roomRepo.BlockDatesAsync(roomId, req.Dates);
        else
            await _roomRepo.UnblockDatesAsync(roomId, req.Dates);

        return true;
    }

    public async Task<List<RoomAvailabilityDto>> GetAvailabilityAsync(Guid roomId, int year, int month)
    {
        // Delegated to RoomRepository via Dapper
        // Returns a placeholder â€” actual Dapper call is in the controller for simplicity
        return new List<RoomAvailabilityDto>();
    }
}
