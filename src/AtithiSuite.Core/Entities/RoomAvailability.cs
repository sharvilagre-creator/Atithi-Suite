namespace AtithiSuite.Core.Entities;

public class RoomAvailability
{
    public Guid RoomId { get; set; }
    public DateOnly Date { get; set; }
    public bool IsBooked { get; set; } = false;
    public decimal? PriceOverride { get; set; }

    public Room Room { get; set; } = null!;
}
