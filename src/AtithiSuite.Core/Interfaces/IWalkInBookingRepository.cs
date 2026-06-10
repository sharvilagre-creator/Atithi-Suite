namespace AtithiSuite.Core.Interfaces;

public interface IWalkInBookingRepository
{
    Task<IReadOnlyList<WalkInAssignableRoomResult>> GetAssignableRoomsAsync(WalkInAvailabilityCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WalkInGuestSearchResultRecord>> SearchGuestsAsync(WalkInGuestSearchCommand command, CancellationToken cancellationToken = default);
}

public sealed class WalkInAvailabilityCommand
{
    public Guid HotelId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public Guid RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
}

public sealed class WalkInAssignableRoomResult
{
    public Guid RoomId { get; set; }
    public Guid RoomTypeId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomDisplayName { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string? BedTypeName { get; set; }
    public string? FloorName { get; set; }
    public string? BuildingName { get; set; }
    public string OccupancyStatus { get; set; } = "Vacant";
    public string HousekeepingStatus { get; set; } = "Clean";
    public string MaintenanceStatus { get; set; } = "None";
    public string OperationalStatus { get; set; } = "Active";
    public bool IsAvailableForBooking { get; set; }
}

public sealed class WalkInGuestSearchCommand
{
    public Guid? HotelId { get; set; }
    public string? MobileNumber { get; set; }
    public string? MobileDigits { get; set; }
    public string? DocumentNumber { get; set; }
    public string? Query { get; set; }
    public string? QueryDigits { get; set; }
}

public sealed class WalkInGuestSearchResultRecord
{
    public Guid? CustomerId { get; set; }
    public Guid GuestId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Nationality { get; set; }
    public string? AddressLine { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
    public bool IsBlacklisted { get; set; }
    public string? BlacklistReason { get; set; }
    public IReadOnlyList<WalkInGuestDocumentResultRecord> Documents { get; set; } = Array.Empty<WalkInGuestDocumentResultRecord>();
}

public sealed class WalkInGuestDocumentResultRecord
{
    public Guid Id { get; set; }
    public int DocumentTypeId { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public sealed class WalkInBookingRepositoryException : Exception
{
    public WalkInBookingRepositoryException(string message, bool isConflict = false, Exception? innerException = null)
        : base(message, innerException) => IsConflict = isConflict;

    public bool IsConflict { get; }
}
