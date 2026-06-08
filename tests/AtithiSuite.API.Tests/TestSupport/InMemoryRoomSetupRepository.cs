using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.API.Tests.TestSupport;

public sealed class InMemoryRoomSetupRepository : IRoomSetupRepository
{
    private readonly TestDataStore _store;

    public InMemoryRoomSetupRepository(TestDataStore store) => _store = store;

    public Task<BedTypeListResult> ListBedTypesAsync(BedTypeListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _store.BedTypes
            .Where(row => !row.IsDeleted)
            .Where(row => MatchesStatus(row.Status, command.Status))
            .Where(row => MatchesSearch(command.Search, row.BedTypeCode, row.BedTypeName, row.Description))
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.BedTypeName)
            .ToList();

        return Task.FromResult(new BedTypeListResult
        {
            Items = Page(rows, command.Page, command.PageSize).Select(row => new BedTypeDataRow
            {
                Id = row.Id,
                BedTypeCode = row.BedTypeCode,
                BedTypeName = row.BedTypeName,
                Description = row.Description,
                DisplayOrder = row.DisplayOrder,
                Status = row.Status,
                TotalCount = rows.Count
            }).ToList(),
            TotalCount = rows.Count
        });
    }

    public Task<BedType?> GetBedTypeAsync(long id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.BedTypes.FirstOrDefault(row => row.Id == id && !row.IsDeleted));

    public Task<BedType?> GetBedTypeByCodeAsync(string bedTypeCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.BedTypes.FirstOrDefault(row => !row.IsDeleted && Same(row.BedTypeCode, bedTypeCode)));

    public Task<bool> BedTypeCodeExistsAsync(string bedTypeCode, long? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.BedTypes.Any(row => !row.IsDeleted && Same(row.BedTypeCode, bedTypeCode) && row.Id != excludeId));

    public Task<BedTypeDataRow> CreateBedTypeAsync(BedTypeWriteCommand command, CancellationToken cancellationToken = default)
    {
        var row = new BedType
        {
            Id = NextLong(_store.BedTypes.Select(x => x.Id)),
            BedTypeCode = command.BedTypeCode,
            BedTypeName = command.BedTypeName,
            Description = command.Description,
            DisplayOrder = command.DisplayOrder,
            Status = command.Status,
            CreatedOnUtc = DateTime.UtcNow
        };
        _store.BedTypes.Add(row);
        return Task.FromResult(ToBedTypeDataRow(row, 1));
    }

    public Task<bool> UpdateBedTypeAsync(BedTypeWriteCommand command, CancellationToken cancellationToken = default)
    {
        var row = _store.BedTypes.FirstOrDefault(x => x.Id == command.Id && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.BedTypeCode = command.BedTypeCode;
        row.BedTypeName = command.BedTypeName;
        row.Description = command.Description;
        row.DisplayOrder = command.DisplayOrder;
        row.Status = command.Status;
        row.ModifiedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<bool> SoftDeleteBedTypeAsync(long id, CancellationToken cancellationToken = default)
    {
        var row = _store.BedTypes.FirstOrDefault(x => x.Id == id && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.DeletedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<RoomViewTypeListResult> ListRoomViewTypesAsync(RoomViewTypeListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _store.RoomViewTypes
            .Where(row => !row.IsDeleted)
            .Where(row => MatchesStatus(row.Status, command.Status))
            .Where(row => MatchesSearch(command.Search, row.ViewTypeCode, row.ViewTypeName, row.Description))
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.ViewTypeName)
            .ToList();

        return Task.FromResult(new RoomViewTypeListResult
        {
            Items = Page(rows, command.Page, command.PageSize).Select(row => new RoomViewTypeDataRow
            {
                Id = row.Id,
                ViewTypeCode = row.ViewTypeCode,
                ViewTypeName = row.ViewTypeName,
                Description = row.Description,
                DisplayOrder = row.DisplayOrder,
                Status = row.Status,
                TotalCount = rows.Count
            }).ToList(),
            TotalCount = rows.Count
        });
    }

    public Task<RoomViewType?> GetRoomViewTypeAsync(long id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomViewTypes.FirstOrDefault(row => row.Id == id && !row.IsDeleted));

    public Task<RoomViewType?> GetRoomViewTypeByCodeAsync(string viewTypeCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomViewTypes.FirstOrDefault(row => !row.IsDeleted && Same(row.ViewTypeCode, viewTypeCode)));

    public Task<bool> RoomViewTypeCodeExistsAsync(string viewTypeCode, long? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomViewTypes.Any(row => !row.IsDeleted && Same(row.ViewTypeCode, viewTypeCode) && row.Id != excludeId));

    public Task<RoomViewTypeDataRow> CreateRoomViewTypeAsync(RoomViewTypeWriteCommand command, CancellationToken cancellationToken = default)
    {
        var row = new RoomViewType
        {
            Id = NextLong(_store.RoomViewTypes.Select(x => x.Id)),
            ViewTypeCode = command.ViewTypeCode,
            ViewTypeName = command.ViewTypeName,
            Description = command.Description,
            DisplayOrder = command.DisplayOrder,
            Status = command.Status,
            CreatedOnUtc = DateTime.UtcNow
        };
        _store.RoomViewTypes.Add(row);
        return Task.FromResult(ToRoomViewTypeDataRow(row, 1));
    }

    public Task<bool> UpdateRoomViewTypeAsync(RoomViewTypeWriteCommand command, CancellationToken cancellationToken = default)
    {
        var row = _store.RoomViewTypes.FirstOrDefault(x => x.Id == command.Id && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.ViewTypeCode = command.ViewTypeCode;
        row.ViewTypeName = command.ViewTypeName;
        row.Description = command.Description;
        row.DisplayOrder = command.DisplayOrder;
        row.Status = command.Status;
        row.ModifiedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<bool> SoftDeleteRoomViewTypeAsync(long id, CancellationToken cancellationToken = default)
    {
        var row = _store.RoomViewTypes.FirstOrDefault(x => x.Id == id && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.DeletedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<BuildingListResult> ListBuildingsAsync(BuildingListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _store.Buildings
            .Where(row => !row.IsDeleted)
            .Where(row => !command.HotelId.HasValue || row.HotelId == command.HotelId.Value)
            .Where(row => MatchesStatus(row.Status, command.Status))
            .Where(row => MatchesSearch(command.Search, row.BuildingCode, row.BuildingName, row.Description))
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.BuildingName)
            .ToList();

        return Task.FromResult(new BuildingListResult
        {
            Items = Page(rows, command.Page, command.PageSize).Select(row => ToBuildingDataRow(row, rows.Count)).ToList(),
            TotalCount = rows.Count
        });
    }

    public Task<Building?> GetBuildingAsync(Guid hotelId, long id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Buildings.FirstOrDefault(row => row.HotelId == hotelId && row.Id == id && !row.IsDeleted));

    public Task<Building?> GetBuildingByCodeAsync(Guid hotelId, string buildingCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Buildings.FirstOrDefault(row => row.HotelId == hotelId && !row.IsDeleted && Same(row.BuildingCode, buildingCode)));

    public Task<bool> BuildingExistsAsync(Guid hotelId, long id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Buildings.Any(row => row.HotelId == hotelId && row.Id == id && !row.IsDeleted));

    public Task<bool> BuildingCodeExistsAsync(Guid hotelId, string buildingCode, long? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Buildings.Any(row => row.HotelId == hotelId && !row.IsDeleted && Same(row.BuildingCode, buildingCode) && row.Id != excludeId));

    public Task<BuildingDataRow> CreateBuildingAsync(BuildingWriteCommand command, CancellationToken cancellationToken = default)
    {
        var row = new Building
        {
            Id = NextLong(_store.Buildings.Select(x => x.Id)),
            HotelId = command.HotelId,
            BuildingCode = command.BuildingCode,
            BuildingName = command.BuildingName,
            Description = command.Description,
            DisplayOrder = command.DisplayOrder,
            Status = command.Status,
            CreatedBy = command.ActorUserId,
            CreatedOnUtc = DateTime.UtcNow
        };
        _store.Buildings.Add(row);
        return Task.FromResult(ToBuildingDataRow(row, 1));
    }

    public Task<bool> UpdateBuildingAsync(BuildingWriteCommand command, CancellationToken cancellationToken = default)
    {
        var row = _store.Buildings.FirstOrDefault(x => x.HotelId == command.HotelId && x.Id == command.Id && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.BuildingCode = command.BuildingCode;
        row.BuildingName = command.BuildingName;
        row.Description = command.Description;
        row.DisplayOrder = command.DisplayOrder;
        row.Status = command.Status;
        row.ModifiedBy = command.ActorUserId;
        row.ModifiedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<bool> SoftDeleteBuildingAsync(long id, Guid hotelId, Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        var row = _store.Buildings.FirstOrDefault(x => x.HotelId == hotelId && x.Id == id && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.DeletedBy = actorUserId;
        row.DeletedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<FloorListResult> ListFloorsAsync(FloorListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _store.Floors
            .Where(row => row.HotelId == command.HotelId && !row.IsDeleted)
            .Where(row => MatchesStatus(row.Status, command.Status))
            .Where(row => MatchesSearch(command.Search, row.FloorCode, row.FloorName, row.Description))
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.FloorNumber)
            .ThenBy(row => row.FloorName)
            .ToList();

        return Task.FromResult(new FloorListResult
        {
            Items = Page(rows, command.Page, command.PageSize).Select(row => ToFloorDataRow(row, rows.Count)).ToList(),
            TotalCount = rows.Count
        });
    }

    public Task<Floor?> GetFloorAsync(Guid hotelId, long id, long? buildingId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Floors.FirstOrDefault(row =>
            row.HotelId == hotelId &&
            row.Id == id &&
            !row.IsDeleted &&
            (!buildingId.HasValue || row.BuildingId == buildingId.Value)));

    public Task<Floor?> GetFloorByCodeAsync(Guid hotelId, long buildingId, string floorCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Floors.FirstOrDefault(row =>
            row.HotelId == hotelId &&
            row.BuildingId == buildingId &&
            !row.IsDeleted &&
            Same(row.FloorCode, floorCode)));

    public Task<bool> FloorExistsAsync(Guid hotelId, long id, long? buildingId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Floors.Any(row =>
            row.HotelId == hotelId &&
            row.Id == id &&
            !row.IsDeleted &&
            (!buildingId.HasValue || row.BuildingId == buildingId.Value)));

    public Task<bool> FloorCodeExistsAsync(Guid hotelId, string floorCode, long? excludeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Floors.Any(row => row.HotelId == hotelId && !row.IsDeleted && Same(row.FloorCode, floorCode) && row.Id != excludeId));

    public Task<FloorDataRow> CreateFloorAsync(FloorWriteCommand command, CancellationToken cancellationToken = default)
    {
        var row = new Floor
        {
            Id = NextLong(_store.Floors.Select(x => x.Id)),
            HotelId = command.HotelId,
            BuildingId = command.BuildingId,
            FloorCode = command.FloorCode,
            FloorName = command.FloorName,
            FloorNumber = command.FloorNumber,
            Description = command.Description,
            DisplayOrder = command.DisplayOrder,
            Status = command.Status,
            CreatedBy = command.ActorUserId,
            CreatedOnUtc = DateTime.UtcNow
        };
        _store.Floors.Add(row);
        return Task.FromResult(ToFloorDataRow(row, 1));
    }

    public Task<bool> UpdateFloorAsync(FloorWriteCommand command, CancellationToken cancellationToken = default)
    {
        var row = _store.Floors.FirstOrDefault(x => x.HotelId == command.HotelId && x.Id == command.Id && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.BuildingId = command.BuildingId;
        row.FloorCode = command.FloorCode;
        row.FloorName = command.FloorName;
        row.FloorNumber = command.FloorNumber;
        row.Description = command.Description;
        row.DisplayOrder = command.DisplayOrder;
        row.Status = command.Status;
        row.ModifiedBy = command.ActorUserId;
        row.ModifiedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<bool> SoftDeleteFloorAsync(long id, Guid hotelId, Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        var row = _store.Floors.FirstOrDefault(x => x.HotelId == hotelId && x.Id == id && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.DeletedBy = actorUserId;
        row.DeletedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<RoomTypeMasterListResult> ListRoomTypesAsync(RoomTypeMasterListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _store.RoomTypes
            .Where(row => row.HotelId == command.HotelId && !row.IsDeleted)
            .Where(row => MatchesStatus(row.Status, command.Status))
            .Where(row => MatchesSearch(command.Search, row.RoomTypeCode, row.RoomTypeName, row.Description, row.Name))
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.RoomTypeName)
            .ToList();

        return Task.FromResult(new RoomTypeMasterListResult
        {
            Items = Page(rows, command.Page, command.PageSize).Select(row => ToRoomTypeMasterDataRow(row, rows.Count)).ToList(),
            TotalCount = rows.Count
        });
    }

    public Task<RoomType?> GetRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomTypes.FirstOrDefault(row => row.HotelId == hotelId && row.RoomTypeId == roomTypeId && !row.IsDeleted));

    public Task<RoomType?> GetRoomTypeByCodeAsync(Guid hotelId, string roomTypeCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomTypes.FirstOrDefault(row => row.HotelId == hotelId && !row.IsDeleted && Same(row.RoomTypeCode, roomTypeCode)));

    public Task<bool> RoomTypeExistsAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomTypes.Any(row => row.HotelId == hotelId && row.RoomTypeId == roomTypeId && !row.IsDeleted));

    public Task<bool> RoomTypeCodeExistsAsync(Guid hotelId, string roomTypeCode, Guid? excludeRoomTypeId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomTypes.Any(row =>
            row.HotelId == hotelId &&
            !row.IsDeleted &&
            Same(row.RoomTypeCode, roomTypeCode) &&
            row.RoomTypeId != excludeRoomTypeId));

    public Task<RoomType> CreateRoomTypeAsync(RoomType roomType, CancellationToken cancellationToken = default)
    {
        _store.RoomTypes.Add(roomType);
        HydrateRoomType(roomType);
        return Task.FromResult(roomType);
    }

    public Task<bool> UpdateRoomTypeAsync(RoomType roomType, CancellationToken cancellationToken = default)
    {
        var row = _store.RoomTypes.FirstOrDefault(x => x.HotelId == roomType.HotelId && x.RoomTypeId == roomType.RoomTypeId && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        return Task.FromResult(true);
    }

    public Task<bool> SoftDeleteRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default)
    {
        var row = _store.RoomTypes.FirstOrDefault(x => x.HotelId == hotelId && x.RoomTypeId == roomTypeId && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.IsActive = false;
        row.DeletedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<RoomMasterListResult> ListRoomsAsync(RoomMasterListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = FilterRooms(command.HotelId)
            .Where(row => MatchesSearch(command.Search, row.RoomNumber, row.RoomName, row.RoomDisplayName, row.RoomDescription))
            .Where(row => !command.BuildingId.HasValue || row.BuildingId == command.BuildingId.Value)
            .Where(row => !command.FloorId.HasValue || row.FloorId == command.FloorId.Value)
            .Where(row => !command.RoomTypeId.HasValue || row.RoomTypeId == command.RoomTypeId.Value)
            .Where(row => string.IsNullOrWhiteSpace(command.OccupancyStatus) || Same(row.OccupancyStatus, command.OccupancyStatus))
            .Where(row => string.IsNullOrWhiteSpace(command.HousekeepingStatus) || Same(row.HousekeepingStatus, command.HousekeepingStatus))
            .Where(row => string.IsNullOrWhiteSpace(command.MaintenanceStatus) || Same(row.MaintenanceStatus, command.MaintenanceStatus))
            .Where(row => string.IsNullOrWhiteSpace(command.OperationalStatus) || Same(row.OperationalStatus, command.OperationalStatus))
            .Where(row => !command.IsAvailableForBooking.HasValue || row.IsAvailableForBooking == command.IsAvailableForBooking.Value)
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.RoomNumber)
            .ToList();

        return Task.FromResult(new RoomMasterListResult
        {
            Items = Page(rows, command.Page, command.PageSize).Select(row => ToRoomMasterDataRow(row, rows.Count)).ToList(),
            TotalCount = rows.Count
        });
    }

    public Task<Room?> GetRoomAsync(Guid roomId, bool includeLookups = false, CancellationToken cancellationToken = default)
    {
        var row = _store.Rooms.FirstOrDefault(room => room.RoomId == roomId && !room.IsDeleted);
        if (row is not null && includeLookups) HydrateRoom(row);
        return Task.FromResult(row);
    }

    public Task<Room?> GetRoomAsync(Guid hotelId, Guid roomId, bool includeLookups = false, CancellationToken cancellationToken = default)
    {
        var row = _store.Rooms.FirstOrDefault(room => room.HotelId == hotelId && room.RoomId == roomId && !room.IsDeleted);
        if (row is not null && includeLookups) HydrateRoom(row);
        return Task.FromResult(row);
    }

    public Task<bool> RoomExistsAsync(Guid roomId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Rooms.Any(row => row.RoomId == roomId && !row.IsDeleted));

    public Task<bool> RoomExistsForAccessAsync(Guid roomId, Guid? currentUserId, bool canViewAll, IReadOnlyCollection<Guid>? hotelAccessIds, CancellationToken cancellationToken = default)
    {
        var room = _store.Rooms.FirstOrDefault(row => row.RoomId == roomId && !row.IsDeleted);
        var hotelId = RoomHotelId(room);
        if (!hotelId.HasValue) return Task.FromResult(false);
        if (canViewAll) return Task.FromResult(true);
        var allowed = hotelAccessIds?.Contains(hotelId.Value) == true ||
            _store.Hotels.Any(hotel => hotel.HotelId == hotelId.Value && hotel.OwnerId == currentUserId) ||
            _store.HotelStaffAssignments.Any(assignment =>
                assignment.HotelId == hotelId.Value &&
                assignment.UserId == currentUserId &&
                assignment.CanAccessHotel &&
                Same(assignment.Status, "Active"));
        return Task.FromResult(allowed);
    }

    public Task<bool> RoomNumberExistsAsync(Guid hotelId, string roomNumber, Guid? excludeRoomId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(FilterRooms(hotelId).Any(row => Same(row.RoomNumber, roomNumber) && row.RoomId != excludeRoomId));

    public Task<IReadOnlyList<RoomNumberMatchRow>> ListExistingRoomNumbersAsync(Guid hotelId, IReadOnlyCollection<string> roomNumbers, CancellationToken cancellationToken = default)
    {
        var set = roomNumbers.ToHashSet(StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<RoomNumberMatchRow> rows = FilterRooms(hotelId)
            .Where(room => set.Contains(room.RoomNumber))
            .Select(room => new RoomNumberMatchRow(room.RoomId, room.RoomNumber))
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<Room> CreateRoomAsync(Room room, CancellationToken cancellationToken = default)
    {
        _store.Rooms.Add(room);
        HydrateRoom(room);
        return Task.FromResult(room);
    }

    public Task<bool> UpdateRoomAsync(Room room, CancellationToken cancellationToken = default)
    {
        var row = _store.Rooms.FirstOrDefault(x => x.RoomId == room.RoomId && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        HydrateRoom(row);
        return Task.FromResult(true);
    }

    public Task<bool> SoftDeleteRoomAsync(Guid hotelId, Guid roomId, Guid? actorUserId = null, CancellationToken cancellationToken = default)
    {
        var row = _store.Rooms.FirstOrDefault(x => x.HotelId == hotelId && x.RoomId == roomId && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.IsActive = false;
        row.OperationalStatus = "Inactive";
        row.DeletedBy = actorUserId;
        row.DeletedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task<BulkRoomCreateResult> BulkCreateRoomsAsync(BulkRoomCreateCommand command, CancellationToken cancellationToken = default)
    {
        var resultRows = new List<BulkRoomCreateRow>();
        foreach (var item in command.Rooms)
        {
            if (FilterRooms(command.HotelId).Any(room => Same(room.RoomNumber, item.RoomNumber)))
            {
                resultRows.Add(new BulkRoomCreateRow
                {
                    RoomNumber = item.RoomNumber,
                    ResultCode = "Skipped",
                    ResultMessage = "Room number already exists for this hotel."
                });
                continue;
            }

            var room = new Room
            {
                RoomId = Guid.NewGuid(),
                HotelId = command.HotelId,
                BuildingId = command.BuildingId,
                FloorId = command.FloorId,
                Floor = FloorNumber(command.FloorId),
                RoomTypeId = command.RoomTypeId,
                BedTypeId = command.BedTypeId,
                RoomViewTypeId = command.RoomViewTypeId,
                RoomNumber = item.RoomNumber,
                RoomName = item.RoomName,
                RoomDisplayName = item.RoomDisplayName,
                RoomDescription = command.RoomDescription,
                PhoneExtension = item.PhoneExtension,
                KeyCardNumber = item.KeyCardNumber,
                AreaSqFt = command.AreaSqFt,
                AreaSqMtr = command.AreaSqMtr,
                SmokingAllowed = command.SmokingAllowed,
                ExtraBedAllowed = command.ExtraBedAllowed,
                MaxExtraBeds = command.MaxExtraBeds,
                OccupancyStatus = command.OccupancyStatus,
                HousekeepingStatus = command.HousekeepingStatus,
                MaintenanceStatus = command.MaintenanceStatus,
                OperationalStatus = command.OperationalStatus,
                IsAvailableForBooking = command.IsAvailableForBooking,
                IsFeatured = command.IsFeatured,
                DisplayOrder = item.DisplayOrder,
                Remarks = command.Remarks,
                IsActive = Same(command.OperationalStatus, "Active"),
                CreatedOnUtc = DateTime.UtcNow
            };
            _store.Rooms.Add(room);
            resultRows.Add(new BulkRoomCreateRow
            {
                RoomId = room.RoomId,
                RoomNumber = room.RoomNumber,
                ResultCode = "Created",
                ResultMessage = "Created"
            });
        }

        return Task.FromResult(new BulkRoomCreateResult { Rows = resultRows });
    }

    public Task AddRoomImportBatchAsync(RoomImportBatch batch, CancellationToken cancellationToken = default)
    {
        _store.RoomImportBatches.Add(batch);
        foreach (var row in batch.Rows)
        {
            row.BatchId = batch.Id;
            row.Batch = batch;
            _store.RoomImportRows.Add(row);
        }

        return Task.CompletedTask;
    }

    public Task<RoomImportBatch?> GetRoomImportBatchAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        var batch = _store.RoomImportBatches.FirstOrDefault(row => row.Id == batchId);
        if (batch is not null)
        {
            batch.Rows = _store.RoomImportRows.Where(row => row.BatchId == batchId).OrderBy(row => row.RowNumber).ToList();
        }

        return Task.FromResult(batch);
    }

    public Task UpdateRoomImportBatchCompletionAsync(RoomImportBatch batch, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<RoomStatusUpdateResult> UpdateRoomStatusesAsync(RoomStatusUpdateCommand command, CancellationToken cancellationToken = default)
    {
        var rows = new List<RoomStatusUpdateRow>();
        foreach (var roomId in command.RoomIds)
        {
            var room = _store.Rooms.FirstOrDefault(row => row.HotelId == command.HotelId && row.RoomId == roomId && !row.IsDeleted);
            if (room is null)
            {
                rows.Add(new RoomStatusUpdateRow { RoomId = roomId, ResultCode = "NotFound", ResultMessage = "Room not found." });
                continue;
            }

            var history = CreateHistory(room, command);
            ApplyStatus(room, command.OccupancyStatus, command.HousekeepingStatus, command.MaintenanceStatus, command.OperationalStatus, command.IsAvailableForBooking, command.ActorUserId);
            _store.RoomStatusHistory.Add(history);
            rows.Add(new RoomStatusUpdateRow { RoomId = room.RoomId, RoomNumber = room.RoomNumber, ResultCode = "Updated", ResultMessage = "Updated" });
        }

        return Task.FromResult(new RoomStatusUpdateResult { Rows = rows });
    }

    public Task<IReadOnlyList<RoomStatusInventoryRow>> ListRoomStatusInventorySnapshotsAsync(Guid hotelId, IReadOnlyCollection<Guid> roomIds, CancellationToken cancellationToken = default)
    {
        var ids = roomIds.ToHashSet();
        IReadOnlyList<RoomStatusInventoryRow> rows = FilterRooms(hotelId)
            .Where(room => ids.Contains(room.RoomId))
            .Select(room => new RoomStatusInventoryRow(room.RoomId, room.RoomTypeId, room.OperationalStatus, room.MaintenanceStatus, room.IsAvailableForBooking))
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<bool> UpdateRoomStatusAsync(Room room, RoomStatusHistory history, CancellationToken cancellationToken = default)
    {
        var row = _store.Rooms.FirstOrDefault(x => x.RoomId == room.RoomId && !x.IsDeleted);
        if (row is null) return Task.FromResult(false);
        _store.RoomStatusHistory.Add(history);
        return Task.FromResult(true);
    }

    public Task<RoomStatusHistoryListResult> ListRoomStatusHistoryAsync(Guid roomId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var rows = _store.RoomStatusHistory
            .Where(row => row.RoomId == roomId)
            .OrderByDescending(row => row.CreatedOnUtc)
            .ToList();
        HydrateHistory(rows);
        return Task.FromResult(new RoomStatusHistoryListResult
        {
            Items = Page(rows, page, pageSize).ToList(),
            TotalCount = rows.Count
        });
    }

    public Task<IReadOnlyList<Room>> ListRoomsForReportsAsync(RoomReportQueryCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _store.Rooms
            .Where(room => !room.IsDeleted)
            .Where(room => !command.HotelId.HasValue || room.HotelId == command.HotelId.Value)
            .Where(room => !command.BuildingId.HasValue || room.BuildingId == command.BuildingId.Value)
            .Where(room => !command.FloorId.HasValue || room.FloorId == command.FloorId.Value)
            .Where(room => !command.RoomTypeId.HasValue || room.RoomTypeId == command.RoomTypeId.Value)
            .Where(room => string.IsNullOrWhiteSpace(command.OccupancyStatus) || Same(room.OccupancyStatus, command.OccupancyStatus))
            .Where(room => string.IsNullOrWhiteSpace(command.HousekeepingStatus) || Same(room.HousekeepingStatus, command.HousekeepingStatus))
            .Where(room => string.IsNullOrWhiteSpace(command.MaintenanceStatus) || Same(room.MaintenanceStatus, command.MaintenanceStatus))
            .Where(room => string.IsNullOrWhiteSpace(command.OperationalStatus) || Same(room.OperationalStatus, command.OperationalStatus))
            .Where(room => MatchesSearch(command.Search, room.RoomNumber, room.RoomName, room.RoomDisplayName, room.RoomDescription))
            .OrderBy(room => room.RoomNumber)
            .ToList();
        foreach (var room in rows) HydrateRoom(room);
        return Task.FromResult<IReadOnlyList<Room>>(rows);
    }

    public Task<IReadOnlyList<RoomStatusHistory>> ListRoomStatusHistoryForReportsAsync(RoomReportQueryCommand command, CancellationToken cancellationToken = default)
    {
        var rooms = _store.Rooms
            .Where(room => !room.IsDeleted)
            .Where(room => !command.HotelId.HasValue || room.HotelId == command.HotelId.Value)
            .Select(room => room.RoomId)
            .ToHashSet();
        var rows = _store.RoomStatusHistory
            .Where(history => rooms.Contains(history.RoomId))
            .OrderByDescending(history => history.CreatedOnUtc)
            .ToList();
        HydrateHistory(rows);
        return Task.FromResult<IReadOnlyList<RoomStatusHistory>>(rows);
    }

    public Task<IReadOnlyList<BookingRoom>> ListRoomAssignmentsForReportsAsync(RoomReportQueryCommand command, CancellationToken cancellationToken = default)
    {
        var roomIds = _store.Rooms
            .Where(room => !room.IsDeleted)
            .Where(room => !command.HotelId.HasValue || room.HotelId == command.HotelId.Value)
            .Select(room => room.RoomId)
            .ToHashSet();
        var rows = _store.BookingRooms
            .Where(row => roomIds.Contains(row.RoomId))
            .ToList();
        foreach (var row in rows)
        {
            row.Room = _store.Rooms.First(room => room.RoomId == row.RoomId);
            HydrateRoom(row.Room);
            row.Booking = _store.Bookings.First(booking => booking.BookingId == row.BookingId);
            row.Booking.User = _store.Users.FirstOrDefault(user => user.UserId == row.Booking.UserId) ?? new User
            {
                UserId = row.Booking.UserId
            };
            row.Booking.Hotel = _store.Hotels.FirstOrDefault(hotel => hotel.HotelId == row.Booking.HotelId) ?? new Hotel
            {
                HotelId = row.Booking.HotelId
            };
        }

        return Task.FromResult<IReadOnlyList<BookingRoom>>(rows);
    }

    public Task<Hotel?> GetHotelAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Hotels.FirstOrDefault(row => row.HotelId == hotelId && !row.IsDeleted));

    public Task<Hotel?> GetActiveHotelByCodeAsync(string hotelCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Hotels.FirstOrDefault(row => !row.IsDeleted && row.IsActive && Same(row.HotelCode, hotelCode)));

    public Task<bool> HasFutureRoomAssignmentAsync(Guid roomId, DateOnly fromDate, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.BookingRooms.Any(row =>
            row.RoomId == roomId &&
            _store.Bookings.Any(booking => booking.BookingId == row.BookingId && booking.CheckOutDate >= fromDate)));

    public Task<bool> HasRoomAssignmentHistoryAsync(Guid roomId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.BookingRooms.Any(row => row.RoomId == roomId));

    public Task<IReadOnlyList<RoomMediaAsset>> ListRoomPhotosAsync(Guid roomId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<RoomMediaAsset> rows = _store.RoomMediaAssets
            .Where(row => row.RoomId == roomId && !row.IsDeleted)
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.CreatedOnUtc)
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<RoomMediaAsset?> GetRoomPhotoAsync(Guid roomId, Guid photoId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomMediaAssets.FirstOrDefault(row => row.RoomId == roomId && row.Id == photoId && !row.IsDeleted));

    public Task<int> CountRoomPhotosAsync(Guid roomId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomMediaAssets.Count(row => row.RoomId == roomId && !row.IsDeleted));

    public Task<RoomMediaAsset> CreateRoomPhotoAsync(RoomMediaAsset photo, CancellationToken cancellationToken = default)
    {
        _store.RoomMediaAssets.Add(photo);
        return Task.FromResult(photo);
    }

    public Task<bool> UpdateRoomPhotoAsync(RoomMediaAsset photo, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.RoomMediaAssets.Any(row => row.RoomId == photo.RoomId && row.Id == photo.Id && !row.IsDeleted));

    public Task<bool> SoftDeleteRoomPhotoAsync(Guid roomId, Guid photoId, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var row = _store.RoomMediaAssets.FirstOrDefault(photo => photo.RoomId == roomId && photo.Id == photoId && !photo.IsDeleted);
        if (row is null) return Task.FromResult(false);
        row.IsDeleted = true;
        row.IsPrimary = false;
        row.Status = "Inactive";
        row.ModifiedBy = actorUserId;
        row.ModifiedOnUtc = DateTime.UtcNow;
        return Task.FromResult(true);
    }

    public Task ClearPrimaryRoomPhotosAsync(Guid roomId, Guid exceptPhotoId, CancellationToken cancellationToken = default)
    {
        foreach (var photo in _store.RoomMediaAssets.Where(row => row.RoomId == roomId && row.Id != exceptPhotoId && !row.IsDeleted))
        {
            photo.IsPrimary = false;
        }

        return Task.CompletedTask;
    }

    public Task<RoomAmenityListResult> ListRoomAmenitiesAsync(RoomAmenityListCommand command, CancellationToken cancellationToken = default)
    {
        var rows = _store.RoomAmenities
            .Where(row => row.RoomId == command.RoomId && !row.IsDeleted)
            .Where(row => MatchesRoomAmenitySearch(row, command.Search))
            .OrderBy(row => row.Amenity.DisplayOrder)
            .ThenBy(row => row.Amenity.Name)
            .ToList();
        foreach (var row in rows) HydrateRoomAmenity(row);

        return Task.FromResult(new RoomAmenityListResult
        {
            Items = Page(rows, command.Page, command.PageSize).ToList(),
            TotalCount = rows.Count
        });
    }

    public Task<IReadOnlyList<Amenity>> ListActiveRoomAssignableAmenitiesAsync(IReadOnlyCollection<int> amenityIds, CancellationToken cancellationToken = default)
    {
        var ids = amenityIds.ToHashSet();
        IReadOnlyList<Amenity> rows = _store.Amenities
            .Where(row => ids.Contains(row.AmenityId) && !row.IsDeleted && Same(row.Status, "Active"))
            .ToList();
        HydrateAmenities(rows);
        return Task.FromResult(rows);
    }

    public Task<IReadOnlyList<Amenity>> ListAmenitiesByIdsAsync(IReadOnlyCollection<int> amenityIds, CancellationToken cancellationToken = default)
    {
        var ids = amenityIds.ToHashSet();
        IReadOnlyList<Amenity> rows = _store.Amenities.Where(row => ids.Contains(row.AmenityId) && !row.IsDeleted).ToList();
        HydrateAmenities(rows);
        return Task.FromResult(rows);
    }

    public Task ReplaceRoomAmenitiesAsync(Guid roomId, IReadOnlyList<RoomAmenity> assignments, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        foreach (var row in _store.RoomAmenities.Where(row => row.RoomId == roomId && !row.IsDeleted))
        {
            row.IsDeleted = true;
            row.ModifiedBy = actorUserId;
            row.ModifiedOnUtc = DateTime.UtcNow;
        }

        foreach (var row in assignments)
        {
            HydrateRoomAmenity(row);
            _store.RoomAmenities.Add(row);
        }

        return Task.CompletedTask;
    }

    public Task AdjustFutureRoomInventoryAsync(Guid hotelId, Guid roomTypeId, int totalRoomsDelta, DateOnly fromDate, CancellationToken cancellationToken = default)
    {
        if (totalRoomsDelta == 0)
        {
            return Task.CompletedTask;
        }

        foreach (var row in _store.RoomInventories.Where(row => row.HotelId == hotelId && row.RoomTypeId == roomTypeId && row.InventoryDate >= fromDate))
        {
            row.TotalRooms = Math.Max(row.BookedRooms + row.BlockedRooms, row.TotalRooms + totalRoomsDelta);
            row.ModifiedOnUtc = DateTime.UtcNow;
        }

        if (totalRoomsDelta <= 0)
        {
            return Task.CompletedTask;
        }

        var currentTotalRooms = _store.Rooms.Count(room =>
            RoomHotelId(room) == hotelId &&
            room.RoomTypeId == roomTypeId &&
            !room.IsDeleted &&
            room.IsActive &&
            room.IsAvailableForBooking &&
            string.Equals(room.OperationalStatus, "Active", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(room.MaintenanceStatus, "None", StringComparison.OrdinalIgnoreCase));

        if (currentTotalRooms <= 0)
        {
            return Task.CompletedTask;
        }

        var minimumHorizonEnd = fromDate.AddDays(365);
        var horizonEnd = _store.RoomInventories
            .Where(row => row.HotelId == hotelId && row.InventoryDate >= fromDate)
            .Select(row => row.InventoryDate)
            .DefaultIfEmpty(minimumHorizonEnd)
            .Max();
        if (horizonEnd < minimumHorizonEnd)
        {
            horizonEnd = minimumHorizonEnd;
        }

        for (var date = fromDate; date <= horizonEnd; date = date.AddDays(1))
        {
            if (_store.RoomInventories.Any(row => row.HotelId == hotelId && row.RoomTypeId == roomTypeId && row.InventoryDate == date))
            {
                continue;
            }

            _store.RoomInventories.Add(new RoomInventory
            {
                Id = Guid.NewGuid(),
                HotelId = hotelId,
                RoomTypeId = roomTypeId,
                InventoryDate = date,
                TotalRooms = currentTotalRooms,
                BookedRooms = 0,
                BlockedRooms = 0,
                StopSell = false,
                Status = "Active",
                CreatedOnUtc = DateTime.UtcNow,
                ModifiedOnUtc = DateTime.UtcNow,
                Remarks = "Auto inventory"
            });
        }

        return Task.CompletedTask;
    }

    private IEnumerable<Room> FilterRooms(Guid hotelId) =>
        _store.Rooms.Where(row => RoomHotelId(row) == hotelId && !row.IsDeleted);

    private Guid? RoomHotelId(Room? room)
    {
        if (room is null) return null;
        return room.HotelId ?? _store.RoomTypes.FirstOrDefault(row => row.RoomTypeId == room.RoomTypeId)?.HotelId;
    }

    private void HydrateRoom(Room room)
    {
        room.Hotel = room.HotelId.HasValue ? _store.Hotels.FirstOrDefault(row => row.HotelId == room.HotelId.Value) : null;
        room.Building = room.BuildingId.HasValue ? _store.Buildings.FirstOrDefault(row => row.Id == room.BuildingId.Value) : null;
        room.FloorMaster = room.FloorId.HasValue ? _store.Floors.FirstOrDefault(row => row.Id == room.FloorId.Value) : null;
        room.BedType = room.BedTypeId.HasValue ? _store.BedTypes.FirstOrDefault(row => row.Id == room.BedTypeId.Value) : null;
        room.RoomViewType = room.RoomViewTypeId.HasValue ? _store.RoomViewTypes.FirstOrDefault(row => row.Id == room.RoomViewTypeId.Value) : null;
        room.RoomType = _store.RoomTypes.FirstOrDefault(row => row.RoomTypeId == room.RoomTypeId) ?? new RoomType
        {
            RoomTypeId = room.RoomTypeId,
            RoomTypeName = string.Empty,
            RoomTypeCode = string.Empty
        };
    }

    private void HydrateRoomType(RoomType roomType)
    {
        roomType.Hotel = _store.Hotels.FirstOrDefault(row => row.HotelId == roomType.HotelId) ?? new Hotel
        {
            HotelId = roomType.HotelId,
            Name = string.Empty
        };
    }

    private void HydrateRoomAmenity(RoomAmenity row)
    {
        row.Room = _store.Rooms.FirstOrDefault(room => room.RoomId == row.RoomId) ?? new Room { RoomId = row.RoomId };
        row.Amenity = _store.Amenities.FirstOrDefault(amenity => amenity.AmenityId == row.AmenityId) ?? new Amenity { AmenityId = row.AmenityId };
        HydrateAmenities([row.Amenity]);
    }

    private void HydrateAmenities(IEnumerable<Amenity> rows)
    {
        foreach (var row in rows)
        {
            row.AmenityCategory = row.AmenityCategoryId.HasValue
                ? _store.AmenityCategories.FirstOrDefault(category => category.Id == row.AmenityCategoryId.Value)
                : null;
        }
    }

    private void HydrateHistory(IEnumerable<RoomStatusHistory> rows)
    {
        foreach (var row in rows)
        {
            row.Room = _store.Rooms.FirstOrDefault(room => room.RoomId == row.RoomId) ?? new Room { RoomId = row.RoomId };
            HydrateRoom(row.Room);
        }
    }

    private RoomStatusHistory CreateHistory(Room room, RoomStatusUpdateCommand command) => new()
    {
        Id = Guid.NewGuid(),
        RoomId = room.RoomId,
        PreviousOccupancyStatus = room.OccupancyStatus,
        NewOccupancyStatus = command.OccupancyStatus ?? room.OccupancyStatus,
        PreviousHousekeepingStatus = room.HousekeepingStatus,
        NewHousekeepingStatus = command.HousekeepingStatus ?? room.HousekeepingStatus,
        PreviousMaintenanceStatus = room.MaintenanceStatus,
        NewMaintenanceStatus = command.MaintenanceStatus ?? room.MaintenanceStatus,
        PreviousOperationalStatus = room.OperationalStatus,
        NewOperationalStatus = command.OperationalStatus ?? room.OperationalStatus,
        PreviousIsAvailableForBooking = room.IsAvailableForBooking,
        NewIsAvailableForBooking = command.IsAvailableForBooking ?? room.IsAvailableForBooking,
        EffectiveFrom = DateOnly.FromDateTime(DateTime.UtcNow),
        Reason = command.Reason ?? "Room status updated from Room Setup.",
        OverrideAllowed = command.OverrideAllowed,
        CreatedBy = command.ActorUserId,
        CreatedOnUtc = DateTime.UtcNow
    };

    private static void ApplyStatus(Room room, string? occupancy, string? housekeeping, string? maintenance, string? operational, bool? available, Guid? actorUserId)
    {
        room.OccupancyStatus = occupancy ?? room.OccupancyStatus;
        room.HousekeepingStatus = housekeeping ?? room.HousekeepingStatus;
        room.MaintenanceStatus = maintenance ?? room.MaintenanceStatus;
        room.OperationalStatus = operational ?? room.OperationalStatus;
        room.IsAvailableForBooking = available ?? room.IsAvailableForBooking;
        room.IsActive = Same(room.OperationalStatus, "Active");
        room.ModifiedBy = actorUserId;
        room.ModifiedOnUtc = DateTime.UtcNow;
    }

    private RoomMasterDataRow ToRoomMasterDataRow(Room room, int totalCount)
    {
        HydrateRoom(room);
        return new RoomMasterDataRow
        {
            RoomId = room.RoomId,
            HotelId = room.HotelId ?? Guid.Empty,
            HotelName = room.Hotel?.Name ?? string.Empty,
            BuildingId = room.BuildingId ?? 0,
            BuildingName = room.Building?.BuildingName ?? string.Empty,
            FloorId = room.FloorId ?? 0,
            FloorName = room.FloorMaster?.FloorName ?? string.Empty,
            RoomTypeId = room.RoomTypeId,
            RoomTypeName = room.RoomType.RoomTypeName,
            RoomNumber = room.RoomNumber,
            RoomName = room.RoomName,
            RoomDisplayName = room.RoomDisplayName,
            RoomDescription = room.RoomDescription,
            BedTypeId = room.BedTypeId,
            BedTypeName = room.BedType?.BedTypeName,
            RoomViewTypeId = room.RoomViewTypeId,
            RoomViewTypeName = room.RoomViewType?.ViewTypeName,
            PhoneExtension = room.PhoneExtension,
            KeyCardNumber = room.KeyCardNumber,
            AreaSqFt = room.AreaSqFt,
            AreaSqMtr = room.AreaSqMtr,
            SmokingAllowed = room.SmokingAllowed,
            ExtraBedAllowed = room.ExtraBedAllowed,
            MaxExtraBeds = room.MaxExtraBeds,
            OccupancyStatus = room.OccupancyStatus,
            HousekeepingStatus = room.HousekeepingStatus,
            MaintenanceStatus = room.MaintenanceStatus,
            OperationalStatus = room.OperationalStatus,
            IsAvailableForBooking = room.IsAvailableForBooking,
            IsFeatured = room.IsFeatured,
            DisplayOrder = room.DisplayOrder,
            Remarks = room.Remarks,
            TotalCount = totalCount
        };
    }

    private BuildingDataRow ToBuildingDataRow(Building row, int totalCount)
    {
        var hotel = _store.Hotels.FirstOrDefault(hotel => hotel.HotelId == row.HotelId);
        return new BuildingDataRow
        {
            Id = row.Id,
            HotelId = row.HotelId,
            HotelCode = hotel?.HotelCode ?? string.Empty,
            HotelName = hotel?.Name ?? string.Empty,
            BuildingCode = row.BuildingCode,
            BuildingName = row.BuildingName,
            Description = row.Description,
            DisplayOrder = row.DisplayOrder,
            Status = row.Status,
            TotalCount = totalCount
        };
    }

    private FloorDataRow ToFloorDataRow(Floor row, int totalCount)
    {
        var building = _store.Buildings.FirstOrDefault(building => building.Id == row.BuildingId);
        return new FloorDataRow
        {
            Id = row.Id,
            HotelId = row.HotelId,
            BuildingId = row.BuildingId,
            BuildingName = building?.BuildingName,
            FloorCode = row.FloorCode,
            FloorName = row.FloorName,
            FloorNumber = row.FloorNumber,
            Description = row.Description,
            DisplayOrder = row.DisplayOrder,
            Status = row.Status,
            TotalCount = totalCount
        };
    }

    private static RoomTypeMasterDataRow ToRoomTypeMasterDataRow(RoomType row, int totalCount) => new()
    {
        RoomTypeId = row.RoomTypeId,
        HotelId = row.HotelId,
        RoomTypeCode = row.RoomTypeCode,
        RoomTypeName = string.IsNullOrWhiteSpace(row.RoomTypeName) ? row.Name : row.RoomTypeName,
        Description = row.Description,
        BaseOccupancy = row.BaseOccupancy,
        MaxOccupancy = row.MaxOccupancy,
        MaxAdults = row.MaxAdults,
        MaxChildren = row.MaxChildren,
        BaseRate = row.BaseRate,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status,
        TotalCount = totalCount
    };

    private static BedTypeDataRow ToBedTypeDataRow(BedType row, int totalCount) => new()
    {
        Id = row.Id,
        BedTypeCode = row.BedTypeCode,
        BedTypeName = row.BedTypeName,
        Description = row.Description,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status,
        TotalCount = totalCount
    };

    private static RoomViewTypeDataRow ToRoomViewTypeDataRow(RoomViewType row, int totalCount) => new()
    {
        Id = row.Id,
        ViewTypeCode = row.ViewTypeCode,
        ViewTypeName = row.ViewTypeName,
        Description = row.Description,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status,
        TotalCount = totalCount
    };

    private byte? FloorNumber(long floorId)
    {
        var floorNumber = _store.Floors.FirstOrDefault(row => row.Id == floorId)?.FloorNumber;
        return floorNumber is >= byte.MinValue and <= byte.MaxValue ? (byte)floorNumber.Value : null;
    }

    private static IEnumerable<T> Page<T>(IReadOnlyList<T> rows, int page, int pageSize)
    {
        var currentPage = Math.Max(1, page);
        var size = Math.Clamp(pageSize <= 0 ? 100 : pageSize, 1, 500);
        return rows.Skip((currentPage - 1) * size).Take(size);
    }

    private static long NextLong(IEnumerable<long> values) =>
        values.DefaultIfEmpty(0).Max() + 1;

    private static bool MatchesStatus(string? value, string? expected) =>
        string.IsNullOrWhiteSpace(expected) || Same(value, expected);

    private static bool MatchesSearch(string? search, params string?[] values)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        var term = search.Trim();
        return values.Any(value => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool MatchesRoomAmenitySearch(RoomAmenity row, string? search)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        return row.Amenity.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
            row.Amenity.AmenityCode.Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    private static bool Same(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
