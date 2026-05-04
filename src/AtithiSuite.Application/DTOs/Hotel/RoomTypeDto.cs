namespace AtithiSuite.Application.DTOs.Hotel;

public class RoomTypeDto
{
    public Guid RoomTypeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int MaxAdults { get; set; }
    public int MaxChildren { get; set; }
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; }
    public int RoomCount { get; set; }
}
