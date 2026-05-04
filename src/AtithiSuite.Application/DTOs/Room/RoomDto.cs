namespace AtithiSuite.Application.DTOs.Room;

public class CreateRoomTypeRequest
{
    public Guid HotelId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int MaxAdults { get; set; }
    public int MaxChildren { get; set; }
    public decimal BasePrice { get; set; }
}

public class CreateRoomRequest
{
    public Guid RoomTypeId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public int? Floor { get; set; }
}

public class BlockDatesRequest
{
    public List<DateOnly> Dates { get; set; } = new();
    public bool Block { get; set; } = true; // true = block, false = unblock
}

public class RoomAvailabilityDto
{
    public string Date { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // available | booked | blocked
}
