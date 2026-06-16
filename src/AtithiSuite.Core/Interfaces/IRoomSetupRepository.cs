using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IRoomSetupRepository
{
    Task<BedTypeListResult> ListBedTypesAsync(BedTypeListCommand command, CancellationToken cancellationToken = default);
    Task<BedType?> GetBedTypeAsync(long id, CancellationToken cancellationToken = default);
    Task<BedType?> GetBedTypeByCodeAsync(string bedTypeCode, CancellationToken cancellationToken = default);
    Task<bool> BedTypeCodeExistsAsync(string bedTypeCode, long? excludeId = null, CancellationToken cancellationToken = default);
    Task<BedTypeDataRow> CreateBedTypeAsync(BedTypeWriteCommand command, CancellationToken cancellationToken = default);
    Task<bool> UpdateBedTypeAsync(BedTypeWriteCommand command, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteBedTypeAsync(long id, CancellationToken cancellationToken = default);
    Task<RoomViewTypeListResult> ListRoomViewTypesAsync(RoomViewTypeListCommand command, CancellationToken cancellationToken = default);
    Task<RoomViewType?> GetRoomViewTypeAsync(long id, CancellationToken cancellationToken = default);
    Task<RoomViewType?> GetRoomViewTypeByCodeAsync(string viewTypeCode, CancellationToken cancellationToken = default);
    Task<bool> RoomViewTypeCodeExistsAsync(string viewTypeCode, long? excludeId = null, CancellationToken cancellationToken = default);
    Task<RoomViewTypeDataRow> CreateRoomViewTypeAsync(RoomViewTypeWriteCommand command, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomViewTypeAsync(RoomViewTypeWriteCommand command, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRoomViewTypeAsync(long id, CancellationToken cancellationToken = default);
    Task<BuildingListResult> ListBuildingsAsync(BuildingListCommand command, CancellationToken cancellationToken = default);
    Task<Building?> GetBuildingAsync(Guid hotelId, long id, CancellationToken cancellationToken = default);
    Task<Building?> GetBuildingByCodeAsync(Guid hotelId, string buildingCode, CancellationToken cancellationToken = default);
    Task<bool> BuildingExistsAsync(Guid hotelId, long id, CancellationToken cancellationToken = default);
    Task<bool> BuildingCodeExistsAsync(Guid hotelId, string buildingCode, long? excludeId = null, CancellationToken cancellationToken = default);
    Task<BuildingDataRow> CreateBuildingAsync(BuildingWriteCommand command, CancellationToken cancellationToken = default);
    Task<bool> UpdateBuildingAsync(BuildingWriteCommand command, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteBuildingAsync(long id, Guid hotelId, Guid? actorUserId = null, CancellationToken cancellationToken = default);
    Task<FloorListResult> ListFloorsAsync(FloorListCommand command, CancellationToken cancellationToken = default);
    Task<Floor?> GetFloorAsync(Guid hotelId, long id, long? buildingId = null, CancellationToken cancellationToken = default);
    Task<Floor?> GetFloorByCodeAsync(Guid hotelId, long buildingId, string floorCode, CancellationToken cancellationToken = default);
    Task<bool> FloorExistsAsync(Guid hotelId, long id, long? buildingId = null, CancellationToken cancellationToken = default);
    Task<bool> FloorCodeExistsAsync(Guid hotelId, string floorCode, long? excludeId = null, CancellationToken cancellationToken = default);
    Task<FloorDataRow> CreateFloorAsync(FloorWriteCommand command, CancellationToken cancellationToken = default);
    Task<bool> UpdateFloorAsync(FloorWriteCommand command, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteFloorAsync(long id, Guid hotelId, Guid? actorUserId = null, CancellationToken cancellationToken = default);
    Task<RoomTypeMasterListResult> ListRoomTypesAsync(RoomTypeMasterListCommand command, CancellationToken cancellationToken = default);
    Task<RoomType?> GetRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default);
    Task<RoomType?> GetRoomTypeByCodeAsync(Guid hotelId, string roomTypeCode, CancellationToken cancellationToken = default);
    Task<bool> RoomTypeExistsAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default);
    Task<bool> RoomTypeCodeExistsAsync(Guid hotelId, string roomTypeCode, Guid? excludeRoomTypeId = null, CancellationToken cancellationToken = default);
    Task<RoomType> CreateRoomTypeAsync(RoomType roomType, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomTypeAsync(RoomType roomType, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default);
    Task<RoomMasterListResult> ListRoomsAsync(RoomMasterListCommand command, CancellationToken cancellationToken = default);
    Task<Room?> GetRoomAsync(Guid roomId, bool includeLookups = false, CancellationToken cancellationToken = default);
    Task<Room?> GetRoomAsync(Guid hotelId, Guid roomId, bool includeLookups = false, CancellationToken cancellationToken = default);
    Task<bool> RoomExistsAsync(Guid roomId, CancellationToken cancellationToken = default);
    Task<bool> RoomExistsForAccessAsync(Guid roomId, Guid? currentUserId, bool canViewAll, IReadOnlyCollection<Guid>? hotelAccessIds, CancellationToken cancellationToken = default);
    Task<bool> RoomNumberExistsAsync(Guid hotelId, string roomNumber, Guid? excludeRoomId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomNumberMatchRow>> ListExistingRoomNumbersAsync(Guid hotelId, IReadOnlyCollection<string> roomNumbers, CancellationToken cancellationToken = default);
    Task<Room> CreateRoomAsync(Room room, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomAsync(Room room, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRoomAsync(Guid hotelId, Guid roomId, Guid? actorUserId = null, CancellationToken cancellationToken = default);
    Task<BulkRoomCreateResult> BulkCreateRoomsAsync(BulkRoomCreateCommand command, CancellationToken cancellationToken = default);
    Task AddRoomImportBatchAsync(RoomImportBatch batch, CancellationToken cancellationToken = default);
    Task<RoomImportBatch?> GetRoomImportBatchAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task UpdateRoomImportBatchCompletionAsync(RoomImportBatch batch, CancellationToken cancellationToken = default);
    Task<RoomStatusUpdateResult> UpdateRoomStatusesAsync(RoomStatusUpdateCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomStatusInventoryRow>> ListRoomStatusInventorySnapshotsAsync(Guid hotelId, IReadOnlyCollection<Guid> roomIds, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomStatusAsync(Room room, RoomStatusHistory history, CancellationToken cancellationToken = default);
    Task<RoomStatusHistoryListResult> ListRoomStatusHistoryAsync(Guid roomId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Room>> ListRoomsForReportsAsync(RoomReportQueryCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomStatusHistory>> ListRoomStatusHistoryForReportsAsync(RoomReportQueryCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookingRoom>> ListRoomAssignmentsForReportsAsync(RoomReportQueryCommand command, CancellationToken cancellationToken = default);
    Task<Hotel?> GetHotelAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<Hotel?> GetActiveHotelByCodeAsync(string hotelCode, CancellationToken cancellationToken = default);
    Task<bool> HasFutureRoomAssignmentAsync(Guid roomId, DateOnly fromDate, CancellationToken cancellationToken = default);
    Task<bool> HasRoomAssignmentHistoryAsync(Guid roomId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomMediaAsset>> ListRoomPhotosAsync(Guid roomId, CancellationToken cancellationToken = default);
    Task<RoomMediaAsset?> GetRoomPhotoAsync(Guid roomId, Guid photoId, CancellationToken cancellationToken = default);
    Task<int> CountRoomPhotosAsync(Guid roomId, CancellationToken cancellationToken = default);
    Task<RoomMediaAsset> CreateRoomPhotoAsync(RoomMediaAsset photo, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomPhotoAsync(RoomMediaAsset photo, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRoomPhotoAsync(Guid roomId, Guid photoId, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task ClearPrimaryRoomPhotosAsync(Guid roomId, Guid exceptPhotoId, CancellationToken cancellationToken = default);
    Task<RoomAmenityListResult> ListRoomAmenitiesAsync(RoomAmenityListCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Amenity>> ListActiveRoomAssignableAmenitiesAsync(IReadOnlyCollection<int> amenityIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Amenity>> ListAmenitiesByIdsAsync(IReadOnlyCollection<int> amenityIds, CancellationToken cancellationToken = default);
    Task ReplaceRoomAmenitiesAsync(Guid roomId, IReadOnlyList<RoomAmenity> assignments, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task AdjustFutureRoomInventoryAsync(Guid hotelId, Guid roomTypeId, int totalRoomsDelta, DateOnly fromDate, CancellationToken cancellationToken = default);
}

public sealed class BedTypeListCommand
{
    public string LanguageCode { get; set; } = "en-IN";
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 100;
}

public sealed class BedTypeWriteCommand
{
    public long Id { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string BedTypeCode { get; set; } = string.Empty;
    public string BedTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class BedTypeDataRow
{
    public long Id { get; set; }
    public string BedTypeCode { get; set; } = string.Empty;
    public string BedTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public bool TranslationFallbackUsed { get; set; }
    public int TotalCount { get; set; }
}

public sealed class BedTypeListResult
{
    public IReadOnlyList<BedTypeDataRow> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class RoomViewTypeListCommand
{
    public string LanguageCode { get; set; } = "en-IN";
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 100;
}

public sealed class RoomViewTypeWriteCommand
{
    public long Id { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string ViewTypeCode { get; set; } = string.Empty;
    public string ViewTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class RoomViewTypeDataRow
{
    public long Id { get; set; }
    public string ViewTypeCode { get; set; } = string.Empty;
    public string ViewTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public bool TranslationFallbackUsed { get; set; }
    public int TotalCount { get; set; }
}

public sealed class RoomViewTypeListResult
{
    public IReadOnlyList<RoomViewTypeDataRow> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class BuildingListCommand
{
    public Guid? HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 100;
}

public sealed class BuildingWriteCommand
{
    public long Id { get; set; }
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string BuildingCode { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? ActorUserId { get; set; }
}

public sealed class BuildingDataRow
{
    public long Id { get; set; }
    public Guid HotelId { get; set; }
    public string HotelCode { get; set; } = string.Empty;
    public string HotelName { get; set; } = string.Empty;
    public string BuildingCode { get; set; } = string.Empty;
    public string BuildingName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public bool TranslationFallbackUsed { get; set; }
    public int TotalCount { get; set; }
}

public sealed class BuildingListResult
{
    public IReadOnlyList<BuildingDataRow> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class FloorListCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 100;
}

public sealed class FloorWriteCommand
{
    public long Id { get; set; }
    public Guid HotelId { get; set; }
    public long BuildingId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string FloorCode { get; set; } = string.Empty;
    public string FloorName { get; set; } = string.Empty;
    public int? FloorNumber { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public Guid? ActorUserId { get; set; }
}

public sealed class FloorDataRow
{
    public long Id { get; set; }
    public Guid HotelId { get; set; }
    public long BuildingId { get; set; }
    public string? BuildingName { get; set; }
    public string FloorCode { get; set; } = string.Empty;
    public string FloorName { get; set; } = string.Empty;
    public int? FloorNumber { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public bool TranslationFallbackUsed { get; set; }
    public int TotalCount { get; set; }
}

public sealed class FloorListResult
{
    public IReadOnlyList<FloorDataRow> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class RoomTypeMasterListCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 100;
}

public sealed class RoomTypeMasterDataRow
{
    public Guid RoomTypeId { get; set; }
    public Guid HotelId { get; set; }
    public string RoomTypeCode { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int BaseOccupancy { get; set; }
    public int MaxOccupancy { get; set; }
    public int MaxAdults { get; set; }
    public int MaxChildren { get; set; }
    public decimal? BaseRate { get; set; }
    public int DisplayOrder { get; set; }
    public string Status { get; set; } = "Active";
    public bool TranslationFallbackUsed { get; set; }
    public int TotalCount { get; set; }
}

public sealed class RoomTypeMasterListResult
{
    public IReadOnlyList<RoomTypeMasterDataRow> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class RoomMasterListCommand
{
    public Guid HotelId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string? Search { get; set; }
    public long? BuildingId { get; set; }
    public long? FloorId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public string? OccupancyStatus { get; set; }
    public string? HousekeepingStatus { get; set; }
    public string? MaintenanceStatus { get; set; }
    public string? OperationalStatus { get; set; }
    public bool? IsAvailableForBooking { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 100;
}

public sealed class RoomMasterDataRow
{
    public Guid RoomId { get; set; }
    public Guid HotelId { get; set; }
    public string HotelName { get; set; } = string.Empty;
    public long BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public long FloorId { get; set; }
    public string FloorName { get; set; } = string.Empty;
    public Guid RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string? RoomName { get; set; }
    public string? RoomDisplayName { get; set; }
    public string? RoomDescription { get; set; }
    public long? BedTypeId { get; set; }
    public string? BedTypeName { get; set; }
    public long? RoomViewTypeId { get; set; }
    public string? RoomViewTypeName { get; set; }
    public string? PhoneExtension { get; set; }
    public string? KeyCardNumber { get; set; }
    public decimal? AreaSqFt { get; set; }
    public decimal? AreaSqMtr { get; set; }
    public bool SmokingAllowed { get; set; }
    public bool ExtraBedAllowed { get; set; }
    public int MaxExtraBeds { get; set; }
    public string OccupancyStatus { get; set; } = "Vacant";
    public string HousekeepingStatus { get; set; } = "Clean";
    public string MaintenanceStatus { get; set; } = "None";
    public string OperationalStatus { get; set; } = "Active";
    public bool IsAvailableForBooking { get; set; } = true;
    public bool IsFeatured { get; set; }
    public int DisplayOrder { get; set; }
    public string? Remarks { get; set; }
    public int TotalCount { get; set; }
}

public sealed class RoomMasterListResult
{
    public IReadOnlyList<RoomMasterDataRow> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class BulkRoomCreateCommand
{
    public Guid HotelId { get; set; }
    public long BuildingId { get; set; }
    public long FloorId { get; set; }
    public Guid RoomTypeId { get; set; }
    public long? BedTypeId { get; set; }
    public long? RoomViewTypeId { get; set; }
    public string? RoomDescription { get; set; }
    public decimal? AreaSqFt { get; set; }
    public decimal? AreaSqMtr { get; set; }
    public bool SmokingAllowed { get; set; }
    public bool ExtraBedAllowed { get; set; }
    public int MaxExtraBeds { get; set; }
    public string OccupancyStatus { get; set; } = "Vacant";
    public string HousekeepingStatus { get; set; } = "Clean";
    public string MaintenanceStatus { get; set; } = "None";
    public string OperationalStatus { get; set; } = "Active";
    public bool IsAvailableForBooking { get; set; } = true;
    public bool IsFeatured { get; set; }
    public string? Remarks { get; set; }
    public IReadOnlyList<BulkRoomCreateItemCommand> Rooms { get; set; } = [];
}

public sealed class BulkRoomCreateItemCommand
{
    public string RoomNumber { get; set; } = string.Empty;
    public string? RoomName { get; set; }
    public string? RoomDisplayName { get; set; }
    public int DisplayOrder { get; set; }
    public string? PhoneExtension { get; set; }
    public string? KeyCardNumber { get; set; }
}

public sealed class BulkRoomCreateRow
{
    public Guid? RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string ResultCode { get; set; } = string.Empty;
    public string ResultMessage { get; set; } = string.Empty;
}

public sealed class BulkRoomCreateResult
{
    public IReadOnlyList<BulkRoomCreateRow> Rows { get; set; } = [];
}

public sealed class RoomStatusUpdateCommand
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<Guid> RoomIds { get; set; } = [];
    public string? OccupancyStatus { get; set; }
    public string? HousekeepingStatus { get; set; }
    public string? MaintenanceStatus { get; set; }
    public string? OperationalStatus { get; set; }
    public bool? IsAvailableForBooking { get; set; }
    public string? Reason { get; set; }
    public bool OverrideAllowed { get; set; }
    public Guid? ActorUserId { get; set; }
}

public sealed class RoomStatusUpdateRow
{
    public Guid? RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string ResultCode { get; set; } = string.Empty;
    public string ResultMessage { get; set; } = string.Empty;
}

public sealed class RoomStatusUpdateResult
{
    public IReadOnlyList<RoomStatusUpdateRow> Rows { get; set; } = [];
}

public sealed class RoomReportQueryCommand
{
    public Guid? HotelId { get; set; }
    public long? BuildingId { get; set; }
    public long? FloorId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? OccupancyStatus { get; set; }
    public string? HousekeepingStatus { get; set; }
    public string? MaintenanceStatus { get; set; }
    public string? OperationalStatus { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }
}

public sealed record RoomNumberMatchRow(Guid RoomId, string RoomNumber);

public sealed record RoomStatusInventoryRow(
    Guid RoomId,
    Guid RoomTypeId,
    string OperationalStatus,
    string MaintenanceStatus,
    bool IsAvailableForBooking);

public sealed class RoomStatusHistoryListResult
{
    public IReadOnlyList<RoomStatusHistory> Items { get; set; } = [];
    public int TotalCount { get; set; }
}

public sealed class RoomAmenityListCommand
{
    public Guid RoomId { get; set; }
    public string LanguageCode { get; set; } = "en-IN";
    public string? Search { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 100;
}

public sealed class RoomAmenityListResult
{
    public IReadOnlyList<RoomAmenity> Items { get; set; } = [];
    public int TotalCount { get; set; }
}
