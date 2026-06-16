using System.Data;
using System.Text.Json;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class RoomSetupRepository : IRoomSetupRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IDbConnectionFactory _db;

    public RoomSetupRepository(IDbConnectionFactory db) => _db = db;

    public async Task<BedTypeListResult> ListBedTypesAsync(BedTypeListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = (await QueryAsync<BedTypeDataRow>("dbo.sp_RoomSetup_BedTypes_List", new
        {
            command.LanguageCode,
            command.Search,
            command.Status,
            command.Sort,
            command.Page,
            PageSize = command.PageSize
        }, cancellationToken)).ToList();

        return new BedTypeListResult { Items = rows, TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0 };
    }

    public Task<BedType?> GetBedTypeAsync(long id, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<BedType>("dbo.sp_RoomSetup_BedTypes_Get", new { Id = id }, cancellationToken);

    public Task<BedType?> GetBedTypeByCodeAsync(string bedTypeCode, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<BedType>("dbo.sp_RoomSetup_BedTypes_GetByCode", new { BedTypeCode = bedTypeCode }, cancellationToken);

    public Task<bool> BedTypeCodeExistsAsync(string bedTypeCode, long? excludeId = null, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_BedTypes_CodeExists", new { BedTypeCode = bedTypeCode, ExcludeId = excludeId }, cancellationToken);

    public Task<BedTypeDataRow> CreateBedTypeAsync(BedTypeWriteCommand command, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<BedTypeDataRow>("dbo.sp_RoomSetup_BedTypes_Create", new
        {
            command.BedTypeCode,
            command.BedTypeName,
            command.Description,
            command.DisplayOrder,
            command.Status
        }, cancellationToken);

    public async Task<bool> UpdateBedTypeAsync(BedTypeWriteCommand command, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_RoomSetup_BedTypes_Update", new
        {
            command.Id,
            command.LanguageCode,
            command.BedTypeCode,
            command.BedTypeName,
            command.Description,
            command.DisplayOrder,
            command.Status
        }, cancellationToken) > 0;

    public async Task<bool> SoftDeleteBedTypeAsync(long id, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_RoomSetup_BedTypes_Delete", new { Id = id }, cancellationToken) > 0;

    public async Task<RoomViewTypeListResult> ListRoomViewTypesAsync(RoomViewTypeListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = (await QueryAsync<RoomViewTypeDataRow>("dbo.sp_RoomSetup_RoomViewTypes_List", new
        {
            command.LanguageCode,
            command.Search,
            command.Status,
            command.Sort,
            command.Page,
            PageSize = command.PageSize
        }, cancellationToken)).ToList();

        return new RoomViewTypeListResult { Items = rows, TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0 };
    }

    public Task<RoomViewType?> GetRoomViewTypeAsync(long id, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<RoomViewType>("dbo.sp_RoomSetup_RoomViewTypes_Get", new { Id = id }, cancellationToken);

    public Task<RoomViewType?> GetRoomViewTypeByCodeAsync(string viewTypeCode, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<RoomViewType>("dbo.sp_RoomSetup_RoomViewTypes_GetByCode", new { ViewTypeCode = viewTypeCode }, cancellationToken);

    public Task<bool> RoomViewTypeCodeExistsAsync(string viewTypeCode, long? excludeId = null, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_RoomViewTypes_CodeExists", new { ViewTypeCode = viewTypeCode, ExcludeId = excludeId }, cancellationToken);

    public Task<RoomViewTypeDataRow> CreateRoomViewTypeAsync(RoomViewTypeWriteCommand command, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<RoomViewTypeDataRow>("dbo.sp_RoomSetup_RoomViewTypes_Create", new
        {
            command.ViewTypeCode,
            command.ViewTypeName,
            command.Description,
            command.DisplayOrder,
            command.Status
        }, cancellationToken);

    public async Task<bool> UpdateRoomViewTypeAsync(RoomViewTypeWriteCommand command, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_RoomSetup_RoomViewTypes_Update", new
        {
            command.Id,
            command.LanguageCode,
            command.ViewTypeCode,
            command.ViewTypeName,
            command.Description,
            command.DisplayOrder,
            command.Status
        }, cancellationToken) > 0;

    public async Task<bool> SoftDeleteRoomViewTypeAsync(long id, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_RoomSetup_RoomViewTypes_Delete", new { Id = id }, cancellationToken) > 0;

    public async Task<BuildingListResult> ListBuildingsAsync(BuildingListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = (await QueryAsync<BuildingDataRow>("dbo.sp_PropertySetup_Buildings_List", new
        {
            command.HotelId,
            command.LanguageCode,
            command.Search,
            command.Status,
            command.Sort,
            command.Page,
            PageSize = command.PageSize
        }, cancellationToken)).ToList();

        return new BuildingListResult { Items = rows, TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0 };
    }

    public Task<Building?> GetBuildingAsync(Guid hotelId, long id, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<Building>("dbo.sp_RoomSetup_Buildings_Get", new { HotelId = hotelId, Id = id }, cancellationToken);

    public Task<Building?> GetBuildingByCodeAsync(Guid hotelId, string buildingCode, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<Building>("dbo.sp_RoomSetup_Buildings_GetByCode", new { HotelId = hotelId, BuildingCode = buildingCode }, cancellationToken);

    public Task<bool> BuildingExistsAsync(Guid hotelId, long id, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_Buildings_Exists", new { HotelId = hotelId, Id = id }, cancellationToken);

    public Task<bool> BuildingCodeExistsAsync(Guid hotelId, string buildingCode, long? excludeId = null, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_Buildings_CodeExists", new { HotelId = hotelId, BuildingCode = buildingCode, ExcludeId = excludeId }, cancellationToken);

    public Task<BuildingDataRow> CreateBuildingAsync(BuildingWriteCommand command, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<BuildingDataRow>("dbo.sp_PropertySetup_Buildings_Create", new
        {
            command.HotelId,
            command.LanguageCode,
            command.BuildingCode,
            command.BuildingName,
            command.Description,
            command.DisplayOrder,
            command.Status,
            command.ActorUserId
        }, cancellationToken);

    public async Task<bool> UpdateBuildingAsync(BuildingWriteCommand command, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_PropertySetup_Buildings_Update", new
        {
            command.Id,
            command.HotelId,
            command.LanguageCode,
            command.BuildingCode,
            command.BuildingName,
            command.Description,
            command.DisplayOrder,
            command.Status,
            command.ActorUserId
        }, cancellationToken) > 0;

    public async Task<bool> SoftDeleteBuildingAsync(long id, Guid hotelId, Guid? actorUserId = null, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_PropertySetup_Buildings_Delete", new { Id = id, HotelId = hotelId, ActorUserId = actorUserId }, cancellationToken) > 0;

    public async Task<FloorListResult> ListFloorsAsync(FloorListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = (await QueryAsync<FloorDataRow>("dbo.sp_PropertySetup_Floors_List", new
        {
            command.HotelId,
            command.LanguageCode,
            command.Search,
            command.Status,
            command.Sort,
            command.Page,
            PageSize = command.PageSize
        }, cancellationToken)).ToList();

        return new FloorListResult { Items = rows, TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0 };
    }

    public Task<Floor?> GetFloorAsync(Guid hotelId, long id, long? buildingId = null, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<Floor>("dbo.sp_RoomSetup_Floors_Get", new { HotelId = hotelId, Id = id, BuildingId = buildingId }, cancellationToken);

    public Task<Floor?> GetFloorByCodeAsync(Guid hotelId, long buildingId, string floorCode, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<Floor>("dbo.sp_RoomSetup_Floors_GetByCode", new { HotelId = hotelId, BuildingId = buildingId, FloorCode = floorCode }, cancellationToken);

    public Task<bool> FloorExistsAsync(Guid hotelId, long id, long? buildingId = null, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_Floors_Exists", new { HotelId = hotelId, Id = id, BuildingId = buildingId }, cancellationToken);

    public Task<bool> FloorCodeExistsAsync(Guid hotelId, string floorCode, long? excludeId = null, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_Floors_CodeExists", new { HotelId = hotelId, FloorCode = floorCode, ExcludeId = excludeId }, cancellationToken);

    public Task<FloorDataRow> CreateFloorAsync(FloorWriteCommand command, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<FloorDataRow>("dbo.sp_PropertySetup_Floors_Create", new
        {
            command.HotelId,
            command.BuildingId,
            command.LanguageCode,
            command.FloorCode,
            command.FloorName,
            command.FloorNumber,
            command.Description,
            command.DisplayOrder,
            command.Status,
            command.ActorUserId
        }, cancellationToken);

    public async Task<bool> UpdateFloorAsync(FloorWriteCommand command, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_PropertySetup_Floors_Update", new
        {
            command.Id,
            command.HotelId,
            command.BuildingId,
            command.LanguageCode,
            command.FloorCode,
            command.FloorName,
            command.FloorNumber,
            command.Description,
            command.DisplayOrder,
            command.Status,
            command.ActorUserId
        }, cancellationToken) > 0;

    public async Task<bool> SoftDeleteFloorAsync(long id, Guid hotelId, Guid? actorUserId = null, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_PropertySetup_Floors_Delete", new { Id = id, HotelId = hotelId, ActorUserId = actorUserId }, cancellationToken) > 0;

    public async Task<RoomTypeMasterListResult> ListRoomTypesAsync(RoomTypeMasterListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = (await QueryAsync<RoomTypeMasterDataRow>("dbo.sp_RoomSetup_RoomTypes_List", new
        {
            command.HotelId,
            command.LanguageCode,
            command.Search,
            command.Status,
            command.Sort,
            command.Page,
            PageSize = command.PageSize
        }, cancellationToken)).ToList();

        return new RoomTypeMasterListResult { Items = rows, TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0 };
    }

    public Task<RoomType?> GetRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<RoomType>("dbo.sp_RoomSetup_RoomTypes_GetRow", new { HotelId = hotelId, RoomTypeId = roomTypeId }, cancellationToken);

    public Task<RoomType?> GetRoomTypeByCodeAsync(Guid hotelId, string roomTypeCode, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<RoomType>("dbo.sp_RoomSetup_RoomTypes_GetByCode", new { HotelId = hotelId, RoomTypeCode = roomTypeCode }, cancellationToken);

    public Task<bool> RoomTypeExistsAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_RoomTypes_Exists", new { HotelId = hotelId, RoomTypeId = roomTypeId }, cancellationToken);

    public Task<bool> RoomTypeCodeExistsAsync(Guid hotelId, string roomTypeCode, Guid? excludeRoomTypeId = null, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_RoomTypes_CodeExists", new { HotelId = hotelId, RoomTypeCode = roomTypeCode, ExcludeRoomTypeId = excludeRoomTypeId }, cancellationToken);

    public async Task<RoomType> CreateRoomTypeAsync(RoomType roomType, CancellationToken cancellationToken = default)
    {
        var id = await QuerySingleAsync<Guid>("dbo.sp_RoomSetup_RoomTypes_Create", ToRoomTypeParameters(roomType), cancellationToken);
        return (await GetRoomTypeAsync(roomType.HotelId, id, cancellationToken))!;
    }

    public async Task<bool> UpdateRoomTypeAsync(RoomType roomType, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_RoomSetup_RoomTypes_Update", ToRoomTypeParameters(roomType), cancellationToken) > 0;

    public async Task<bool> SoftDeleteRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_RoomSetup_RoomTypes_Delete", new { HotelId = hotelId, RoomTypeId = roomTypeId }, cancellationToken) > 0;

    public async Task<RoomMasterListResult> ListRoomsAsync(RoomMasterListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = (await QueryAsync<RoomMasterDataRow>("dbo.sp_RoomSetup_Rooms_List", new
        {
            command.HotelId,
            command.LanguageCode,
            command.Search,
            command.BuildingId,
            command.FloorId,
            command.RoomTypeId,
            command.OccupancyStatus,
            command.HousekeepingStatus,
            command.MaintenanceStatus,
            command.OperationalStatus,
            command.IsAvailableForBooking,
            command.Sort,
            command.Page,
            PageSize = command.PageSize
        }, cancellationToken)).ToList();

        return new RoomMasterListResult { Items = rows, TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0 };
    }

    public Task<Room?> GetRoomAsync(Guid roomId, bool includeLookups = false, CancellationToken cancellationToken = default) =>
        GetRoomCoreAsync(null, roomId, includeLookups, cancellationToken);

    public Task<Room?> GetRoomAsync(Guid hotelId, Guid roomId, bool includeLookups = false, CancellationToken cancellationToken = default) =>
        GetRoomCoreAsync(hotelId, roomId, includeLookups, cancellationToken);

    public Task<bool> RoomExistsAsync(Guid roomId, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_Rooms_Exists", new { RoomId = roomId }, cancellationToken);

    public Task<bool> RoomExistsForAccessAsync(Guid roomId, Guid? currentUserId, bool canViewAll, IReadOnlyCollection<Guid>? hotelAccessIds, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_Rooms_ExistsForAccess", new
        {
            RoomId = roomId,
            CurrentUserId = currentUserId,
            CanViewAll = canViewAll,
            HotelAccessIdsJson = Serialize(hotelAccessIds ?? [])
        }, cancellationToken);

    public Task<bool> RoomNumberExistsAsync(Guid hotelId, string roomNumber, Guid? excludeRoomId = null, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_Rooms_NumberExists", new { HotelId = hotelId, RoomNumber = roomNumber, ExcludeRoomId = excludeRoomId }, cancellationToken);

    public async Task<IReadOnlyList<RoomNumberMatchRow>> ListExistingRoomNumbersAsync(Guid hotelId, IReadOnlyCollection<string> roomNumbers, CancellationToken cancellationToken = default) =>
        (await QueryAsync<RoomNumberMatchRow>("dbo.sp_RoomSetup_Rooms_ListExistingNumbers", new { HotelId = hotelId, RoomNumbersJson = Serialize(roomNumbers) }, cancellationToken)).ToList();

    public async Task<Room> CreateRoomAsync(Room room, CancellationToken cancellationToken = default)
    {
        var id = await QuerySingleAsync<Guid>("dbo.sp_RoomSetup_Rooms_Create", ToRoomParameters(room), cancellationToken);
        return (await GetRoomAsync(room.HotelId!.Value, id, includeLookups: true, cancellationToken))!;
    }

    public async Task<bool> UpdateRoomAsync(Room room, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_RoomSetup_Rooms_Update", ToRoomParameters(room), cancellationToken) > 0;

    public async Task<bool> SoftDeleteRoomAsync(Guid hotelId, Guid roomId, Guid? actorUserId = null, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_RoomSetup_Rooms_Delete", new { HotelId = hotelId, RoomId = roomId, ActorUserId = actorUserId }, cancellationToken) > 0;

    public async Task<BulkRoomCreateResult> BulkCreateRoomsAsync(BulkRoomCreateCommand command, CancellationToken cancellationToken = default)
    {
        var rows = (await QueryAsync<BulkRoomCreateRow>("dbo.sp_RoomSetup_Rooms_BulkCreate", new
        {
            command.HotelId,
            command.BuildingId,
            command.FloorId,
            command.RoomTypeId,
            command.BedTypeId,
            command.RoomViewTypeId,
            command.RoomDescription,
            command.AreaSqFt,
            command.AreaSqMtr,
            command.SmokingAllowed,
            command.ExtraBedAllowed,
            command.MaxExtraBeds,
            command.OccupancyStatus,
            command.HousekeepingStatus,
            command.MaintenanceStatus,
            command.OperationalStatus,
            command.IsAvailableForBooking,
            command.IsFeatured,
            command.Remarks,
            RoomsJson = Serialize(command.Rooms)
        }, cancellationToken)).ToList();

        return new BulkRoomCreateResult { Rows = rows };
    }

    public Task AddRoomImportBatchAsync(RoomImportBatch batch, CancellationToken cancellationToken = default) =>
        ExecuteAsync("dbo.sp_RoomSetup_RoomImportBatches_Create", new
        {
            batch.Id,
            batch.HotelId,
            batch.SourceType,
            batch.FileName,
            batch.Status,
            batch.TotalRows,
            batch.ValidRows,
            batch.FailedRows,
            batch.CreatedBy,
            batch.CreatedOnUtc,
            RowsJson = Serialize(batch.Rows.Select(ToRoomImportRowPayload))
        }, cancellationToken);

    public async Task<RoomImportBatch?> GetRoomImportBatchAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_RoomSetup_RoomImportBatches_Get",
            new { BatchId = batchId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var batch = await multi.ReadSingleOrDefaultAsync<RoomImportBatch>();
        if (batch is null) return null;

        batch.Rows = (await multi.ReadAsync<RoomImportRow>()).ToList();
        return batch;
    }

    public Task UpdateRoomImportBatchCompletionAsync(RoomImportBatch batch, CancellationToken cancellationToken = default) =>
        ExecuteAsync("dbo.sp_RoomSetup_RoomImportBatches_Complete", new
        {
            batch.Id,
            batch.Status,
            batch.ValidRows,
            batch.FailedRows,
            batch.CompletedOnUtc,
            RowsJson = Serialize(batch.Rows.Select(ToRoomImportRowPayload))
        }, cancellationToken);

    public async Task<RoomStatusUpdateResult> UpdateRoomStatusesAsync(RoomStatusUpdateCommand command, CancellationToken cancellationToken = default)
    {
        var rows = (await QueryAsync<RoomStatusUpdateRow>("dbo.sp_RoomSetup_Rooms_StatusUpdate", new
        {
            command.HotelId,
            RoomIdsJson = Serialize(command.RoomIds),
            command.OccupancyStatus,
            command.HousekeepingStatus,
            command.MaintenanceStatus,
            command.OperationalStatus,
            command.IsAvailableForBooking,
            command.Reason,
            command.OverrideAllowed,
            command.ActorUserId
        }, cancellationToken)).ToList();

        return new RoomStatusUpdateResult { Rows = rows };
    }

    public async Task<IReadOnlyList<RoomStatusInventoryRow>> ListRoomStatusInventorySnapshotsAsync(Guid hotelId, IReadOnlyCollection<Guid> roomIds, CancellationToken cancellationToken = default) =>
        (await QueryAsync<RoomStatusInventoryRow>("dbo.sp_RoomSetup_Rooms_StatusInventorySnapshots", new { HotelId = hotelId, RoomIdsJson = Serialize(roomIds) }, cancellationToken)).ToList();

    public async Task<bool> UpdateRoomStatusAsync(Room room, RoomStatusHistory history, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_RoomSetup_Rooms_UpdateStatus", new
        {
            room.RoomId,
            room.HotelId,
            room.OccupancyStatus,
            room.HousekeepingStatus,
            room.MaintenanceStatus,
            room.OperationalStatus,
            room.IsAvailableForBooking,
            room.IsActive,
            room.ModifiedBy,
            room.ModifiedOnUtc,
            HistoryId = history.Id,
            history.PreviousOccupancyStatus,
            history.NewOccupancyStatus,
            history.PreviousHousekeepingStatus,
            history.NewHousekeepingStatus,
            history.PreviousMaintenanceStatus,
            history.NewMaintenanceStatus,
            history.PreviousOperationalStatus,
            history.NewOperationalStatus,
            history.PreviousIsAvailableForBooking,
            history.NewIsAvailableForBooking,
            history.EffectiveFrom,
            history.EffectiveTo,
            history.Reason,
            history.OverrideAllowed,
            HistoryCreatedBy = history.CreatedBy,
            HistoryCreatedOnUtc = history.CreatedOnUtc,
            history.CorrelationId
        }, cancellationToken) > 0;

    public async Task<RoomStatusHistoryListResult> ListRoomStatusHistoryAsync(Guid roomId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var rows = (await QueryAsync<RoomStatusHistoryRow>("dbo.sp_RoomSetup_RoomStatusHistory_List", new { RoomId = roomId, Page = page, PageSize = pageSize }, cancellationToken)).ToList();
        return new RoomStatusHistoryListResult
        {
            Items = rows.Select(x => (RoomStatusHistory)x).ToList(),
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<IReadOnlyList<Room>> ListRoomsForReportsAsync(RoomReportQueryCommand command, CancellationToken cancellationToken = default) =>
        (await QueryAsync<RoomReportRoomRow>("dbo.sp_RoomSetup_Reports_Rooms_List", ReportParameters(command), cancellationToken))
            .Select(ToReportRoom)
            .ToList();

    public async Task<IReadOnlyList<RoomStatusHistory>> ListRoomStatusHistoryForReportsAsync(RoomReportQueryCommand command, CancellationToken cancellationToken = default) =>
        (await QueryAsync<RoomStatusHistoryReportRow>("dbo.sp_RoomSetup_Reports_StatusHistory_List", ReportParameters(command), cancellationToken))
            .Select(ToReportHistory)
            .ToList();

    public async Task<IReadOnlyList<BookingRoom>> ListRoomAssignmentsForReportsAsync(RoomReportQueryCommand command, CancellationToken cancellationToken = default) =>
        (await QueryAsync<BookingRoomReportRow>("dbo.sp_RoomSetup_Reports_Assignments_List", ReportParameters(command), cancellationToken))
            .Select(ToReportBookingRoom)
            .ToList();

    public Task<Hotel?> GetHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<Hotel>("dbo.sp_RoomSetup_Hotels_Get", new { HotelId = hotelId }, cancellationToken);

    public Task<Hotel?> GetActiveHotelByCodeAsync(string hotelCode, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<Hotel>("dbo.sp_RoomSetup_Hotels_GetActiveByCode", new { HotelCode = hotelCode }, cancellationToken);

    public Task<bool> HasFutureRoomAssignmentAsync(Guid roomId, DateOnly fromDate, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_BookingRooms_HasFutureAssignment", new { RoomId = roomId, FromDate = fromDate }, cancellationToken);

    public Task<bool> HasRoomAssignmentHistoryAsync(Guid roomId, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<bool>("dbo.sp_RoomSetup_BookingRooms_HasAssignmentHistory", new { RoomId = roomId }, cancellationToken);

    public async Task<IReadOnlyList<RoomMediaAsset>> ListRoomPhotosAsync(Guid roomId, CancellationToken cancellationToken = default) =>
        (await QueryAsync<RoomMediaAsset>("dbo.sp_RoomSetup_RoomPhotos_List", new { RoomId = roomId }, cancellationToken)).ToList();

    public Task<RoomMediaAsset?> GetRoomPhotoAsync(Guid roomId, Guid photoId, CancellationToken cancellationToken = default) =>
        QuerySingleOrDefaultAsync<RoomMediaAsset>("dbo.sp_RoomSetup_RoomPhotos_Get", new { RoomId = roomId, PhotoId = photoId }, cancellationToken);

    public Task<int> CountRoomPhotosAsync(Guid roomId, CancellationToken cancellationToken = default) =>
        QuerySingleAsync<int>("dbo.sp_RoomSetup_RoomPhotos_Count", new { RoomId = roomId }, cancellationToken);

    public async Task<RoomMediaAsset> CreateRoomPhotoAsync(RoomMediaAsset photo, CancellationToken cancellationToken = default)
    {
        await ExecuteAsync("dbo.sp_RoomSetup_RoomPhotos_Create", ToRoomPhotoParameters(photo), cancellationToken);
        return (await GetRoomPhotoAsync(photo.RoomId, photo.Id, cancellationToken))!;
    }

    public async Task<bool> UpdateRoomPhotoAsync(RoomMediaAsset photo, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_RoomSetup_RoomPhotos_Update", ToRoomPhotoParameters(photo), cancellationToken) > 0;

    public async Task<bool> SoftDeleteRoomPhotoAsync(Guid roomId, Guid photoId, Guid? actorUserId, CancellationToken cancellationToken = default) =>
        await QuerySingleAsync<int>("dbo.sp_RoomSetup_RoomPhotos_Delete", new { RoomId = roomId, PhotoId = photoId, ActorUserId = actorUserId }, cancellationToken) > 0;

    public Task ClearPrimaryRoomPhotosAsync(Guid roomId, Guid exceptPhotoId, CancellationToken cancellationToken = default) =>
        ExecuteAsync("dbo.sp_RoomSetup_RoomPhotos_ClearPrimary", new { RoomId = roomId, ExceptPhotoId = exceptPhotoId }, cancellationToken);

    public async Task<RoomAmenityListResult> ListRoomAmenitiesAsync(RoomAmenityListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = (await QueryAsync<RoomAmenityRow>("dbo.sp_RoomSetup_RoomAmenities_List", new
        {
            command.RoomId,
            command.LanguageCode,
            command.Search,
            command.Sort,
            command.Page,
            PageSize = command.PageSize
        }, cancellationToken)).ToList();

        return new RoomAmenityListResult
        {
            Items = rows.Select(ToRoomAmenity).ToList(),
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0
        };
    }

    public async Task<IReadOnlyList<Amenity>> ListActiveRoomAssignableAmenitiesAsync(IReadOnlyCollection<int> amenityIds, CancellationToken cancellationToken = default) =>
        (await QueryAsync<Amenity>("dbo.sp_RoomSetup_Amenities_ListActiveRoomAssignable", new { AmenityIdsJson = Serialize(amenityIds) }, cancellationToken)).ToList();

    public async Task<IReadOnlyList<Amenity>> ListAmenitiesByIdsAsync(IReadOnlyCollection<int> amenityIds, CancellationToken cancellationToken = default) =>
        (await QueryAsync<Amenity>("dbo.sp_RoomSetup_Amenities_ListByIds", new { AmenityIdsJson = Serialize(amenityIds) }, cancellationToken)).ToList();

    public Task ReplaceRoomAmenitiesAsync(Guid roomId, IReadOnlyList<RoomAmenity> assignments, Guid? actorUserId, CancellationToken cancellationToken = default) =>
        ExecuteAsync("dbo.sp_RoomSetup_RoomAmenities_Replace", new
        {
            RoomId = roomId,
            ActorUserId = actorUserId,
            AssignmentsJson = Serialize(assignments.Select(ToRoomAmenityPayload))
        }, cancellationToken);

    public Task AdjustFutureRoomInventoryAsync(Guid hotelId, Guid roomTypeId, int totalRoomsDelta, DateOnly fromDate, CancellationToken cancellationToken = default) =>
        ExecuteAsync("dbo.sp_RoomSetup_RoomInventory_AdjustFuture", new { HotelId = hotelId, RoomTypeId = roomTypeId, TotalRoomsDelta = totalRoomsDelta, FromDate = fromDate }, cancellationToken);

    private async Task<Room?> GetRoomCoreAsync(Guid? hotelId, Guid roomId, bool includeLookups, CancellationToken cancellationToken)
    {
        if (!includeLookups)
        {
            return await QuerySingleOrDefaultAsync<Room>("dbo.sp_RoomSetup_Rooms_GetRow", new { HotelId = hotelId, RoomId = roomId }, cancellationToken);
        }

        using var connection = _db.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_RoomSetup_Rooms_GetDetails",
            new { HotelId = hotelId, RoomId = roomId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var room = await multi.ReadSingleOrDefaultAsync<Room>();
        if (room is null) return null;

        room.Hotel = await multi.ReadSingleOrDefaultAsync<Hotel>();
        room.Building = await multi.ReadSingleOrDefaultAsync<Building>();
        room.FloorMaster = await multi.ReadSingleOrDefaultAsync<Floor>();
        room.RoomType = await multi.ReadSingleOrDefaultAsync<RoomType>() ?? new RoomType { RoomTypeId = room.RoomTypeId };
        room.BedType = await multi.ReadSingleOrDefaultAsync<BedType>();
        room.RoomViewType = await multi.ReadSingleOrDefaultAsync<RoomViewType>();
        return room;
    }

    private async Task<IEnumerable<T>> QueryAsync<T>(string procedure, object? parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QueryAsync<T>(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private async Task<T> QuerySingleAsync<T>(string procedure, object? parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<T>(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private async Task<T?> QuerySingleOrDefaultAsync<T>(string procedure, object? parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<T>(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private async Task ExecuteAsync(string procedure, object? parameters, CancellationToken cancellationToken)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(procedure, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }

    private static string Serialize(object value) => JsonSerializer.Serialize(value, JsonOptions);

    private static object ToRoomTypeParameters(RoomType roomType) => new
    {
        roomType.RoomTypeId,
        roomType.HotelId,
        roomType.Name,
        roomType.MaxAdults,
        roomType.MaxChildren,
        roomType.BasePrice,
        roomType.IsActive,
        roomType.RoomTypeCode,
        roomType.RoomTypeName,
        roomType.Description,
        roomType.BaseOccupancy,
        roomType.MaxOccupancy,
        roomType.BaseRate,
        roomType.DisplayOrder,
        roomType.Status,
        roomType.CreatedBy,
        roomType.ModifiedBy
    };

    private static object ToRoomParameters(Room room) => new
    {
        room.RoomId,
        room.HotelId,
        room.BuildingId,
        room.FloorId,
        room.Floor,
        room.RoomTypeId,
        room.RoomNumber,
        room.RoomName,
        room.RoomDisplayName,
        room.RoomDescription,
        room.BedTypeId,
        room.RoomViewTypeId,
        room.PhoneExtension,
        room.KeyCardNumber,
        room.DoorLockReference,
        room.AreaSqFt,
        room.AreaSqMtr,
        room.SmokingAllowed,
        room.ExtraBedAllowed,
        room.MaxExtraBeds,
        room.OccupancyStatus,
        room.HousekeepingStatus,
        room.MaintenanceStatus,
        room.OperationalStatus,
        room.IsAvailableForBooking,
        room.IsFeatured,
        room.DisplayOrder,
        room.Remarks,
        room.IsActive,
        room.CreatedBy,
        room.ModifiedBy
    };

    private static object ToRoomPhotoParameters(RoomMediaAsset photo) => new
    {
        PhotoId = photo.Id,
        photo.RoomId,
        photo.HotelId,
        photo.AssetType,
        photo.FileName,
        photo.FileUrl,
        photo.FileStoragePath,
        photo.ContentType,
        photo.FileSizeInBytes,
        photo.AltText,
        photo.DisplayOrder,
        photo.IsPrimary,
        photo.Status,
        photo.CreatedBy,
        photo.CreatedOnUtc,
        photo.ModifiedBy,
        photo.ModifiedOnUtc
    };

    private static object ToRoomImportRowPayload(RoomImportRow row) => new
    {
        row.Id,
        row.BatchId,
        row.RowNumber,
        row.HotelCode,
        row.BuildingCode,
        row.FloorCode,
        row.RoomTypeCode,
        row.RoomNumber,
        row.RoomName,
        row.BedTypeCode,
        row.RoomViewTypeCode,
        row.ValidationStatus,
        row.Message,
        row.CreatedRoomId
    };

    private static object ToRoomAmenityPayload(RoomAmenity item) => new
    {
        item.Id,
        item.RoomId,
        item.AmenityId,
        item.IsAvailable,
        item.IsFree,
        item.ChargeAmount,
        item.Description,
        item.Status,
        item.CreatedBy,
        item.CreatedOnUtc
    };

    private static object ReportParameters(RoomReportQueryCommand command) => new
    {
        command.HotelId,
        command.BuildingId,
        command.FloorId,
        command.RoomTypeId,
        command.FromDate,
        command.ToDate,
        command.OccupancyStatus,
        command.HousekeepingStatus,
        command.MaintenanceStatus,
        command.OperationalStatus,
        command.Search,
        command.Sort
    };

    private static Room ToReportRoom(RoomReportRoomRow row) => new()
    {
        RoomId = row.RoomId,
        HotelId = row.HotelId,
        BuildingId = row.BuildingId,
        FloorId = row.FloorId,
        RoomTypeId = row.RoomTypeId,
        RoomNumber = row.RoomNumber,
        RoomName = row.RoomName,
        OccupancyStatus = row.OccupancyStatus,
        HousekeepingStatus = row.HousekeepingStatus,
        MaintenanceStatus = row.MaintenanceStatus,
        OperationalStatus = row.OperationalStatus,
        IsAvailableForBooking = row.IsAvailableForBooking,
        IsActive = row.IsActive,
        IsDeleted = row.IsDeleted,
        Hotel = new Hotel { HotelId = row.HotelId ?? Guid.Empty, Name = row.HotelName ?? string.Empty },
        Building = row.BuildingId.HasValue ? new Building { Id = row.BuildingId.Value, HotelId = row.HotelId ?? Guid.Empty, BuildingName = row.BuildingName ?? string.Empty } : null,
        FloorMaster = row.FloorId.HasValue ? new Floor { Id = row.FloorId.Value, HotelId = row.HotelId ?? Guid.Empty, BuildingId = row.BuildingId ?? 0, FloorName = row.FloorName ?? string.Empty } : null,
        RoomType = new RoomType { RoomTypeId = row.RoomTypeId, HotelId = row.HotelId ?? Guid.Empty, RoomTypeName = row.RoomTypeName ?? string.Empty, Name = row.RoomTypeName ?? string.Empty }
    };

    private static RoomStatusHistory ToReportHistory(RoomStatusHistoryReportRow row) => new()
    {
        Id = row.Id,
        RoomId = row.RoomId,
        PreviousOccupancyStatus = row.PreviousOccupancyStatus,
        NewOccupancyStatus = row.NewOccupancyStatus,
        PreviousHousekeepingStatus = row.PreviousHousekeepingStatus,
        NewHousekeepingStatus = row.NewHousekeepingStatus,
        PreviousMaintenanceStatus = row.PreviousMaintenanceStatus,
        NewMaintenanceStatus = row.NewMaintenanceStatus,
        PreviousOperationalStatus = row.PreviousOperationalStatus,
        NewOperationalStatus = row.NewOperationalStatus,
        PreviousIsAvailableForBooking = row.PreviousIsAvailableForBooking,
        NewIsAvailableForBooking = row.NewIsAvailableForBooking,
        EffectiveFrom = row.EffectiveFrom,
        EffectiveTo = row.EffectiveTo,
        Reason = row.Reason,
        OverrideAllowed = row.OverrideAllowed,
        CreatedBy = row.CreatedBy,
        CreatedOnUtc = row.CreatedOnUtc,
        CorrelationId = row.CorrelationId,
        Room = ToReportRoom(row)
    };

    private static BookingRoom ToReportBookingRoom(BookingRoomReportRow row) => new()
    {
        BookingRoomId = row.BookingRoomId,
        BookingId = row.BookingId,
        RoomId = row.RoomId,
        PricePerNight = row.PricePerNight,
        Room = ToReportRoom(row),
        Booking = new Booking
        {
            BookingId = row.BookingId,
            HotelId = row.HotelId ?? Guid.Empty,
            UserId = row.UserId,
            CheckInDate = row.CheckInDate,
            CheckOutDate = row.CheckOutDate,
            BookingStatus = row.BookingStatus,
            User = new User
            {
                UserId = row.UserId,
                FirstName = row.FirstName ?? string.Empty,
                LastName = row.LastName
            }
        }
    };

    private static RoomAmenity ToRoomAmenity(RoomAmenityRow row) => new()
    {
        Id = row.Id,
        RoomId = row.RoomId,
        AmenityId = row.AmenityId,
        IsAvailable = row.IsAvailable,
        IsFree = row.IsFree,
        ChargeAmount = row.ChargeAmount,
        Description = row.Description,
        Status = row.Status,
        CreatedBy = row.CreatedBy,
        CreatedOnUtc = row.CreatedOnUtc,
        ModifiedBy = row.ModifiedBy,
        ModifiedOnUtc = row.ModifiedOnUtc,
        IsDeleted = row.IsDeleted,
        Amenity = new Amenity
        {
            AmenityId = row.AmenityId,
            AmenityCode = row.AmenityCode,
            Name = row.Name,
            AmenityCategoryId = row.AmenityCategoryId,
            AmenityLevel = row.AmenityLevel,
            Icon = row.Icon,
            AmenityCategory = row.AmenityCategoryId.HasValue
                ? new AmenityCategory { Id = row.AmenityCategoryId.Value, CategoryName = row.AmenityCategoryName ?? string.Empty }
                : null
        }
    };

    private class RoomStatusHistoryRow : RoomStatusHistory
    {
        public int TotalCount { get; set; }
    }

    private class RoomReportRoomRow
    {
        public Guid RoomId { get; set; }
        public Guid? HotelId { get; set; }
        public long? BuildingId { get; set; }
        public long? FloorId { get; set; }
        public Guid RoomTypeId { get; set; }
        public string RoomNumber { get; set; } = string.Empty;
        public string? RoomName { get; set; }
        public string OccupancyStatus { get; set; } = "Vacant";
        public string HousekeepingStatus { get; set; } = "Clean";
        public string MaintenanceStatus { get; set; } = "None";
        public string OperationalStatus { get; set; } = "Active";
        public bool IsAvailableForBooking { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public string? HotelName { get; set; }
        public string? BuildingName { get; set; }
        public string? FloorName { get; set; }
        public string? RoomTypeName { get; set; }
    }

    private sealed class RoomStatusHistoryReportRow : RoomReportRoomRow
    {
        public Guid Id { get; set; }
        public string? PreviousOccupancyStatus { get; set; }
        public string? NewOccupancyStatus { get; set; }
        public string? PreviousHousekeepingStatus { get; set; }
        public string? NewHousekeepingStatus { get; set; }
        public string? PreviousMaintenanceStatus { get; set; }
        public string? NewMaintenanceStatus { get; set; }
        public string? PreviousOperationalStatus { get; set; }
        public string? NewOperationalStatus { get; set; }
        public bool? PreviousIsAvailableForBooking { get; set; }
        public bool? NewIsAvailableForBooking { get; set; }
        public DateOnly? EffectiveFrom { get; set; }
        public DateOnly? EffectiveTo { get; set; }
        public string? Reason { get; set; }
        public bool OverrideAllowed { get; set; }
        public Guid? CreatedBy { get; set; }
        public DateTime CreatedOnUtc { get; set; }
        public string? CorrelationId { get; set; }
    }

    private sealed class BookingRoomReportRow : RoomReportRoomRow
    {
        public Guid BookingRoomId { get; set; }
        public Guid BookingId { get; set; }
        public Guid UserId { get; set; }
        public DateOnly CheckInDate { get; set; }
        public DateOnly CheckOutDate { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public decimal PricePerNight { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
    }

    private sealed class RoomAmenityRow
    {
        public Guid Id { get; set; }
        public Guid RoomId { get; set; }
        public int AmenityId { get; set; }
        public string AmenityCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int? AmenityCategoryId { get; set; }
        public string? AmenityCategoryName { get; set; }
        public string AmenityLevel { get; set; } = "Both";
        public string? Icon { get; set; }
        public bool IsAvailable { get; set; }
        public bool IsFree { get; set; }
        public decimal? ChargeAmount { get; set; }
        public string? Description { get; set; }
        public string Status { get; set; } = "Active";
        public Guid? CreatedBy { get; set; }
        public DateTime CreatedOnUtc { get; set; }
        public Guid? ModifiedBy { get; set; }
        public DateTime? ModifiedOnUtc { get; set; }
        public bool IsDeleted { get; set; }
        public int TotalCount { get; set; }
    }
}
