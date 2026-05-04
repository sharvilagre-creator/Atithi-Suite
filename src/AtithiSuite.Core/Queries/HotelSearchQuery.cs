namespace AtithiSuite.Core.Queries;

public record HotelSearchRequest(
    string City,
    DateOnly CheckIn,
    DateOnly CheckOut,
    int Adults,
    int Rooms = 1);

public record HotelSearchResult(
    Guid HotelId,
    string Name,
    string? City,
    int? StarRating,
    Guid RoomTypeId,
    string RoomTypeName,
    decimal BasePrice,
    int AvailableCount);
