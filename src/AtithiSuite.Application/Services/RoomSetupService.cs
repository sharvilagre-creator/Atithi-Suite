using System.Globalization;
using System.Text;
using AtithiSuite.Application.DTOs.RoomSetup;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AtithiSuite.Application.Services;

public interface IRoomSetupService
{
    Task<bool> IsReadyAsync(CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<BedTypeDto>> GetBedTypesAsync(RoomSetupListQuery query, CancellationToken cancellationToken = default);
    Task<BedTypeDto> CreateBedTypeAsync(UpsertBedTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateBedTypeAsync(long id, UpsertBedTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteBedTypeAsync(long id, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomViewTypeDto>> GetRoomViewTypesAsync(RoomSetupListQuery query, CancellationToken cancellationToken = default);
    Task<RoomViewTypeDto> CreateRoomViewTypeAsync(UpsertRoomViewTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomViewTypeAsync(long id, UpsertRoomViewTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRoomViewTypeAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BuildingSelectorDto>> GetBuildingsAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<BuildingSelectorDto> CreateBuildingAsync(Guid hotelId, UpsertBuildingRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<bool> UpdateBuildingAsync(Guid hotelId, long id, UpsertBuildingRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteBuildingAsync(Guid hotelId, long id, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<FloorDto>> GetFloorsAsync(Guid hotelId, RoomSetupListQuery query, CancellationToken cancellationToken = default);
    Task<FloorDto> CreateFloorAsync(Guid hotelId, UpsertFloorRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateFloorAsync(Guid hotelId, long id, UpsertFloorRequest request, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteFloorAsync(Guid hotelId, long id, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomTypeMasterDto>> GetRoomTypesAsync(Guid hotelId, RoomSetupListQuery query, CancellationToken cancellationToken = default);
    Task<RoomTypeMasterDto> CreateRoomTypeAsync(Guid hotelId, UpsertRoomTypeMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomTypeAsync(Guid hotelId, Guid roomTypeId, UpsertRoomTypeMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomMasterDto>> GetRoomsAsync(Guid hotelId, RoomMasterListQuery query, CancellationToken cancellationToken = default);
    Task<RoomMasterDto?> GetRoomAsync(Guid roomId, CancellationToken cancellationToken = default);
    Task<RoomMasterDto> CreateRoomAsync(UpsertRoomMasterRequest request, CancellationToken cancellationToken = default);
    Task<RoomMasterDto> CreateRoomAsync(Guid hotelId, UpsertRoomMasterRequest request, CancellationToken cancellationToken = default);
    Task<BulkRoomPreviewResultDto> PreviewBulkRoomsAsync(Guid hotelId, BulkRoomCreateRequest request, CancellationToken cancellationToken = default);
    Task<BulkRoomCreateResultDto> BulkCreateRoomsAsync(Guid hotelId, BulkRoomCreateRequest request, CancellationToken cancellationToken = default);
    RoomImportTemplateDto GetRoomImportTemplate();
    Task<RoomImportValidationResultDto> ValidateRoomImportAsync(RoomImportValidateRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<RoomImportCommitResultDto?> CommitRoomImportAsync(Guid batchId, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<RoomStatusChangeResultDto?> UpdateRoomStatusAsync(Guid roomId, RoomStatusChangeRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<RoomStatusHistoryResultDto?> GetRoomStatusHistoryAsync(Guid roomId, RoomStatusHistoryListQuery query, CancellationToken cancellationToken = default);
    Task<RoomAssignmentEligibilityDto?> GetRoomAssignmentEligibilityAsync(Guid roomId, RoomAssignmentEligibilityRequest request, bool overrideAuthorized, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomPhotoDto>?> GetRoomPhotosAsync(Guid roomId, CancellationToken cancellationToken = default);
    Task<RoomPhotoDto?> UploadRoomPhotoAsync(Guid roomId, RoomPhotoUploadRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<RoomPhotoDto?> UpdateRoomPhotoAsync(Guid roomId, Guid photoId, UpdateRoomPhotoRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<bool?> DeleteRoomPhotoAsync(Guid roomId, Guid photoId, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<RoomPhotoDto?> SetPrimaryRoomPhotoAsync(Guid roomId, Guid photoId, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomAmenityMappingDto>?> GetRoomAmenitiesAsync(Guid roomId, RoomSetupListQuery query, CancellationToken cancellationToken = default);
    Task<bool?> UpdateRoomAmenitiesAsync(Guid roomId, UpdateRoomAmenityMappingsRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomReportRowDto>> GetRoomListReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomReportRowDto>> GetRoomStatusReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomReportGroupRowDto>> GetFloorWiseRoomReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomReportGroupRowDto>> GetRoomTypeWiseReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomReportGroupRowDto>> GetHousekeepingStatusReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomReportRowDto>> GetOutOfOrderRoomsReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomReportRowDto>> GetOutOfServiceRoomsReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomMaintenanceHistoryReportRowDto>> GetRoomMaintenanceHistoryReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default);
    Task<RoomSetupPagedResult<RoomAssignmentHistoryReportRowDto>> GetRoomAssignmentHistoryReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default);
    Task<RoomStatusUpdateResultDto> UpdateRoomStatusesAsync(Guid hotelId, RoomStatusUpdateRequest request, Guid? actorUserId, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomAsync(Guid roomId, UpsertRoomMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateRoomAsync(Guid hotelId, Guid roomId, UpsertRoomMasterRequest request, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRoomAsync(Guid roomId, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteRoomAsync(Guid hotelId, Guid roomId, CancellationToken cancellationToken = default);
}

public class RoomSetupService : IRoomSetupService
{
    private static readonly string[] OccupancyStatuses = RoomSetupValidation.OccupancyStatuses;
    private static readonly string[] HousekeepingStatuses = RoomSetupValidation.HousekeepingStatuses;
    private static readonly string[] MaintenanceStatuses = RoomSetupValidation.MaintenanceStatuses;
    private static readonly string[] OperationalStatuses = RoomSetupValidation.OperationalStatuses;
    private static readonly string[] RoomAmenityLevels = ["RoomType", "Both"];
    private static readonly HashSet<string> RoomPhotoContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/webp"
    };
    private static readonly HashSet<string> RoomPhotoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    };
    private const long MaxRoomPhotoBytes = 10 * 1024 * 1024;
    private static readonly string[] RoomImportHeaders =
    [
        "HotelCode",
        "BuildingCode",
        "FloorCode",
        "RoomTypeCode",
        "RoomNumber",
        "RoomName",
        "BedTypeCode",
        "RoomViewTypeCode",
        "PhoneExtension",
        "SmokingAllowed",
        "ExtraBedAllowed",
        "OccupancyStatus",
        "HousekeepingStatus",
        "MaintenanceStatus",
        "OperationalStatus",
        "IsAvailableForBooking",
        "Remarks"
    ];

    private readonly IRoomSetupRepository _roomSetupRepository;
    private readonly IAuditLogService? _auditLogService;
    private readonly IFileAssetService? _fileAssetService;

    public RoomSetupService(IRoomSetupRepository roomSetupRepository, IAuditLogService? auditLogService = null, IFileAssetService? fileAssetService = null)
    {
        _roomSetupRepository = roomSetupRepository;
        _auditLogService = auditLogService;
        _fileAssetService = fileAssetService;
    }

    public Task<bool> IsReadyAsync(CancellationToken cancellationToken = default)
    {
        _ = _roomSetupRepository.Rooms;
        return Task.FromResult(true);
    }

    public async Task<RoomSetupPagedResult<BedTypeDto>> GetBedTypesAsync(RoomSetupListQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.Size, 1, 100);
        var result = await _roomSetupRepository.ListBedTypesAsync(new BedTypeListCommand
        {
            LanguageCode = NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name),
            Search = RoomSetupValidation.TrimToNull(query.Search),
            Status = string.IsNullOrWhiteSpace(query.Status) ? null : RoomSetupValidation.NormalizeStatus(query.Status),
            Sort = RoomSetupValidation.TrimToNull(query.Sort),
            Page = page,
            PageSize = size
        }, cancellationToken);

        return new RoomSetupPagedResult<BedTypeDto>
        {
            Items = result.Items.Select(ToDto).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    public async Task<BedTypeDto> CreateBedTypeAsync(UpsertBedTypeRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.BedTypeCode, "Bed type code is required.");
        ValidateRequired(request.BedTypeName, "Bed type name is required.");

        var code = RoomSetupValidation.NormalizeCode(request.BedTypeCode);
        if (await _roomSetupRepository.BedTypes.AnyAsync(x => !x.IsDeleted && x.BedTypeCode == code, cancellationToken))
        {
            throw RoomSetupConflictException.For("bedTypeCode", $"Bed type code '{code}' already exists.");
        }

        var created = await _roomSetupRepository.CreateBedTypeAsync(new BedTypeWriteCommand
        {
            BedTypeCode = code,
            BedTypeName = request.BedTypeName.Trim(),
            Description = RoomSetupValidation.TrimToNull(request.Description),
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status)
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "BedType", AuditLogWriter.Create, entityId: created.Id, newValue: ToDto(created), cancellationToken: cancellationToken);
        return ToDto(created);
    }

    public async Task<bool> UpdateBedTypeAsync(long id, UpsertBedTypeRequest request, CancellationToken cancellationToken = default)
    {
        var bedType = await _roomSetupRepository.BedTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (bedType is null) return false;

        ValidateRequired(request.BedTypeCode, "Bed type code is required.");
        ValidateRequired(request.BedTypeName, "Bed type name is required.");

        var code = RoomSetupValidation.NormalizeCode(request.BedTypeCode);
        if (await _roomSetupRepository.BedTypes.AnyAsync(x => x.Id != id && !x.IsDeleted && x.BedTypeCode == code, cancellationToken))
        {
            throw RoomSetupConflictException.For("bedTypeCode", $"Bed type code '{code}' already exists.");
        }

        var before = ToDto(bedType);
        var updated = await _roomSetupRepository.UpdateBedTypeAsync(new BedTypeWriteCommand
        {
            Id = id,
            LanguageCode = NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name),
            BedTypeCode = code,
            BedTypeName = request.BedTypeName.Trim(),
            Description = RoomSetupValidation.TrimToNull(request.Description),
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status)
        }, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "BedType", AuditLogWriter.Update, entityId: id, oldValue: before, newValue: new
            {
                Id = id,
                BedTypeCode = code,
                BedTypeName = request.BedTypeName.Trim(),
                request.Description,
                request.DisplayOrder,
                Status = RoomSetupValidation.NormalizeStatus(request.Status)
            }, cancellationToken: cancellationToken);
        }

        return updated;
    }

    public async Task<bool> SoftDeleteBedTypeAsync(long id, CancellationToken cancellationToken = default)
    {
        var before = await _roomSetupRepository.BedTypes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        var deleted = await _roomSetupRepository.SoftDeleteBedTypeAsync(id, cancellationToken);
        if (deleted && before is not null)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "BedType", AuditLogWriter.Delete, entityId: id, oldValue: ToDto(before), cancellationToken: cancellationToken);
        }

        return deleted;
    }

    public async Task<RoomSetupPagedResult<RoomViewTypeDto>> GetRoomViewTypesAsync(RoomSetupListQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.Size, 1, 100);
        var result = await _roomSetupRepository.ListRoomViewTypesAsync(new RoomViewTypeListCommand
        {
            LanguageCode = NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name),
            Search = RoomSetupValidation.TrimToNull(query.Search),
            Status = string.IsNullOrWhiteSpace(query.Status) ? null : RoomSetupValidation.NormalizeStatus(query.Status),
            Sort = RoomSetupValidation.TrimToNull(query.Sort),
            Page = page,
            PageSize = size
        }, cancellationToken);

        return new RoomSetupPagedResult<RoomViewTypeDto>
        {
            Items = result.Items.Select(ToDto).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    public async Task<RoomViewTypeDto> CreateRoomViewTypeAsync(UpsertRoomViewTypeRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.ViewTypeCode, "Room view type code is required.");
        ValidateRequired(request.ViewTypeName, "Room view type name is required.");

        var code = RoomSetupValidation.NormalizeCode(request.ViewTypeCode);
        if (await _roomSetupRepository.RoomViewTypes.AnyAsync(x => !x.IsDeleted && x.ViewTypeCode == code, cancellationToken))
        {
            throw RoomSetupConflictException.For("viewTypeCode", $"Room view type code '{code}' already exists.");
        }

        var created = await _roomSetupRepository.CreateRoomViewTypeAsync(new RoomViewTypeWriteCommand
        {
            ViewTypeCode = code,
            ViewTypeName = request.ViewTypeName.Trim(),
            Description = RoomSetupValidation.TrimToNull(request.Description),
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status)
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "RoomViewType", AuditLogWriter.Create, entityId: created.Id, newValue: ToDto(created), cancellationToken: cancellationToken);
        return ToDto(created);
    }

    public async Task<bool> UpdateRoomViewTypeAsync(long id, UpsertRoomViewTypeRequest request, CancellationToken cancellationToken = default)
    {
        var viewType = await _roomSetupRepository.RoomViewTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (viewType is null) return false;

        ValidateRequired(request.ViewTypeCode, "Room view type code is required.");
        ValidateRequired(request.ViewTypeName, "Room view type name is required.");

        var code = RoomSetupValidation.NormalizeCode(request.ViewTypeCode);
        if (await _roomSetupRepository.RoomViewTypes.AnyAsync(x => x.Id != id && !x.IsDeleted && x.ViewTypeCode == code, cancellationToken))
        {
            throw RoomSetupConflictException.For("viewTypeCode", $"Room view type code '{code}' already exists.");
        }

        var before = ToDto(viewType);
        var updated = await _roomSetupRepository.UpdateRoomViewTypeAsync(new RoomViewTypeWriteCommand
        {
            Id = id,
            LanguageCode = NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name),
            ViewTypeCode = code,
            ViewTypeName = request.ViewTypeName.Trim(),
            Description = RoomSetupValidation.TrimToNull(request.Description),
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status)
        }, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "RoomViewType", AuditLogWriter.Update, entityId: id, oldValue: before, newValue: new
            {
                Id = id,
                ViewTypeCode = code,
                ViewTypeName = request.ViewTypeName.Trim(),
                request.Description,
                request.DisplayOrder,
                Status = RoomSetupValidation.NormalizeStatus(request.Status)
            }, cancellationToken: cancellationToken);
        }

        return updated;
    }

    public async Task<bool> SoftDeleteRoomViewTypeAsync(long id, CancellationToken cancellationToken = default)
    {
        var before = await _roomSetupRepository.RoomViewTypes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        var deleted = await _roomSetupRepository.SoftDeleteRoomViewTypeAsync(id, cancellationToken);
        if (deleted && before is not null)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "RoomViewType", AuditLogWriter.Delete, entityId: id, oldValue: ToDto(before), cancellationToken: cancellationToken);
        }

        return deleted;
    }

    public async Task<IReadOnlyList<BuildingSelectorDto>> GetBuildingsAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        var result = await _roomSetupRepository.ListBuildingsAsync(new BuildingListCommand
        {
            HotelId = hotelId,
            LanguageCode = NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name),
            Page = 1,
            PageSize = 1000
        }, cancellationToken);

        return result.Items.Select(ToDto).ToList();
    }

    public async Task<BuildingSelectorDto> CreateBuildingAsync(
        Guid hotelId,
        UpsertBuildingRequest request,
        Guid? actorUserId,
        CancellationToken cancellationToken = default)
    {
        await ValidateBuildingRequestAsync(hotelId, request, null, cancellationToken);
        var created = await _roomSetupRepository.CreateBuildingAsync(new BuildingWriteCommand
        {
            HotelId = hotelId,
            BuildingCode = RoomSetupValidation.NormalizeCode(request.BuildingCode),
            BuildingName = request.BuildingName.Trim(),
            Description = RoomSetupValidation.TrimToNull(request.Description),
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status),
            ActorUserId = actorUserId
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "Building", AuditLogWriter.Create, actorUserId, hotelId, created.Id, newValue: ToDto(created), cancellationToken: cancellationToken);
        return ToDto(created);
    }

    public async Task<bool> UpdateBuildingAsync(
        Guid hotelId,
        long id,
        UpsertBuildingRequest request,
        Guid? actorUserId,
        CancellationToken cancellationToken = default)
    {
        await ValidateBuildingRequestAsync(hotelId, request, id, cancellationToken);
        var before = await _roomSetupRepository.Buildings.AsNoTracking()
            .Where(x => x.Id == id && x.HotelId == hotelId && !x.IsDeleted)
            .Select(x => new { x.Id, x.HotelId, x.BuildingCode, x.BuildingName, x.Description, x.DisplayOrder, x.Status })
            .FirstOrDefaultAsync(cancellationToken);
        var updated = await _roomSetupRepository.UpdateBuildingAsync(new BuildingWriteCommand
        {
            Id = id,
            HotelId = hotelId,
            LanguageCode = NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name),
            BuildingCode = RoomSetupValidation.NormalizeCode(request.BuildingCode),
            BuildingName = request.BuildingName.Trim(),
            Description = RoomSetupValidation.TrimToNull(request.Description),
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status),
            ActorUserId = actorUserId
        }, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "Building", AuditLogWriter.Update, actorUserId, hotelId, id, oldValue: before, newValue: new
            {
                Id = id,
                HotelId = hotelId,
                BuildingCode = RoomSetupValidation.NormalizeCode(request.BuildingCode),
                BuildingName = request.BuildingName.Trim(),
                Description = RoomSetupValidation.TrimToNull(request.Description),
                request.DisplayOrder,
                Status = RoomSetupValidation.NormalizeStatus(request.Status)
            }, cancellationToken: cancellationToken);
        }

        return updated;
    }

    public async Task<bool> SoftDeleteBuildingAsync(
        Guid hotelId,
        long id,
        Guid? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var before = await _roomSetupRepository.Buildings.AsNoTracking()
            .Where(x => x.Id == id && x.HotelId == hotelId && !x.IsDeleted)
            .Select(x => new { x.Id, x.HotelId, x.BuildingCode, x.BuildingName, x.Description, x.DisplayOrder, x.Status })
            .FirstOrDefaultAsync(cancellationToken);
        var deleted = await _roomSetupRepository.SoftDeleteBuildingAsync(id, hotelId, actorUserId, cancellationToken);
        if (deleted)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "Building", AuditLogWriter.Delete, actorUserId, hotelId, id, oldValue: before, cancellationToken: cancellationToken);
        }

        return deleted;
    }

    public async Task<RoomSetupPagedResult<FloorDto>> GetFloorsAsync(Guid hotelId, RoomSetupListQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.Size, 1, 100);
        var result = await _roomSetupRepository.ListFloorsAsync(new FloorListCommand
        {
            HotelId = hotelId,
            LanguageCode = NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name),
            Search = RoomSetupValidation.TrimToNull(query.Search),
            Status = string.IsNullOrWhiteSpace(query.Status) ? null : RoomSetupValidation.NormalizeStatus(query.Status),
            Sort = RoomSetupValidation.TrimToNull(query.Sort),
            Page = page,
            PageSize = size
        }, cancellationToken);

        return new RoomSetupPagedResult<FloorDto>
        {
            Items = result.Items.Select(ToDto).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    public async Task<FloorDto> CreateFloorAsync(Guid hotelId, UpsertFloorRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateFloorRequestAsync(hotelId, request, null, cancellationToken);
        var created = await _roomSetupRepository.CreateFloorAsync(new FloorWriteCommand
        {
            HotelId = hotelId,
            BuildingId = request.BuildingId,
            FloorCode = RoomSetupValidation.NormalizeCode(request.FloorCode),
            FloorName = request.FloorName.Trim(),
            FloorNumber = request.FloorNumber,
            Description = RoomSetupValidation.TrimToNull(request.Description),
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status)
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "Floor", AuditLogWriter.Create, hotelId: hotelId, entityId: created.Id, newValue: ToDto(created), cancellationToken: cancellationToken);
        return ToDto(created);
    }

    public async Task<bool> UpdateFloorAsync(Guid hotelId, long id, UpsertFloorRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateFloorRequestAsync(hotelId, request, id, cancellationToken);
        var before = await _roomSetupRepository.Floors.AsNoTracking()
            .Where(x => x.Id == id && x.HotelId == hotelId && !x.IsDeleted)
            .Select(x => new { x.Id, x.HotelId, x.BuildingId, x.FloorCode, x.FloorName, x.FloorNumber, x.Description, x.DisplayOrder, x.Status })
            .FirstOrDefaultAsync(cancellationToken);
        var updated = await _roomSetupRepository.UpdateFloorAsync(new FloorWriteCommand
        {
            Id = id,
            HotelId = hotelId,
            BuildingId = request.BuildingId,
            LanguageCode = NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name),
            FloorCode = RoomSetupValidation.NormalizeCode(request.FloorCode),
            FloorName = request.FloorName.Trim(),
            FloorNumber = request.FloorNumber,
            Description = RoomSetupValidation.TrimToNull(request.Description),
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status)
        }, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "Floor", AuditLogWriter.Update, hotelId: hotelId, entityId: id, oldValue: before, newValue: new
            {
                Id = id,
                HotelId = hotelId,
                request.BuildingId,
                FloorCode = RoomSetupValidation.NormalizeCode(request.FloorCode),
                FloorName = request.FloorName.Trim(),
                request.FloorNumber,
                Description = RoomSetupValidation.TrimToNull(request.Description),
                request.DisplayOrder,
                Status = RoomSetupValidation.NormalizeStatus(request.Status)
            }, cancellationToken: cancellationToken);
        }

        return updated;
    }

    public async Task<bool> SoftDeleteFloorAsync(Guid hotelId, long id, CancellationToken cancellationToken = default)
    {
        var before = await _roomSetupRepository.Floors.AsNoTracking()
            .Where(x => x.Id == id && x.HotelId == hotelId && !x.IsDeleted)
            .Select(x => new { x.Id, x.HotelId, x.BuildingId, x.FloorCode, x.FloorName, x.FloorNumber, x.Description, x.DisplayOrder, x.Status })
            .FirstOrDefaultAsync(cancellationToken);
        var deleted = await _roomSetupRepository.SoftDeleteFloorAsync(id, hotelId, null, cancellationToken);
        if (deleted)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "Floor", AuditLogWriter.Delete, hotelId: hotelId, entityId: id, oldValue: before, cancellationToken: cancellationToken);
        }

        return deleted;
    }

    public async Task<RoomSetupPagedResult<RoomTypeMasterDto>> GetRoomTypesAsync(Guid hotelId, RoomSetupListQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.Size, 1, 100);
        var result = await _roomSetupRepository.ListRoomTypesAsync(new RoomTypeMasterListCommand
        {
            HotelId = hotelId,
            LanguageCode = NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name),
            Search = RoomSetupValidation.TrimToNull(query.Search),
            Status = string.IsNullOrWhiteSpace(query.Status) ? null : RoomSetupValidation.NormalizeStatus(query.Status),
            Sort = RoomSetupValidation.TrimToNull(query.Sort),
            Page = page,
            PageSize = size
        }, cancellationToken);

        return new RoomSetupPagedResult<RoomTypeMasterDto>
        {
            Items = result.Items.Select(ToDto).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    public async Task<RoomTypeMasterDto> CreateRoomTypeAsync(Guid hotelId, UpsertRoomTypeMasterRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateRoomTypeRequestAsync(hotelId, request, null, cancellationToken);
        var roomType = new RoomType
        {
            RoomTypeId = Guid.NewGuid(),
            HotelId = hotelId,
            RoomTypeCode = RoomSetupValidation.NormalizeCode(request.RoomTypeCode),
            RoomTypeName = request.RoomTypeName.Trim(),
            Name = request.RoomTypeName.Trim(),
            Description = RoomSetupValidation.TrimToNull(request.Description),
            BaseOccupancy = request.BaseOccupancy,
            MaxOccupancy = request.MaxOccupancy,
            MaxAdults = (byte)request.MaxAdults,
            MaxChildren = (byte)request.MaxChildren,
            BaseRate = request.BaseRate,
            BasePrice = request.BaseRate ?? 0,
            DisplayOrder = request.DisplayOrder,
            Status = RoomSetupValidation.NormalizeStatus(request.Status),
            IsActive = RoomSetupValidation.NormalizeStatus(request.Status) == "Active",
            CreatedOnUtc = DateTime.UtcNow
        };

        _roomSetupRepository.AddRoomType(roomType);
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomType", AuditLogWriter.Create, hotelId: hotelId, entityId: roomType.RoomTypeId, newValue: ToDto(roomType), cancellationToken: cancellationToken);
        return ToDto(roomType);
    }

    public async Task<bool> UpdateRoomTypeAsync(Guid hotelId, Guid roomTypeId, UpsertRoomTypeMasterRequest request, CancellationToken cancellationToken = default)
    {
        var roomType = await _roomSetupRepository.RoomTypes.FirstOrDefaultAsync(x => x.RoomTypeId == roomTypeId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (roomType is null) return false;
        var before = ToDto(roomType);

        await ValidateRoomTypeRequestAsync(hotelId, request, roomTypeId, cancellationToken);
        var status = RoomSetupValidation.NormalizeStatus(request.Status);
        roomType.RoomTypeCode = RoomSetupValidation.NormalizeCode(request.RoomTypeCode);
        roomType.RoomTypeName = request.RoomTypeName.Trim();
        roomType.Name = request.RoomTypeName.Trim();
        roomType.Description = RoomSetupValidation.TrimToNull(request.Description);
        roomType.BaseOccupancy = request.BaseOccupancy;
        roomType.MaxOccupancy = request.MaxOccupancy;
        roomType.MaxAdults = (byte)request.MaxAdults;
        roomType.MaxChildren = (byte)request.MaxChildren;
        roomType.BaseRate = request.BaseRate;
        roomType.BasePrice = request.BaseRate ?? 0;
        roomType.DisplayOrder = request.DisplayOrder;
        roomType.Status = status;
        roomType.IsActive = status == "Active";
        roomType.ModifiedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomType", AuditLogWriter.Update, hotelId: hotelId, entityId: roomTypeId, oldValue: before, newValue: ToDto(roomType), cancellationToken: cancellationToken);
        return true;
    }

    public async Task<bool> SoftDeleteRoomTypeAsync(Guid hotelId, Guid roomTypeId, CancellationToken cancellationToken = default)
    {
        var roomType = await _roomSetupRepository.RoomTypes.FirstOrDefaultAsync(x => x.RoomTypeId == roomTypeId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (roomType is null) return false;
        var before = ToDto(roomType);

        roomType.IsDeleted = true;
        roomType.Status = "Inactive";
        roomType.IsActive = false;
        roomType.DeletedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomType", AuditLogWriter.Delete, hotelId: hotelId, entityId: roomTypeId, oldValue: before, newValue: ToDto(roomType), cancellationToken: cancellationToken);
        return true;
    }

    public async Task<RoomSetupPagedResult<RoomMasterDto>> GetRoomsAsync(Guid hotelId, RoomMasterListQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.Size, 1, 100);

        var occupancyStatus = RoomSetupValidation.TrimToNull(query.OccupancyStatus);
        if (!string.IsNullOrWhiteSpace(query.OccupancyStatus))
        {
            occupancyStatus = RoomSetupValidation.NormalizeRoomStatus(query.OccupancyStatus, OccupancyStatuses, "occupancyStatus");
        }

        var housekeepingStatus = RoomSetupValidation.TrimToNull(query.HousekeepingStatus);
        if (!string.IsNullOrWhiteSpace(query.HousekeepingStatus))
        {
            housekeepingStatus = RoomSetupValidation.NormalizeRoomStatus(query.HousekeepingStatus, HousekeepingStatuses, "housekeepingStatus");
        }

        var maintenanceStatus = RoomSetupValidation.TrimToNull(query.MaintenanceStatus);
        if (!string.IsNullOrWhiteSpace(query.MaintenanceStatus))
        {
            maintenanceStatus = RoomSetupValidation.NormalizeRoomStatus(query.MaintenanceStatus, MaintenanceStatuses, "maintenanceStatus");
        }

        var operationalStatus = RoomSetupValidation.TrimToNull(query.OperationalStatus);
        if (!string.IsNullOrWhiteSpace(query.OperationalStatus))
        {
            operationalStatus = RoomSetupValidation.NormalizeRoomStatus(query.OperationalStatus, OperationalStatuses, "operationalStatus");
        }

        var result = await _roomSetupRepository.ListRoomsAsync(new RoomMasterListCommand
        {
            HotelId = hotelId,
            LanguageCode = NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name),
            Search = RoomSetupValidation.TrimToNull(query.Search),
            BuildingId = query.BuildingId is > 0 ? query.BuildingId : null,
            FloorId = query.FloorId is > 0 ? query.FloorId : null,
            RoomTypeId = query.RoomTypeId is { } roomTypeId && roomTypeId != Guid.Empty ? roomTypeId : null,
            OccupancyStatus = occupancyStatus,
            HousekeepingStatus = housekeepingStatus,
            MaintenanceStatus = maintenanceStatus,
            OperationalStatus = operationalStatus,
            IsAvailableForBooking = query.IsAvailableForBooking,
            Sort = RoomSetupValidation.TrimToNull(query.Sort),
            Page = page,
            PageSize = size
        }, cancellationToken);

        return new RoomSetupPagedResult<RoomMasterDto>
        {
            Items = result.Items.Select(ToDto).ToList(),
            TotalCount = result.TotalCount,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    public async Task<RoomMasterDto?> GetRoomAsync(Guid roomId, CancellationToken cancellationToken = default) =>
        await _roomSetupRepository.Rooms
            .Include(x => x.Hotel)
            .Include(x => x.Building)
            .Include(x => x.FloorMaster)
            .Include(x => x.RoomType)
            .Include(x => x.BedType)
            .Include(x => x.RoomViewType)
            .Where(x => x.RoomId == roomId && !x.IsDeleted)
            .Select(ToRoomDtoExpression())
            .FirstOrDefaultAsync(cancellationToken);

    public Task<RoomMasterDto> CreateRoomAsync(UpsertRoomMasterRequest request, CancellationToken cancellationToken = default)
    {
        var hotelId = RequireRequestHotelId(request);
        return CreateRoomAsync(hotelId, request, cancellationToken);
    }

    public async Task<RoomMasterDto> CreateRoomAsync(Guid hotelId, UpsertRoomMasterRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRouteHotelMatch(hotelId, request.HotelId);
        var context = await ValidateRoomRequestAsync(hotelId, request, null, cancellationToken);
        var statuses = RoomSetupValidation.NormalizeRoomStatuses(request);
        var room = new Room
        {
            RoomId = Guid.NewGuid(),
            HotelId = hotelId,
            BuildingId = request.BuildingId,
            FloorId = request.FloorId,
            Floor = ToLegacyFloorNumber(context.Floor.FloorNumber),
            RoomTypeId = request.RoomTypeId,
            RoomNumber = request.RoomNumber.Trim(),
            RoomName = RoomSetupValidation.TrimToNull(request.RoomName),
            RoomDisplayName = RoomSetupValidation.TrimToNull(request.RoomDisplayName),
            RoomDescription = RoomSetupValidation.TrimToNull(request.RoomDescription),
            BedTypeId = request.BedTypeId,
            RoomViewTypeId = request.RoomViewTypeId,
            PhoneExtension = RoomSetupValidation.TrimToNull(request.PhoneExtension),
            KeyCardNumber = RoomSetupValidation.TrimToNull(request.KeyCardNumber),
            AreaSqFt = request.AreaSqFt,
            AreaSqMtr = request.AreaSqMtr,
            SmokingAllowed = request.SmokingAllowed,
            ExtraBedAllowed = request.ExtraBedAllowed,
            MaxExtraBeds = request.ExtraBedAllowed ? request.MaxExtraBeds : 0,
            OccupancyStatus = statuses.OccupancyStatus,
            HousekeepingStatus = statuses.HousekeepingStatus,
            MaintenanceStatus = statuses.MaintenanceStatus,
            OperationalStatus = statuses.OperationalStatus,
            IsAvailableForBooking = request.IsAvailableForBooking,
            IsFeatured = request.IsFeatured,
            DisplayOrder = request.DisplayOrder,
            Remarks = RoomSetupValidation.TrimToNull(request.Remarks),
            IsActive = statuses.OperationalStatus == "Active",
            CreatedOnUtc = DateTime.UtcNow
        };

        _roomSetupRepository.AddRoom(room);
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        if (CountsForInventory(room))
        {
            await AdjustFutureInventoryAsync(hotelId, room.RoomTypeId, 1, cancellationToken);
        }

        room.Hotel = context.Hotel;
        room.Building = context.Building;
        room.FloorMaster = context.Floor;
        room.RoomType = context.RoomType;
        room.BedType = context.BedType;
        room.RoomViewType = context.RoomViewType;
        await AuditLogWriter.WriteAsync(_auditLogService, "Room", AuditLogWriter.Create, hotelId: hotelId, entityId: room.RoomId, newValue: ToDto(room), cancellationToken: cancellationToken);
        return ToDto(room);
    }

    public async Task<BulkRoomPreviewResultDto> PreviewBulkRoomsAsync(Guid hotelId, BulkRoomCreateRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRouteHotelMatch(hotelId, request.HotelId);
        var plan = await BuildBulkRoomGenerationPlanAsync(hotelId, request, cancellationToken);
        var generatedDuplicates = plan.Rooms
            .GroupBy(x => x.RoomNumber, StringComparer.OrdinalIgnoreCase)
            .Where(x => x.Count() > 1)
            .Select(x => x.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var roomNumbers = plan.Rooms
            .Select(x => x.RoomNumber)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var existingRooms = await _roomSetupRepository.Rooms.AsNoTracking()
            .Where(x => x.HotelId == hotelId && !x.IsDeleted && roomNumbers.Contains(x.RoomNumber))
            .Select(x => new { x.RoomId, x.RoomNumber })
            .ToListAsync(cancellationToken);
        var existingByNumber = existingRooms
            .GroupBy(x => x.RoomNumber, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);

        var rows = plan.Rooms
            .Select((room, index) =>
            {
                if (generatedDuplicates.Contains(room.RoomNumber))
                {
                    return new BulkRoomPreviewRowDto
                    {
                        RowNumber = index + 1,
                        RoomNumber = room.RoomNumber,
                        Status = "DuplicateInRequest",
                        Message = "Room number is duplicated in the generated batch."
                    };
                }

                if (existingByNumber.TryGetValue(room.RoomNumber, out var existing))
                {
                    return new BulkRoomPreviewRowDto
                    {
                        RowNumber = index + 1,
                        RoomNumber = room.RoomNumber,
                        Status = "AlreadyExists",
                        Message = "Room number already exists for this hotel.",
                        RoomId = existing.RoomId
                    };
                }

                return new BulkRoomPreviewRowDto
                {
                    RowNumber = index + 1,
                    RoomNumber = room.RoomNumber,
                    Status = "Valid",
                    Message = "Ready to create."
                };
            })
            .ToList();

        return new BulkRoomPreviewResultDto
        {
            BatchId = Guid.NewGuid(),
            SuccessCount = rows.Count(x => string.Equals(x.Status, "Valid", StringComparison.OrdinalIgnoreCase)),
            FailedCount = rows.Count(x => !string.Equals(x.Status, "Valid", StringComparison.OrdinalIgnoreCase)),
            Rows = rows
        };
    }

    public async Task<BulkRoomCreateResultDto> BulkCreateRoomsAsync(Guid hotelId, BulkRoomCreateRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRouteHotelMatch(hotelId, request.HotelId);
        var plan = await BuildBulkRoomGenerationPlanAsync(hotelId, request, cancellationToken);

        if (plan.Rooms.Select(x => x.RoomNumber).Distinct(StringComparer.OrdinalIgnoreCase).Count() != plan.Rooms.Count)
        {
            throw RoomSetupConflictException.For("roomNumber", "Generated room numbers contain duplicates.");
        }

        var result = await _roomSetupRepository.BulkCreateRoomsAsync(new BulkRoomCreateCommand
        {
            HotelId = hotelId,
            BuildingId = request.BuildingId,
            FloorId = request.FloorId,
            RoomTypeId = request.RoomTypeId,
            BedTypeId = request.BedTypeId,
            RoomViewTypeId = request.RoomViewTypeId,
            RoomDescription = RoomSetupValidation.TrimToNull(request.RoomDescription),
            AreaSqFt = request.AreaSqFt,
            AreaSqMtr = request.AreaSqMtr,
            SmokingAllowed = request.SmokingAllowed,
            ExtraBedAllowed = request.ExtraBedAllowed,
            MaxExtraBeds = request.ExtraBedAllowed ? request.MaxExtraBeds : 0,
            OccupancyStatus = plan.Statuses.OccupancyStatus,
            HousekeepingStatus = plan.Statuses.HousekeepingStatus,
            MaintenanceStatus = plan.Statuses.MaintenanceStatus,
            OperationalStatus = plan.Statuses.OperationalStatus,
            IsAvailableForBooking = request.IsAvailableForBooking,
            IsFeatured = request.IsFeatured,
            Remarks = RoomSetupValidation.TrimToNull(request.Remarks),
            Rooms = plan.Rooms
        }, cancellationToken);

        var created = result.Rows
            .Where(x => string.Equals(x.ResultCode, "Created", StringComparison.OrdinalIgnoreCase) && x.RoomId.HasValue)
            .Select(x => new BulkRoomCreateCreatedDto { RoomId = x.RoomId!.Value, RoomNumber = x.RoomNumber })
            .ToList();

        if (created.Count > 0 && CountsForInventory(plan.Statuses.OperationalStatus, plan.Statuses.MaintenanceStatus, request.IsAvailableForBooking))
        {
            await AdjustFutureInventoryAsync(hotelId, request.RoomTypeId, created.Count, cancellationToken);
        }

        var skipped = result.Rows
            .Where(x => !string.Equals(x.ResultCode, "Created", StringComparison.OrdinalIgnoreCase))
            .Select(x => new BulkRoomCreateSkippedDto { RoomNumber = x.RoomNumber, Reason = x.ResultMessage })
            .ToList();

        var response = new BulkRoomCreateResultDto
        {
            RequestedCount = plan.Rooms.Count,
            CreatedCount = created.Count,
            SkippedCount = skipped.Count,
            CreatedRooms = created,
            SkippedRooms = skipped
        };
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomBulkCreate", AuditLogWriter.Create, hotelId: hotelId, entityId: Guid.NewGuid(), newValue: new
        {
            request.BuildingId,
            request.FloorId,
            request.RoomTypeId,
            response.RequestedCount,
            response.CreatedCount,
            response.SkippedCount
        }, cancellationToken: cancellationToken);

        return response;
    }

    public RoomImportTemplateDto GetRoomImportTemplate()
    {
        var headers = string.Join(",", RoomImportHeaders);
        var sample = "HTL-TEST,MAIN,F1,DLX,201,Deluxe 201,KING,SEA,1201,false,false,Vacant,Clean,None,Active,true,Sample import row";
        return new RoomImportTemplateDto
        {
            Content = string.Join(Environment.NewLine, headers, sample)
        };
    }

    public async Task<RoomImportValidationResultDto> ValidateRoomImportAsync(RoomImportValidateRequest request, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var parsedRows = ParseRoomImportContent(request.Content);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var importRows = new List<RoomImportRow>();
        var resultRows = new List<RoomImportRowResultDto>();
        Guid? batchHotelId = null;

        foreach (var parsedRow in parsedRows)
        {
            var validation = await ValidateParsedImportRowAsync(parsedRow, seen, batchHotelId, cancellationToken);
            if (validation.HotelId.HasValue && !batchHotelId.HasValue)
            {
                batchHotelId = validation.HotelId.Value;
            }

            importRows.Add(new RoomImportRow
            {
                Id = Guid.NewGuid(),
                RowNumber = parsedRow.RowNumber,
                HotelCode = RoomSetupValidation.TrimToNull(parsedRow.HotelCode),
                BuildingCode = RoomSetupValidation.TrimToNull(parsedRow.BuildingCode),
                FloorCode = RoomSetupValidation.TrimToNull(parsedRow.FloorCode),
                RoomTypeCode = RoomSetupValidation.TrimToNull(parsedRow.RoomTypeCode),
                RoomNumber = RoomSetupValidation.TrimToNull(parsedRow.RoomNumber),
                RoomName = RoomSetupValidation.TrimToNull(parsedRow.RoomName),
                BedTypeCode = RoomSetupValidation.TrimToNull(parsedRow.BedTypeCode),
                RoomViewTypeCode = RoomSetupValidation.TrimToNull(parsedRow.RoomViewTypeCode),
                ValidationStatus = validation.Status,
                Message = validation.Message
            });
            resultRows.Add(new RoomImportRowResultDto
            {
                RowNumber = parsedRow.RowNumber,
                RoomNumber = RoomSetupValidation.TrimToNull(parsedRow.RoomNumber),
                Status = validation.Status,
                Message = validation.Message
            });
        }

        if (batchHotelId is null)
        {
            throw RoomSetupValidationException.For("hotelCode", "At least one row must contain a valid hotel code.");
        }

        var failedCount = resultRows.Count(x => !string.Equals(x.Status, "Valid", StringComparison.OrdinalIgnoreCase));
        var batch = new RoomImportBatch
        {
            Id = Guid.NewGuid(),
            HotelId = batchHotelId.Value,
            SourceType = "RoomImport",
            FileName = RoomSetupValidation.TrimToNull(request.FileName),
            Status = "Validated",
            TotalRows = resultRows.Count,
            ValidRows = resultRows.Count - failedCount,
            FailedRows = failedCount,
            CreatedBy = actorUserId,
            CreatedOnUtc = DateTime.UtcNow,
            Rows = importRows
        };

        await _roomSetupRepository.AddRoomImportBatchAsync(batch, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomImport", AuditLogWriter.Create, actorUserId, batch.HotelId, batch.Id, newValue: new
        {
            batch.FileName,
            batch.TotalRows,
            batch.ValidRows,
            batch.FailedRows,
            batch.Status
        }, cancellationToken: cancellationToken);
        return new RoomImportValidationResultDto
        {
            BatchId = batch.Id,
            TotalRows = batch.TotalRows,
            SuccessCount = batch.ValidRows,
            FailedCount = batch.FailedRows,
            Rows = resultRows
        };
    }

    public async Task<RoomImportCommitResultDto?> CommitRoomImportAsync(Guid batchId, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var batch = await _roomSetupRepository.GetRoomImportBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return null;
        }

        var resultRows = new List<RoomImportRowResultDto>();
        foreach (var row in batch.Rows.OrderBy(x => x.RowNumber))
        {
            if (!string.Equals(row.ValidationStatus, "Valid", StringComparison.OrdinalIgnoreCase))
            {
                resultRows.Add(new RoomImportRowResultDto
                {
                    RowNumber = row.RowNumber,
                    RoomNumber = row.RoomNumber,
                    Status = "Failed",
                    Message = row.Message
                });
                continue;
            }

            try
            {
                var references = await ResolveImportReferencesAsync(
                    row.HotelCode,
                    row.BuildingCode,
                    row.FloorCode,
                    row.RoomTypeCode,
                    row.BedTypeCode,
                    row.RoomViewTypeCode,
                    cancellationToken);
                if (references.Hotel.HotelId != batch.HotelId)
                {
                    throw RoomSetupValidationException.For("hotelCode", "All imported rooms must belong to the same hotel.");
                }

                var created = await CreateRoomAsync(batch.HotelId, new UpsertRoomMasterRequest
                {
                    BuildingId = references.Building.Id,
                    FloorId = references.Floor.Id,
                    RoomTypeId = references.RoomType.RoomTypeId,
                    RoomNumber = row.RoomNumber ?? string.Empty,
                    RoomName = RoomSetupValidation.TrimToNull(row.RoomName),
                    BedTypeId = references.BedType?.Id,
                    RoomViewTypeId = references.RoomViewType?.Id,
                    OccupancyStatus = "Vacant",
                    HousekeepingStatus = "Clean",
                    MaintenanceStatus = "None",
                    OperationalStatus = "Active",
                    IsAvailableForBooking = true
                }, cancellationToken);

                row.CreatedRoomId = created.RoomId;
                row.ValidationStatus = "Created";
                row.Message = "Created";
                resultRows.Add(new RoomImportRowResultDto
                {
                    RowNumber = row.RowNumber,
                    RoomNumber = row.RoomNumber,
                    Status = "Created",
                    Message = "Created",
                    RoomId = created.RoomId
                });
            }
            catch (RoomSetupValidationException ex)
            {
                row.ValidationStatus = "Failed";
                row.Message = ex.Message;
                resultRows.Add(new RoomImportRowResultDto
                {
                    RowNumber = row.RowNumber,
                    RoomNumber = row.RoomNumber,
                    Status = "Failed",
                    Message = ex.Message
                });
            }
        }

        batch.CompletedOnUtc = DateTime.UtcNow;
        batch.ValidRows = resultRows.Count(x => string.Equals(x.Status, "Created", StringComparison.OrdinalIgnoreCase));
        batch.FailedRows = resultRows.Count - batch.ValidRows;
        batch.Status = batch.FailedRows == 0 ? "Committed" : "CommittedWithErrors";
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);

        var response = new RoomImportCommitResultDto
        {
            BatchId = batch.Id,
            CreatedCount = batch.ValidRows,
            FailedCount = batch.FailedRows,
            Rows = resultRows
        };
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomImport", AuditLogWriter.Update, actorUserId, batch.HotelId, batch.Id, newValue: new
        {
            batch.Status,
            response.CreatedCount,
            response.FailedCount
        }, cancellationToken: cancellationToken);

        return response;
    }

    public async Task<RoomStatusChangeResultDto?> UpdateRoomStatusAsync(Guid roomId, RoomStatusChangeRequest request, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var room = await _roomSetupRepository.Rooms
            .Include(x => x.RoomType)
            .FirstOrDefaultAsync(x => x.RoomId == roomId && !x.IsDeleted, cancellationToken);
        if (room is null)
        {
            return null;
        }

        if (!room.HotelId.HasValue)
        {
            throw RoomSetupValidationException.For("hotelId", "Room must belong to a hotel.");
        }

        if (request.EffectiveFrom.HasValue &&
            request.EffectiveTo.HasValue &&
            request.EffectiveTo.Value < request.EffectiveFrom.Value)
        {
            throw RoomSetupValidationException.For("effectiveTo", "Effective to must be on or after effective from.");
        }

        var occupancyStatus = RoomSetupValidation.NormalizeOptionalRoomStatus(request.OccupancyStatus, OccupancyStatuses, "occupancyStatus");
        var housekeepingStatus = RoomSetupValidation.NormalizeOptionalRoomStatus(request.HousekeepingStatus, HousekeepingStatuses, "housekeepingStatus");
        var maintenanceStatus = RoomSetupValidation.NormalizeOptionalRoomStatus(request.MaintenanceStatus, MaintenanceStatuses, "maintenanceStatus");
        var operationalStatus = RoomSetupValidation.NormalizeOptionalRoomStatus(request.OperationalStatus, OperationalStatuses, "operationalStatus");

        if (occupancyStatus is null &&
            housekeepingStatus is null &&
            maintenanceStatus is null &&
            operationalStatus is null &&
            !request.IsAvailableForBooking.HasValue)
        {
            throw RoomSetupValidationException.For("status", "Choose at least one status to update.");
        }

        var previousOccupancy = room.OccupancyStatus;
        var previousHousekeeping = room.HousekeepingStatus;
        var previousMaintenance = room.MaintenanceStatus;
        var previousOperational = room.OperationalStatus;
        var previousAvailable = room.IsAvailableForBooking;
        var countedBefore = CountsForInventory(room);

        var nextOccupancy = occupancyStatus ?? room.OccupancyStatus;
        var nextHousekeeping = housekeepingStatus ?? room.HousekeepingStatus;
        var nextMaintenance = maintenanceStatus ?? room.MaintenanceStatus;
        var nextOperational = operationalStatus ?? room.OperationalStatus;
        var nextAvailable = request.IsAvailableForBooking ?? room.IsAvailableForBooking;
        var changed =
            !previousOccupancy.Equals(nextOccupancy, StringComparison.OrdinalIgnoreCase) ||
            !previousHousekeeping.Equals(nextHousekeeping, StringComparison.OrdinalIgnoreCase) ||
            !previousMaintenance.Equals(nextMaintenance, StringComparison.OrdinalIgnoreCase) ||
            !previousOperational.Equals(nextOperational, StringComparison.OrdinalIgnoreCase) ||
            previousAvailable != nextAvailable;

        if (!changed)
        {
            throw RoomSetupValidationException.For("status", "Room already has the requested status.");
        }

        room.OccupancyStatus = nextOccupancy;
        room.HousekeepingStatus = nextHousekeeping;
        room.MaintenanceStatus = nextMaintenance;
        room.OperationalStatus = nextOperational;
        room.IsAvailableForBooking = nextAvailable;
        room.IsActive = string.Equals(nextOperational, "Active", StringComparison.OrdinalIgnoreCase);
        room.ModifiedBy = actorUserId is { } userId && userId != Guid.Empty ? userId : null;
        room.ModifiedOnUtc = DateTime.UtcNow;
        _roomSetupRepository.AddRoomStatusHistory(new RoomStatusHistory
        {
            Id = Guid.NewGuid(),
            RoomId = room.RoomId,
            PreviousOccupancyStatus = previousOccupancy,
            NewOccupancyStatus = nextOccupancy,
            PreviousHousekeepingStatus = previousHousekeeping,
            NewHousekeepingStatus = nextHousekeeping,
            PreviousMaintenanceStatus = previousMaintenance,
            NewMaintenanceStatus = nextMaintenance,
            PreviousOperationalStatus = previousOperational,
            NewOperationalStatus = nextOperational,
            PreviousIsAvailableForBooking = previousAvailable,
            NewIsAvailableForBooking = nextAvailable,
            EffectiveFrom = request.EffectiveFrom ?? DateOnly.FromDateTime(DateTime.UtcNow),
            EffectiveTo = request.EffectiveTo,
            Reason = RoomSetupValidation.TrimToNull(request.Reason) ?? "Room status updated from Room Setup.",
            OverrideAllowed = request.AllowDirtyOverride,
            CreatedBy = actorUserId is { } createdBy && createdBy != Guid.Empty ? createdBy : null,
            CreatedOnUtc = DateTime.UtcNow,
            CorrelationId = Guid.NewGuid().ToString("N")
        });

        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        var countedAfter = CountsForInventory(nextOperational, nextMaintenance, nextAvailable);
        if (countedBefore != countedAfter)
        {
            await AdjustFutureInventoryAsync(room.HotelId.Value, room.RoomTypeId, countedAfter ? 1 : -1, cancellationToken);
        }

        var eligibility = EvaluateAssignmentEligibility(nextOccupancy, nextHousekeeping, nextMaintenance, nextOperational, nextAvailable, request.AllowDirtyOverride, overrideAuthorized: true);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomStatus", AuditLogWriter.StatusChange, actorUserId, room.HotelId, roomId, newValue: new
        {
            room.RoomId,
            room.RoomNumber,
            room.OccupancyStatus,
            room.HousekeepingStatus,
            room.MaintenanceStatus,
            room.OperationalStatus,
            room.IsAvailableForBooking,
            request.Reason
        }, cancellationToken: cancellationToken);

        return ToStatusChangeDto(room, eligibility);
    }

    public async Task<RoomStatusHistoryResultDto?> GetRoomStatusHistoryAsync(Guid roomId, RoomStatusHistoryListQuery query, CancellationToken cancellationToken = default)
    {
        var exists = await _roomSetupRepository.Rooms.AnyAsync(x => x.RoomId == roomId && !x.IsDeleted, cancellationToken);
        if (!exists)
        {
            return null;
        }

        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.Size, 1, 100);
        var historyQuery = _roomSetupRepository.RoomStatusHistories
            .AsNoTracking()
            .Where(x => x.RoomId == roomId)
            .OrderByDescending(x => x.CreatedOnUtc);
        var total = await historyQuery.CountAsync(cancellationToken);
        var items = await historyQuery
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new RoomStatusHistoryEntryDto
            {
                Id = x.Id,
                RoomId = x.RoomId,
                PreviousOccupancyStatus = x.PreviousOccupancyStatus,
                NewOccupancyStatus = x.NewOccupancyStatus,
                PreviousHousekeepingStatus = x.PreviousHousekeepingStatus,
                NewHousekeepingStatus = x.NewHousekeepingStatus,
                PreviousMaintenanceStatus = x.PreviousMaintenanceStatus,
                NewMaintenanceStatus = x.NewMaintenanceStatus,
                PreviousOperationalStatus = x.PreviousOperationalStatus,
                NewOperationalStatus = x.NewOperationalStatus,
                PreviousIsAvailableForBooking = x.PreviousIsAvailableForBooking,
                NewIsAvailableForBooking = x.NewIsAvailableForBooking,
                EffectiveFrom = x.EffectiveFrom,
                EffectiveTo = x.EffectiveTo,
                Reason = x.Reason,
                OverrideAllowed = x.OverrideAllowed,
                CreatedBy = x.CreatedBy,
                CreatedOnUtc = x.CreatedOnUtc
            })
            .ToListAsync(cancellationToken);

        return new RoomStatusHistoryResultDto
        {
            RoomId = roomId,
            Items = items,
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    public async Task<RoomAssignmentEligibilityDto?> GetRoomAssignmentEligibilityAsync(Guid roomId, RoomAssignmentEligibilityRequest request, bool overrideAuthorized, CancellationToken cancellationToken = default)
    {
        var room = await _roomSetupRepository.Rooms.AsNoTracking()
            .FirstOrDefaultAsync(x => x.RoomId == roomId && !x.IsDeleted, cancellationToken);
        return room is null
            ? null
            : EvaluateAssignmentEligibility(
                room.OccupancyStatus,
                room.HousekeepingStatus,
                room.MaintenanceStatus,
                room.OperationalStatus,
                room.IsAvailableForBooking,
                request.AllowDirtyOverride,
                overrideAuthorized);
    }

    public async Task<IReadOnlyList<RoomPhotoDto>?> GetRoomPhotosAsync(Guid roomId, CancellationToken cancellationToken = default)
    {
        var exists = await _roomSetupRepository.Rooms.AnyAsync(x => x.RoomId == roomId && !x.IsDeleted, cancellationToken);
        if (!exists)
        {
            return null;
        }

        var photos = await _roomSetupRepository.RoomMediaAssets.AsNoTracking()
            .Where(x => x.RoomId == roomId && !x.IsDeleted && x.AssetType == "Photo")
            .OrderByDescending(x => x.IsPrimary)
            .ThenBy(x => x.DisplayOrder)
            .ThenBy(x => x.CreatedOnUtc)
            .ToListAsync(cancellationToken);

        return photos.Select(ToDto).ToList();
    }

    public async Task<RoomPhotoDto?> UploadRoomPhotoAsync(Guid roomId, RoomPhotoUploadRequest request, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var room = await _roomSetupRepository.Rooms
            .FirstOrDefaultAsync(x => x.RoomId == roomId && !x.IsDeleted, cancellationToken);
        if (room is null)
        {
            return null;
        }

        if (!room.HotelId.HasValue)
        {
            throw RoomSetupValidationException.For("hotelId", "Room must belong to a hotel.");
        }

        ValidateRoomPhotoUpload(request);
        var now = DateTime.UtcNow;
        var activePhotoCount = await _roomSetupRepository.RoomMediaAssets
            .CountAsync(x => x.RoomId == roomId && !x.IsDeleted && x.AssetType == "Photo", cancellationToken);
        var displayOrder = request.DisplayOrder is > 0 ? request.DisplayOrder.Value : activePhotoCount + 1;
        var status = RoomSetupValidation.NormalizeStatus(request.Status);
        var photoId = Guid.NewGuid();
        var extension = NormalizePhotoExtension(Path.GetExtension(request.FileName), request.ContentType);
        var storedFileName = $"{photoId:N}{extension}";
        var storageRoot = GetRoomPhotoStorageRoot(request.StorageRootPath, roomId);
        Directory.CreateDirectory(storageRoot);
        var fullPath = Path.Combine(storageRoot, storedFileName);

        try
        {
            await using (var fileStream = File.Create(fullPath))
            {
                await request.Content.CopyToAsync(fileStream, cancellationToken);
            }

            var photo = new RoomMediaAsset
            {
                Id = photoId,
                RoomId = room.RoomId,
                HotelId = room.HotelId.Value,
                AssetType = "Photo",
                FileName = Path.GetFileName(request.FileName),
                FileUrl = BuildRoomPhotoPublicUrl(request.PublicBasePath, roomId, storedFileName),
                FileStoragePath = fullPath,
                ContentType = request.ContentType,
                FileSizeInBytes = request.FileSizeInBytes,
                AltText = RoomSetupValidation.TrimToNull(request.AltText),
                DisplayOrder = displayOrder,
                IsPrimary = activePhotoCount == 0 && string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase),
                Status = status,
                CreatedBy = NormalizeActor(actorUserId),
                CreatedOnUtc = now,
                IsDeleted = false
            };

            if (photo.IsPrimary)
            {
                await ClearPrimaryRoomPhotosAsync(roomId, exceptPhotoId: photo.Id, cancellationToken);
            }

            _roomSetupRepository.AddRoomMediaAsset(photo);
            await _roomSetupRepository.SaveChangesAsync(cancellationToken);
            await AuditLogWriter.WriteAsync(_auditLogService, "RoomPhoto", AuditLogWriter.Create, actorUserId, room.HotelId, photo.Id, newValue: ToDto(photo), cancellationToken: cancellationToken);
            return ToDto(photo);
        }
        catch
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            throw;
        }
    }

    public async Task<RoomPhotoDto?> UpdateRoomPhotoAsync(Guid roomId, Guid photoId, UpdateRoomPhotoRequest request, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var photo = await _roomSetupRepository.RoomMediaAssets
            .FirstOrDefaultAsync(x => x.Id == photoId && x.RoomId == roomId && !x.IsDeleted && x.AssetType == "Photo", cancellationToken);
        if (photo is null)
        {
            return null;
        }

        var before = ToDto(photo);
        if (request.DisplayOrder is < 0)
        {
            throw RoomSetupValidationException.For("displayOrder", "Display order cannot be negative.");
        }

        if (request.DisplayOrder.HasValue)
        {
            photo.DisplayOrder = request.DisplayOrder.Value;
        }

        if (request.AltText is not null)
        {
            photo.AltText = RoomSetupValidation.TrimToNull(request.AltText);
        }

        if (request.Status is not null)
        {
            photo.Status = RoomSetupValidation.NormalizeStatus(request.Status);
            if (!string.Equals(photo.Status, "Active", StringComparison.OrdinalIgnoreCase))
            {
                photo.IsPrimary = false;
            }
        }

        if (request.IsPrimary == true)
        {
            if (!string.Equals(photo.Status, "Active", StringComparison.OrdinalIgnoreCase))
            {
                throw RoomSetupValidationException.For("isPrimary", "Only active photos can be primary.");
            }

            await ClearPrimaryRoomPhotosAsync(roomId, exceptPhotoId: photo.Id, cancellationToken);
            photo.IsPrimary = true;
        }
        else if (request.IsPrimary == false)
        {
            photo.IsPrimary = false;
        }

        photo.ModifiedBy = NormalizeActor(actorUserId);
        photo.ModifiedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomPhoto", AuditLogWriter.Update, actorUserId, photo.HotelId, photo.Id, oldValue: before, newValue: ToDto(photo), cancellationToken: cancellationToken);
        return ToDto(photo);
    }

    public async Task<bool?> DeleteRoomPhotoAsync(Guid roomId, Guid photoId, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var roomExists = await _roomSetupRepository.Rooms.AnyAsync(x => x.RoomId == roomId && !x.IsDeleted, cancellationToken);
        if (!roomExists)
        {
            return null;
        }

        var photo = await _roomSetupRepository.RoomMediaAssets
            .FirstOrDefaultAsync(x => x.Id == photoId && x.RoomId == roomId && !x.IsDeleted && x.AssetType == "Photo", cancellationToken);
        if (photo is null)
        {
            return false;
        }

        var before = ToDto(photo);
        photo.IsDeleted = true;
        photo.Status = "Inactive";
        photo.IsPrimary = false;
        photo.ModifiedBy = NormalizeActor(actorUserId);
        photo.ModifiedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomPhoto", AuditLogWriter.Delete, actorUserId, photo.HotelId, photo.Id, oldValue: before, newValue: ToDto(photo), cancellationToken: cancellationToken);
        return true;
    }

    public async Task<RoomPhotoDto?> SetPrimaryRoomPhotoAsync(Guid roomId, Guid photoId, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var photo = await _roomSetupRepository.RoomMediaAssets
            .FirstOrDefaultAsync(x => x.Id == photoId && x.RoomId == roomId && !x.IsDeleted && x.AssetType == "Photo", cancellationToken);
        if (photo is null)
        {
            return null;
        }

        if (!string.Equals(photo.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            throw RoomSetupValidationException.For("photoId", "Only active photos can be primary.");
        }

        await ClearPrimaryRoomPhotosAsync(roomId, exceptPhotoId: photo.Id, cancellationToken);
        photo.IsPrimary = true;
        photo.ModifiedBy = NormalizeActor(actorUserId);
        photo.ModifiedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomPhoto", AuditLogWriter.StatusChange, actorUserId, photo.HotelId, photo.Id, newValue: ToDto(photo), cancellationToken: cancellationToken);
        return ToDto(photo);
    }

    public async Task<RoomSetupPagedResult<RoomAmenityMappingDto>?> GetRoomAmenitiesAsync(Guid roomId, RoomSetupListQuery query, CancellationToken cancellationToken = default)
    {
        var exists = await _roomSetupRepository.Rooms.AnyAsync(x => x.RoomId == roomId && !x.IsDeleted, cancellationToken);
        if (!exists)
        {
            return null;
        }

        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.Size, 1, 100);
        var search = RoomSetupValidation.TrimToNull(query.Search);
        var amenitiesQuery = _roomSetupRepository.RoomAmenities.AsNoTracking()
            .Include(x => x.Amenity)
            .ThenInclude(x => x.AmenityCategory)
            .Where(x => x.RoomId == roomId && !x.IsDeleted && !x.Amenity.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            amenitiesQuery = amenitiesQuery.Where(x =>
                x.Amenity.AmenityCode.ToLower().Contains(normalized) ||
                x.Amenity.Name.ToLower().Contains(normalized) ||
                (x.Description != null && x.Description.ToLower().Contains(normalized)) ||
                x.Status.ToLower().Contains(normalized) ||
                (x.Amenity.AmenityCategory != null && x.Amenity.AmenityCategory.CategoryName.ToLower().Contains(normalized)));
        }

        amenitiesQuery = ApplyRoomAmenitySort(amenitiesQuery, query.Sort);
        var total = await amenitiesQuery.CountAsync(cancellationToken);
        var rows = await amenitiesQuery
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);

        return new RoomSetupPagedResult<RoomAmenityMappingDto>
        {
            Items = rows.Select(ToDto).ToList(),
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    public async Task<bool?> UpdateRoomAmenitiesAsync(Guid roomId, UpdateRoomAmenityMappingsRequest request, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        var room = await _roomSetupRepository.Rooms.FirstOrDefaultAsync(x => x.RoomId == roomId && !x.IsDeleted, cancellationToken);
        if (room is null)
        {
            return null;
        }

        var assignments = NormalizeRoomAmenityAssignments(request);
        await ValidateRoomAmenityAssignmentsAsync(assignments, cancellationToken);
        var amenityIds = assignments.Select(a => a.AmenityId).ToArray();
        var amenityMap = await _roomSetupRepository.Amenities
            .Where(x => amenityIds.Contains(x.AmenityId))
            .ToDictionaryAsync(x => x.AmenityId, cancellationToken);
        var now = DateTime.UtcNow;
        var actor = NormalizeActor(actorUserId);
        var existing = await _roomSetupRepository.RoomAmenities
            .Where(x => x.RoomId == roomId && !x.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var item in existing)
        {
            item.IsDeleted = true;
            item.Status = "Inactive";
            item.ModifiedBy = actor;
            item.ModifiedOnUtc = now;
        }

        foreach (var item in assignments)
        {
            _roomSetupRepository.AddRoomAmenity(new RoomAmenity
            {
                Id = Guid.NewGuid(),
                RoomId = roomId,
                AmenityId = item.AmenityId,
                IsAvailable = item.IsAvailable,
                IsFree = item.IsFree,
                ChargeAmount = item.IsFree ? null : item.ChargeAmount ?? amenityMap[item.AmenityId].DefaultChargeAmount,
                Description = RoomSetupValidation.TrimToNull(item.Description),
                Status = RoomSetupValidation.NormalizeStatus(item.Status),
                CreatedBy = actor,
                CreatedOnUtc = now,
                IsDeleted = false
            });
        }

        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomAmenity", AuditLogWriter.Update, actorUserId, room.HotelId, roomId, newValue: new
        {
            RoomId = roomId,
            AmenityIds = assignments.Select(x => x.AmenityId).ToArray()
        }, cancellationToken: cancellationToken);
        return true;
    }

    public async Task<RoomSetupPagedResult<RoomReportRowDto>> GetRoomListReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default)
    {
        var command = BuildRoomReportCommand(query);
        var rooms = await _roomSetupRepository.ListRoomsForReportsAsync(command, cancellationToken);
        return PageReport(rooms.Select(ToReportRow), query);
    }

    public async Task<RoomSetupPagedResult<RoomReportRowDto>> GetRoomStatusReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default)
    {
        var command = BuildRoomReportCommand(query);
        var rooms = await _roomSetupRepository.ListRoomsForReportsAsync(command, cancellationToken);
        return PageReport(rooms.Select(ToReportRow), query);
    }

    public async Task<RoomSetupPagedResult<RoomReportGroupRowDto>> GetFloorWiseRoomReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default)
    {
        var command = BuildRoomReportCommand(query);
        var rooms = await _roomSetupRepository.ListRoomsForReportsAsync(command, cancellationToken);
        var rows = rooms
            .GroupBy(room => new
            {
                Id = room.FloorId ?? 0,
                Name = room.FloorMaster?.FloorName ?? "Unassigned Floor"
            })
            .OrderBy(group => group.Key.Name)
            .Select(group => ToGroupReportRow(group.Key.Id.ToString(CultureInfo.InvariantCulture), group.Key.Name, group));

        return PageReport(rows, query);
    }

    public async Task<RoomSetupPagedResult<RoomReportGroupRowDto>> GetRoomTypeWiseReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default)
    {
        var command = BuildRoomReportCommand(query);
        var rooms = await _roomSetupRepository.ListRoomsForReportsAsync(command, cancellationToken);
        var rows = rooms
            .GroupBy(room => new
            {
                Id = room.RoomTypeId,
                Name = RoomTypeLabel(room.RoomType)
            })
            .OrderBy(group => group.Key.Name)
            .Select(group => ToGroupReportRow(group.Key.Id.ToString("D"), group.Key.Name, group));

        return PageReport(rows, query);
    }

    public async Task<RoomSetupPagedResult<RoomReportGroupRowDto>> GetHousekeepingStatusReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default)
    {
        var command = BuildRoomReportCommand(query);
        var rooms = await _roomSetupRepository.ListRoomsForReportsAsync(command, cancellationToken);
        var rows = rooms
            .GroupBy(room => string.IsNullOrWhiteSpace(room.HousekeepingStatus) ? "Unknown" : room.HousekeepingStatus)
            .OrderBy(group => group.Key)
            .Select(group => ToGroupReportRow(group.Key, group.Key, group));

        return PageReport(rows, query);
    }

    public async Task<RoomSetupPagedResult<RoomReportRowDto>> GetOutOfOrderRoomsReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default)
    {
        var command = BuildRoomReportCommand(query, maintenanceStatusOverride: "OutOfOrder");
        var rooms = await _roomSetupRepository.ListRoomsForReportsAsync(command, cancellationToken);
        return PageReport(rooms.Select(ToReportRow), query);
    }

    public async Task<RoomSetupPagedResult<RoomReportRowDto>> GetOutOfServiceRoomsReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default)
    {
        var command = BuildRoomReportCommand(query, maintenanceStatusOverride: "OutOfService");
        var rooms = await _roomSetupRepository.ListRoomsForReportsAsync(command, cancellationToken);
        return PageReport(rooms.Select(ToReportRow), query);
    }

    public async Task<RoomSetupPagedResult<RoomMaintenanceHistoryReportRowDto>> GetRoomMaintenanceHistoryReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default)
    {
        var command = BuildRoomReportCommand(query);
        var history = await _roomSetupRepository.ListRoomStatusHistoryForReportsAsync(command, cancellationToken);
        var rows = history
            .Where(item => !string.Equals(item.PreviousMaintenanceStatus, item.NewMaintenanceStatus, StringComparison.OrdinalIgnoreCase))
            .Where(item => string.IsNullOrWhiteSpace(command.MaintenanceStatus) ||
                string.Equals(item.PreviousMaintenanceStatus, command.MaintenanceStatus, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(item.NewMaintenanceStatus, command.MaintenanceStatus, StringComparison.OrdinalIgnoreCase))
            .Where(item => MatchesReportSearch(item.Room, command.Search))
            .Select(ToMaintenanceHistoryReportRow);

        return PageReport(rows, query);
    }

    public async Task<RoomSetupPagedResult<RoomAssignmentHistoryReportRowDto>> GetRoomAssignmentHistoryReportAsync(RoomReportQuery query, CancellationToken cancellationToken = default)
    {
        var command = BuildRoomReportCommand(query);
        var assignments = await _roomSetupRepository.ListRoomAssignmentsForReportsAsync(command, cancellationToken);
        return PageReport(assignments.Select(ToAssignmentHistoryReportRow), query);
    }

    public async Task<RoomStatusUpdateResultDto> UpdateRoomStatusesAsync(Guid hotelId, RoomStatusUpdateRequest request, Guid? actorUserId, CancellationToken cancellationToken = default)
    {
        ValidateRouteHotelMatch(hotelId, request.HotelId);

        var roomIds = request.RoomIds
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (roomIds.Count == 0)
        {
            throw RoomSetupValidationException.For("roomIds", "Select at least one room.");
        }

        if (roomIds.Count > 500)
        {
            throw RoomSetupValidationException.For("roomIds", "Update 500 rooms or fewer at a time.");
        }

        var occupancyStatus = RoomSetupValidation.NormalizeOptionalRoomStatus(request.OccupancyStatus, OccupancyStatuses, "occupancyStatus");
        var housekeepingStatus = RoomSetupValidation.NormalizeOptionalRoomStatus(request.HousekeepingStatus, HousekeepingStatuses, "housekeepingStatus");
        var maintenanceStatus = RoomSetupValidation.NormalizeOptionalRoomStatus(request.MaintenanceStatus, MaintenanceStatuses, "maintenanceStatus");
        var operationalStatus = RoomSetupValidation.NormalizeOptionalRoomStatus(request.OperationalStatus, OperationalStatuses, "operationalStatus");

        if (occupancyStatus is null &&
            housekeepingStatus is null &&
            maintenanceStatus is null &&
            operationalStatus is null &&
            !request.IsAvailableForBooking.HasValue)
        {
            throw RoomSetupValidationException.For("status", "Choose at least one status to update.");
        }

        var beforeRooms = await _roomSetupRepository.Rooms.AsNoTracking()
            .Where(x => x.HotelId == hotelId && !x.IsDeleted && roomIds.Contains(x.RoomId))
            .Select(x => new RoomStatusInventorySnapshot(
                x.RoomId,
                x.RoomTypeId,
                x.OperationalStatus,
                x.MaintenanceStatus,
                x.IsAvailableForBooking))
            .ToListAsync(cancellationToken);
        var beforeByRoomId = beforeRooms.ToDictionary(x => x.RoomId);

        var result = await _roomSetupRepository.UpdateRoomStatusesAsync(new RoomStatusUpdateCommand
        {
            HotelId = hotelId,
            RoomIds = roomIds,
            OccupancyStatus = occupancyStatus,
            HousekeepingStatus = housekeepingStatus,
            MaintenanceStatus = maintenanceStatus,
            OperationalStatus = operationalStatus,
            IsAvailableForBooking = request.IsAvailableForBooking,
            Reason = RoomSetupValidation.TrimToNull(request.Reason),
            OverrideAllowed = request.OverrideAllowed,
            ActorUserId = actorUserId is { } userId && userId != Guid.Empty ? userId : null
        }, cancellationToken);

        var updated = result.Rows
            .Where(x => string.Equals(x.ResultCode, "Updated", StringComparison.OrdinalIgnoreCase) && x.RoomId.HasValue)
            .Select(x => new RoomStatusUpdateUpdatedDto { RoomId = x.RoomId!.Value, RoomNumber = x.RoomNumber })
            .ToList();

        var inventoryDeltas = updated
            .Select(x => beforeByRoomId.TryGetValue(x.RoomId, out var before) ? before : null)
            .Where(x => x is not null)
            .Select(x =>
            {
                var before = x!;
                var countedBefore = CountsForInventory(before.OperationalStatus, before.MaintenanceStatus, before.IsAvailableForBooking);
                var countedAfter = CountsForInventory(
                    operationalStatus ?? before.OperationalStatus,
                    maintenanceStatus ?? before.MaintenanceStatus,
                    request.IsAvailableForBooking ?? before.IsAvailableForBooking);
                return new { before.RoomTypeId, Delta = countedAfter.CompareTo(countedBefore) };
            })
            .Where(x => x.Delta != 0)
            .GroupBy(x => x.RoomTypeId)
            .Select(x => new { RoomTypeId = x.Key, Delta = x.Sum(item => item.Delta) })
            .ToList();
        foreach (var delta in inventoryDeltas)
        {
            await AdjustFutureInventoryAsync(hotelId, delta.RoomTypeId, delta.Delta, cancellationToken);
        }

        var skipped = result.Rows
            .Where(x => !string.Equals(x.ResultCode, "Updated", StringComparison.OrdinalIgnoreCase))
            .Select(x => new RoomStatusUpdateSkippedDto { RoomId = x.RoomId, RoomNumber = x.RoomNumber, Reason = x.ResultMessage })
            .ToList();

        await AuditLogWriter.WriteAsync(_auditLogService, "RoomStatus", AuditLogWriter.StatusChange, actorUserId, hotelId, "bulk", newValue: new
        {
            request.RoomIds,
            request.OccupancyStatus,
            request.HousekeepingStatus,
            request.MaintenanceStatus,
            request.OperationalStatus,
            request.IsAvailableForBooking,
            request.Reason,
            UpdatedCount = updated.Count,
            SkippedCount = skipped.Count
        }, cancellationToken: cancellationToken);

        return new RoomStatusUpdateResultDto
        {
            RequestedCount = roomIds.Count,
            UpdatedCount = updated.Count,
            SkippedCount = skipped.Count,
            UpdatedRooms = updated,
            SkippedRooms = skipped
        };
    }

    public async Task<bool> UpdateRoomAsync(Guid roomId, UpsertRoomMasterRequest request, CancellationToken cancellationToken = default)
    {
        var room = await _roomSetupRepository.Rooms.FirstOrDefaultAsync(x => x.RoomId == roomId && !x.IsDeleted, cancellationToken);
        if (room is null) return false;
        if (!room.HotelId.HasValue)
        {
            throw RoomSetupValidationException.For("hotelId", "Room must belong to a hotel.");
        }

        return await UpdateRoomAsync(room.HotelId.Value, roomId, request, cancellationToken);
    }

    public async Task<bool> UpdateRoomAsync(Guid hotelId, Guid roomId, UpsertRoomMasterRequest request, CancellationToken cancellationToken = default)
    {
        var room = await _roomSetupRepository.Rooms.FirstOrDefaultAsync(x => x.RoomId == roomId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (room is null) return false;
        var before = new { room.RoomId, room.HotelId, room.RoomNumber, room.RoomTypeId, room.OccupancyStatus, room.HousekeepingStatus, room.MaintenanceStatus, room.OperationalStatus, room.IsAvailableForBooking };
        var previousRoomTypeId = room.RoomTypeId;
        var countedBefore = CountsForInventory(room);

        ValidateRouteHotelMatch(hotelId, request.HotelId);
        if (room.RoomTypeId != request.RoomTypeId && await HasFutureRoomAssignmentAsync(roomId, cancellationToken))
        {
            throw RoomSetupConflictException.For("roomTypeId", "Room type cannot change when the room has future assignments.");
        }

        var context = await ValidateRoomRequestAsync(hotelId, request, roomId, cancellationToken);
        var statuses = RoomSetupValidation.NormalizeRoomStatuses(request);
        room.BuildingId = request.BuildingId;
        room.FloorId = request.FloorId;
        room.Floor = ToLegacyFloorNumber(context.Floor.FloorNumber);
        room.RoomTypeId = request.RoomTypeId;
        room.RoomNumber = request.RoomNumber.Trim();
        room.RoomName = RoomSetupValidation.TrimToNull(request.RoomName);
        room.RoomDisplayName = RoomSetupValidation.TrimToNull(request.RoomDisplayName);
        room.RoomDescription = RoomSetupValidation.TrimToNull(request.RoomDescription);
        room.BedTypeId = request.BedTypeId;
        room.RoomViewTypeId = request.RoomViewTypeId;
        room.PhoneExtension = RoomSetupValidation.TrimToNull(request.PhoneExtension);
        room.KeyCardNumber = RoomSetupValidation.TrimToNull(request.KeyCardNumber);
        room.AreaSqFt = request.AreaSqFt;
        room.AreaSqMtr = request.AreaSqMtr;
        room.SmokingAllowed = request.SmokingAllowed;
        room.ExtraBedAllowed = request.ExtraBedAllowed;
        room.MaxExtraBeds = request.ExtraBedAllowed ? request.MaxExtraBeds : 0;
        room.OccupancyStatus = statuses.OccupancyStatus;
        room.HousekeepingStatus = statuses.HousekeepingStatus;
        room.MaintenanceStatus = statuses.MaintenanceStatus;
        room.OperationalStatus = statuses.OperationalStatus;
        room.IsAvailableForBooking = request.IsAvailableForBooking;
        room.IsFeatured = request.IsFeatured;
        room.DisplayOrder = request.DisplayOrder;
        room.Remarks = RoomSetupValidation.TrimToNull(request.Remarks);
        room.IsActive = statuses.OperationalStatus == "Active";
        room.ModifiedOnUtc = DateTime.UtcNow;
        var countedAfter = CountsForInventory(room);
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        await ApplyRoomInventoryChangeAsync(hotelId, previousRoomTypeId, countedBefore, room.RoomTypeId, countedAfter, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "Room", AuditLogWriter.Update, hotelId: hotelId, entityId: roomId, oldValue: before, newValue: new { room.RoomId, room.HotelId, room.RoomNumber, room.RoomTypeId, room.OccupancyStatus, room.HousekeepingStatus, room.MaintenanceStatus, room.OperationalStatus, room.IsAvailableForBooking }, cancellationToken: cancellationToken);
        return true;
    }

    public async Task<bool> SoftDeleteRoomAsync(Guid roomId, CancellationToken cancellationToken = default)
    {
        var room = await _roomSetupRepository.Rooms.FirstOrDefaultAsync(x => x.RoomId == roomId && !x.IsDeleted, cancellationToken);
        if (room is null) return false;
        if (!room.HotelId.HasValue)
        {
            throw RoomSetupValidationException.For("hotelId", "Room must belong to a hotel.");
        }

        return await SoftDeleteRoomAsync(room.HotelId.Value, roomId, cancellationToken);
    }

    public async Task<bool> SoftDeleteRoomAsync(Guid hotelId, Guid roomId, CancellationToken cancellationToken = default)
    {
        var room = await _roomSetupRepository.Rooms.FirstOrDefaultAsync(x => x.RoomId == roomId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (room is null) return false;
        var before = new { room.RoomId, room.HotelId, room.RoomNumber, room.OperationalStatus, room.IsAvailableForBooking };
        var countedBefore = CountsForInventory(room);
        var previousRoomTypeId = room.RoomTypeId;
        if (await _roomSetupRepository.BookingRooms.AnyAsync(x => x.RoomId == roomId, cancellationToken))
        {
            throw RoomSetupConflictException.For("roomId", "Room has booking history and cannot be deleted.");
        }

        room.IsDeleted = true;
        room.IsActive = false;
        room.OperationalStatus = "Inactive";
        room.IsAvailableForBooking = false;
        room.DeletedOnUtc = DateTime.UtcNow;
        await _roomSetupRepository.SaveChangesAsync(cancellationToken);
        if (countedBefore)
        {
            await AdjustFutureInventoryAsync(hotelId, previousRoomTypeId, -1, cancellationToken);
        }

        await AuditLogWriter.WriteAsync(_auditLogService, "Room", AuditLogWriter.Delete, hotelId: hotelId, entityId: roomId, oldValue: before, newValue: new { room.RoomId, room.HotelId, room.RoomNumber, room.OperationalStatus, room.IsAvailableForBooking, room.IsDeleted }, cancellationToken: cancellationToken);
        return true;
    }

    private static RoomReportQueryCommand BuildRoomReportCommand(RoomReportQuery query, string? maintenanceStatusOverride = null)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.ToDate.Value < query.FromDate.Value)
        {
            throw RoomSetupValidationException.For("toDate", "To date must be on or after from date.");
        }

        return new RoomReportQueryCommand
        {
            HotelId = query.HotelId is { } hotelId && hotelId != Guid.Empty ? hotelId : null,
            BuildingId = query.BuildingId is > 0 ? query.BuildingId : null,
            FloorId = query.FloorId is > 0 ? query.FloorId : null,
            RoomTypeId = query.RoomTypeId is { } roomTypeId && roomTypeId != Guid.Empty ? roomTypeId : null,
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            OccupancyStatus = RoomSetupValidation.NormalizeOptionalRoomStatus(query.OccupancyStatus, OccupancyStatuses, "occupancyStatus"),
            HousekeepingStatus = RoomSetupValidation.NormalizeOptionalRoomStatus(query.HousekeepingStatus, HousekeepingStatuses, "housekeepingStatus"),
            MaintenanceStatus = maintenanceStatusOverride ??
                RoomSetupValidation.NormalizeOptionalRoomStatus(query.MaintenanceStatus, MaintenanceStatuses, "maintenanceStatus"),
            OperationalStatus = RoomSetupValidation.NormalizeOptionalRoomStatus(query.OperationalStatus, OperationalStatuses, "operationalStatus"),
            Search = RoomSetupValidation.TrimToNull(query.Search),
            Sort = RoomSetupValidation.TrimToNull(query.Sort)
        };
    }

    private static RoomSetupPagedResult<T> PageReport<T>(IEnumerable<T> rows, RoomReportQuery query)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.Size, 1, 100);
        var list = rows.ToList();
        return new RoomSetupPagedResult<T>
        {
            Items = list.Skip((page - 1) * size).Take(size).ToList(),
            TotalCount = list.Count,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    private static RoomReportRowDto ToReportRow(Room room) => new()
    {
        RoomId = room.RoomId,
        HotelId = room.HotelId ?? Guid.Empty,
        HotelName = room.Hotel?.Name ?? string.Empty,
        BuildingId = room.BuildingId ?? 0,
        BuildingName = room.Building?.BuildingName ?? string.Empty,
        FloorId = room.FloorId ?? 0,
        FloorName = room.FloorMaster?.FloorName ?? string.Empty,
        RoomTypeId = room.RoomTypeId,
        RoomTypeName = RoomTypeLabel(room.RoomType),
        RoomNumber = room.RoomNumber,
        RoomName = room.RoomName,
        OccupancyStatus = room.OccupancyStatus,
        HousekeepingStatus = room.HousekeepingStatus,
        MaintenanceStatus = room.MaintenanceStatus,
        OperationalStatus = room.OperationalStatus,
        IsAvailableForBooking = room.IsAvailableForBooking
    };

    private static RoomReportGroupRowDto ToGroupReportRow(string groupKey, string groupName, IEnumerable<Room> source)
    {
        var rooms = source.ToList();
        return new RoomReportGroupRowDto
        {
            GroupKey = groupKey,
            GroupName = groupName,
            TotalRooms = rooms.Count,
            AvailableRooms = rooms.Count(CountsForInventory),
            OccupiedRooms = rooms.Count(room => EqualsStatus(room.OccupancyStatus, "Occupied")),
            DirtyRooms = rooms.Count(room => EqualsStatus(room.HousekeepingStatus, "Dirty")),
            OutOfOrderRooms = rooms.Count(room => EqualsStatus(room.MaintenanceStatus, "OutOfOrder")),
            OutOfServiceRooms = rooms.Count(room => EqualsStatus(room.MaintenanceStatus, "OutOfService"))
        };
    }

    private static RoomMaintenanceHistoryReportRowDto ToMaintenanceHistoryReportRow(RoomStatusHistory item) => new()
    {
        Id = item.Id,
        RoomId = item.RoomId,
        RoomNumber = item.Room?.RoomNumber ?? string.Empty,
        HotelId = item.Room?.HotelId,
        HotelName = item.Room?.Hotel?.Name ?? string.Empty,
        PreviousMaintenanceStatus = item.PreviousMaintenanceStatus,
        NewMaintenanceStatus = item.NewMaintenanceStatus,
        Reason = item.Reason,
        CreatedBy = item.CreatedBy,
        CreatedOnUtc = item.CreatedOnUtc
    };

    private static RoomAssignmentHistoryReportRowDto ToAssignmentHistoryReportRow(BookingRoom item)
    {
        var guestName = string.Join(" ", new[]
        {
            item.Booking?.User?.FirstName,
            item.Booking?.User?.LastName
        }.Where(part => !string.IsNullOrWhiteSpace(part)));

        return new RoomAssignmentHistoryReportRowDto
        {
            BookingRoomId = item.BookingRoomId,
            BookingId = item.BookingId,
            RoomId = item.RoomId,
            RoomNumber = item.Room?.RoomNumber ?? string.Empty,
            HotelId = item.Room?.HotelId ?? item.Booking?.HotelId ?? Guid.Empty,
            HotelName = item.Room?.Hotel?.Name ?? string.Empty,
            RoomTypeName = RoomTypeLabel(item.Room?.RoomType),
            GuestName = string.IsNullOrWhiteSpace(guestName) ? null : guestName,
            CheckInDate = item.Booking?.CheckInDate ?? default,
            CheckOutDate = item.Booking?.CheckOutDate ?? default,
            BookingStatus = item.Booking?.BookingStatus ?? string.Empty,
            PricePerNight = item.PricePerNight
        };
    }

    private static bool MatchesReportSearch(Room room, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return true;
        }

        return ReportContains(room.RoomNumber, search) ||
            ReportContains(room.RoomName, search) ||
            ReportContains(room.Hotel?.Name, search) ||
            ReportContains(room.Building?.BuildingName, search) ||
            ReportContains(room.FloorMaster?.FloorName, search) ||
            ReportContains(RoomTypeLabel(room.RoomType), search);
    }

    private static string RoomTypeLabel(RoomType? roomType) =>
        roomType is null
            ? string.Empty
            : RoomSetupValidation.TrimToNull(roomType.RoomTypeName) ??
                RoomSetupValidation.TrimToNull(roomType.Name) ??
                string.Empty;

    private static bool EqualsStatus(string? value, string expected) =>
        string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);

    private static bool ReportContains(string? value, string? search) =>
        !string.IsNullOrWhiteSpace(value) &&
        !string.IsNullOrWhiteSpace(search) &&
        value.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase);

    private async Task ClearPrimaryRoomPhotosAsync(Guid roomId, Guid exceptPhotoId, CancellationToken cancellationToken)
    {
        var primaryPhotos = await _roomSetupRepository.RoomMediaAssets
            .Where(x =>
                x.RoomId == roomId &&
                x.Id != exceptPhotoId &&
                !x.IsDeleted &&
                x.AssetType == "Photo" &&
                x.IsPrimary)
            .ToListAsync(cancellationToken);

        foreach (var item in primaryPhotos)
        {
            item.IsPrimary = false;
            item.ModifiedOnUtc = DateTime.UtcNow;
        }
    }

    private void ValidateRoomPhotoUpload(RoomPhotoUploadRequest request)
    {
        if (request.Content == Stream.Null)
        {
            throw RoomSetupValidationException.For("file", "Photo file is required.");
        }

        if (string.IsNullOrWhiteSpace(request.FileName))
        {
            throw RoomSetupValidationException.For("fileName", "Photo file name is required.");
        }

        if (request.DisplayOrder is < 0)
        {
            throw RoomSetupValidationException.For("displayOrder", "Display order cannot be negative.");
        }

        if (_fileAssetService is not null)
        {
            var policy = _fileAssetService.ValidateUpload("RoomPhoto", request.FileName, request.ContentType, request.FileSizeInBytes);
            if (!policy.IsAllowed)
            {
                throw RoomSetupValidationException.For("file", policy.Message ?? "Room photo file is not allowed.");
            }
        }
        else
        {
            var extension = Path.GetExtension(request.FileName);
            if (!RoomPhotoExtensions.Contains(extension))
            {
                throw RoomSetupValidationException.For("file", "Room photo extension is not allowed.");
            }

            if (string.IsNullOrWhiteSpace(request.ContentType) || !RoomPhotoContentTypes.Contains(request.ContentType))
            {
                throw RoomSetupValidationException.For("file", "Room photo content type is not allowed.");
            }

            if (request.FileSizeInBytes <= 0 || request.FileSizeInBytes > MaxRoomPhotoBytes)
            {
                throw RoomSetupValidationException.For("file", "Room photo file size exceeds the allowed limit.");
            }
        }
    }

    private static string NormalizePhotoExtension(string? extension, string? contentType)
    {
        if (!string.IsNullOrWhiteSpace(extension) && RoomPhotoExtensions.Contains(extension))
        {
            return extension.ToLowerInvariant();
        }

        return contentType?.Trim().ToLowerInvariant() switch
        {
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => ".jpg"
        };
    }

    private static string GetRoomPhotoStorageRoot(string? configuredRoot, Guid roomId)
    {
        var root = RoomSetupValidation.TrimToNull(configuredRoot)
            ?? Path.Combine(AppContext.BaseDirectory, "uploads", "room-photos");
        return Path.Combine(root, roomId.ToString("N"));
    }

    private static string BuildRoomPhotoPublicUrl(string? publicBasePath, Guid roomId, string storedFileName)
    {
        var basePath = RoomSetupValidation.TrimToNull(publicBasePath) ?? "/uploads/room-photos";
        return $"{basePath.TrimEnd('/')}/{roomId:N}/{storedFileName}";
    }

    private static Guid? NormalizeActor(Guid? actorUserId) =>
        actorUserId is { } value && value != Guid.Empty ? value : null;

    private static IQueryable<RoomAmenity> ApplyRoomAmenitySort(IQueryable<RoomAmenity> query, string? sort)
    {
        var normalized = RoomSetupValidation.TrimToNull(sort)?.ToLowerInvariant();
        return normalized switch
        {
            "code:desc" or "amenitycode:desc" => query.OrderByDescending(x => x.Amenity.AmenityCode).ThenBy(x => x.Amenity.Name),
            "code:asc" or "amenitycode:asc" => query.OrderBy(x => x.Amenity.AmenityCode).ThenBy(x => x.Amenity.Name),
            "status:desc" => query.OrderByDescending(x => x.Status).ThenBy(x => x.Amenity.Name),
            "status:asc" => query.OrderBy(x => x.Status).ThenBy(x => x.Amenity.Name),
            "chargeamount:desc" => query.OrderByDescending(x => x.ChargeAmount).ThenBy(x => x.Amenity.Name),
            "chargeamount:asc" => query.OrderBy(x => x.ChargeAmount).ThenBy(x => x.Amenity.Name),
            "name:desc" or "amenityname:desc" => query.OrderByDescending(x => x.Amenity.Name).ThenBy(x => x.Amenity.AmenityCode),
            _ => query.OrderBy(x => x.Amenity.Name).ThenBy(x => x.Amenity.AmenityCode)
        };
    }

    private static IReadOnlyList<RoomAmenityMappingRequest> NormalizeRoomAmenityAssignments(UpdateRoomAmenityMappingsRequest request)
    {
        if (request.Amenities.Count > 0)
        {
            return request.Amenities.ToList();
        }

        return request.AmenityIds
            .Select((amenityId, index) => new RoomAmenityMappingRequest
            {
                AmenityId = amenityId,
                IsAvailable = true,
                IsFree = true,
                DisplayOrder = index + 1,
                Status = "Active"
            })
            .ToList();
    }

    private async Task ValidateRoomAmenityAssignmentsAsync(IReadOnlyList<RoomAmenityMappingRequest> assignments, CancellationToken cancellationToken)
    {
        if (assignments.Any(x => x.AmenityId <= 0))
        {
            throw RoomSetupValidationException.For("amenityId", "Every assignment must include a valid AmenityId.");
        }

        if (assignments.Any(x => x.ChargeAmount < 0))
        {
            throw RoomSetupValidationException.For("chargeAmount", "ChargeAmount cannot be negative.");
        }

        if (assignments.Any(x => x.DisplayOrder < 0))
        {
            throw RoomSetupValidationException.For("displayOrder", "DisplayOrder cannot be negative.");
        }

        var duplicateIds = assignments
            .GroupBy(x => x.AmenityId)
            .Where(x => x.Count() > 1)
            .Select(x => x.Key)
            .ToArray();
        if (duplicateIds.Length > 0)
        {
            throw RoomSetupValidationException.For("amenityId", $"Duplicate AmenityId values are not allowed: {string.Join(", ", duplicateIds)}.");
        }

        var requestedIds = assignments.Select(x => x.AmenityId).ToArray();
        var amenities = await _roomSetupRepository.Amenities.AsNoTracking()
            .Where(x => requestedIds.Contains(x.AmenityId) && !x.IsDeleted && x.Status == "Active")
            .Select(x => new { x.AmenityId, x.AmenityLevel, x.DefaultChargeAmount })
            .ToListAsync(cancellationToken);

        var missingIds = requestedIds.Except(amenities.Select(x => x.AmenityId)).ToArray();
        if (missingIds.Length > 0)
        {
            throw RoomSetupValidationException.For("amenityId", $"AmenityId values do not reference active amenities: {string.Join(", ", missingIds)}.");
        }

        var invalidLevelIds = amenities
            .Where(x => !RoomAmenityLevels.Contains(x.AmenityLevel))
            .Select(x => x.AmenityId)
            .ToArray();
        if (invalidLevelIds.Length > 0)
        {
            throw RoomSetupValidationException.For("amenityId", $"AmenityId values are not valid for this assignment target: {string.Join(", ", invalidLevelIds)}.");
        }

        var amenityMap = amenities.ToDictionary(x => x.AmenityId);
        var missingPaidChargeIds = assignments
            .Where(x => !x.IsFree &&
                !x.ChargeAmount.HasValue &&
                (!amenityMap.TryGetValue(x.AmenityId, out var amenity) || !amenity.DefaultChargeAmount.HasValue))
            .Select(x => x.AmenityId)
            .ToArray();
        if (missingPaidChargeIds.Length > 0)
        {
            throw RoomSetupValidationException.For("chargeAmount", $"Paid assignments require ChargeAmount or amenity default charge: {string.Join(", ", missingPaidChargeIds)}.");
        }
    }

    private async Task ApplyRoomInventoryChangeAsync(
        Guid hotelId,
        Guid previousRoomTypeId,
        bool countedBefore,
        Guid currentRoomTypeId,
        bool countedAfter,
        CancellationToken cancellationToken)
    {
        if (countedBefore && (!countedAfter || previousRoomTypeId != currentRoomTypeId))
        {
            await AdjustFutureInventoryAsync(hotelId, previousRoomTypeId, -1, cancellationToken);
        }

        if (countedAfter && (!countedBefore || previousRoomTypeId != currentRoomTypeId))
        {
            await AdjustFutureInventoryAsync(hotelId, currentRoomTypeId, 1, cancellationToken);
        }
    }

    private Task AdjustFutureInventoryAsync(Guid hotelId, Guid roomTypeId, int totalRoomsDelta, CancellationToken cancellationToken) =>
        _roomSetupRepository.AdjustFutureRoomInventoryAsync(
            hotelId,
            roomTypeId,
            totalRoomsDelta,
            DateOnly.FromDateTime(DateTime.UtcNow.Date),
            cancellationToken);

    public static RoomAssignmentEligibilityDto EvaluateAssignmentEligibility(
        string? occupancyStatus,
        string? housekeepingStatus,
        string? maintenanceStatus,
        string? operationalStatus,
        bool isAvailableForBooking,
        bool allowDirtyOverride,
        bool overrideAuthorized)
    {
        if (!string.Equals(operationalStatus, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return AssignmentBlocked("Inactive rooms cannot be assigned.");
        }

        if (!isAvailableForBooking)
        {
            return AssignmentBlocked("Room is not available for booking.");
        }

        if (maintenanceStatus is not null &&
            (maintenanceStatus.Equals("OutOfService", StringComparison.OrdinalIgnoreCase) ||
             maintenanceStatus.Equals("OutOfOrder", StringComparison.OrdinalIgnoreCase)))
        {
            return AssignmentBlocked("Rooms out of service or out of order cannot be assigned.");
        }

        if (!string.Equals(maintenanceStatus, "None", StringComparison.OrdinalIgnoreCase))
        {
            return AssignmentBlocked("Rooms under maintenance cannot be assigned.");
        }

        if (!string.Equals(occupancyStatus, "Vacant", StringComparison.OrdinalIgnoreCase))
        {
            return AssignmentBlocked("Only vacant rooms can be assigned.");
        }

        if (string.Equals(housekeepingStatus, "Dirty", StringComparison.OrdinalIgnoreCase))
        {
            if (allowDirtyOverride && overrideAuthorized)
            {
                return new RoomAssignmentEligibilityDto
                {
                    CanAssign = true,
                    Reason = "Dirty room override approved.",
                    RequiresManagerOverride = false
                };
            }

            return new RoomAssignmentEligibilityDto
            {
                CanAssign = false,
                Reason = "Dirty rooms require manager override.",
                RequiresManagerOverride = true
            };
        }

        if (!string.Equals(housekeepingStatus, "Clean", StringComparison.OrdinalIgnoreCase))
        {
            return AssignmentBlocked("Room must be clean before assignment.");
        }

        return new RoomAssignmentEligibilityDto
        {
            CanAssign = true,
            Reason = "Room can be assigned.",
            RequiresManagerOverride = false
        };
    }

    private static RoomAssignmentEligibilityDto AssignmentBlocked(string reason) => new()
    {
        CanAssign = false,
        Reason = reason,
        RequiresManagerOverride = false
    };

    private static bool CountsForInventory(Room room) =>
        room.HotelId.HasValue &&
        !room.IsDeleted &&
        room.IsActive &&
        CountsForInventory(room.OperationalStatus, room.MaintenanceStatus, room.IsAvailableForBooking);

    private static bool CountsForInventory(string operationalStatus, string maintenanceStatus, bool isAvailableForBooking) =>
        isAvailableForBooking &&
        string.Equals(operationalStatus, "Active", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(maintenanceStatus, "None", StringComparison.OrdinalIgnoreCase);

    private async Task<RoomValidationContext> ValidateRoomRequestAsync(Guid hotelId, UpsertRoomMasterRequest request, Guid? roomId, CancellationToken cancellationToken)
    {
        RoomSetupValidation.ValidateRoomMasterScalars(request);
        var roomNumber = request.RoomNumber.Trim();
        var duplicate = await _roomSetupRepository.Rooms.AnyAsync(x =>
            x.RoomId != roomId &&
            x.HotelId == hotelId &&
            !x.IsDeleted &&
            x.RoomNumber.ToLower() == roomNumber.ToLower(),
            cancellationToken);
        if (duplicate)
        {
            throw RoomSetupConflictException.For("roomNumber", $"Room number '{roomNumber}' already exists for this hotel.");
        }

        var hotel = await _roomSetupRepository.Buildings
            .Where(x => x.HotelId == hotelId && !x.IsDeleted)
            .Select(x => x.Hotel)
            .FirstOrDefaultAsync(cancellationToken);
        if (hotel is null)
        {
            throw RoomSetupValidationException.For("hotelId", "Hotel is required.");
        }

        var building = await _roomSetupRepository.Buildings
            .FirstOrDefaultAsync(x => x.Id == request.BuildingId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (building is null)
        {
            throw RoomSetupValidationException.For("buildingId", "Building / Wing must belong to the selected hotel.");
        }

        var floor = await _roomSetupRepository.Floors
            .FirstOrDefaultAsync(x =>
                x.Id == request.FloorId &&
                x.HotelId == hotelId &&
                x.BuildingId == request.BuildingId &&
                !x.IsDeleted,
                cancellationToken);
        if (floor is null)
        {
            throw RoomSetupValidationException.For("floorId", "Floor must belong to the selected hotel and building.");
        }

        var roomType = await _roomSetupRepository.RoomTypes
            .FirstOrDefaultAsync(x => x.RoomTypeId == request.RoomTypeId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (roomType is null)
        {
            throw RoomSetupValidationException.For("roomTypeId", "Room type must belong to the selected hotel.");
        }

        BedType? bedType = null;
        if (request.BedTypeId is > 0)
        {
            bedType = await _roomSetupRepository.BedTypes
                .FirstOrDefaultAsync(x => x.Id == request.BedTypeId.Value && !x.IsDeleted, cancellationToken);
            if (bedType is null)
            {
                throw RoomSetupValidationException.For("bedTypeId", "Bed type is invalid.");
            }
        }

        RoomViewType? roomViewType = null;
        if (request.RoomViewTypeId is > 0)
        {
            roomViewType = await _roomSetupRepository.RoomViewTypes
                .FirstOrDefaultAsync(x => x.Id == request.RoomViewTypeId.Value && !x.IsDeleted, cancellationToken);
            if (roomViewType is null)
            {
                throw RoomSetupValidationException.For("roomViewTypeId", "Room view type is invalid.");
            }
        }

        return new RoomValidationContext(hotel, building, floor, roomType, bedType, roomViewType);
    }

    private async Task<BulkRoomGenerationPlan> BuildBulkRoomGenerationPlanAsync(Guid hotelId, BulkRoomCreateRequest request, CancellationToken cancellationToken)
    {
        await ValidateBulkRoomRequestAsync(hotelId, request, cancellationToken);

        var count = request.EndNumber - request.StartNumber + 1;
        if (count is < 1 or > 200)
        {
            throw RoomSetupValidationException.For("endNumber", "Bulk room creation supports 1 to 200 rooms at a time.");
        }

        var statuses = RoomSetupValidation.NormalizeRoomStatuses(new UpsertRoomMasterRequest
        {
            OccupancyStatus = request.OccupancyStatus,
            HousekeepingStatus = request.HousekeepingStatus,
            MaintenanceStatus = request.MaintenanceStatus,
            OperationalStatus = request.OperationalStatus
        });

        var padding = Math.Clamp(request.NumberPadding, 0, 10);
        var prefix = RoomSetupValidation.TrimToNull(request.RoomNumberPrefix) ?? string.Empty;
        var suffix = RoomSetupValidation.TrimToNull(request.RoomNumberSuffix) ?? string.Empty;
        var roomNamePrefix = RoomSetupValidation.TrimToNull(request.RoomNamePrefix);
        var roomDisplayNamePrefix = RoomSetupValidation.TrimToNull(request.RoomDisplayNamePrefix);
        var phonePrefix = RoomSetupValidation.TrimToNull(request.PhoneExtensionPrefix);
        var keyCardPrefix = RoomSetupValidation.TrimToNull(request.KeyCardPrefix);

        var rooms = Enumerable.Range(request.StartNumber, count)
            .Select((number, index) =>
            {
                var numeric = number.ToString(CultureInfo.InvariantCulture).PadLeft(padding, '0');
                var roomNumber = $"{prefix}{numeric}{suffix}";
                var item = new BulkRoomCreateItemCommand
                {
                    RoomNumber = roomNumber,
                    RoomName = BuildGeneratedLabel(roomNamePrefix, roomNumber, 100),
                    RoomDisplayName = BuildGeneratedLabel(roomDisplayNamePrefix, roomNumber, 150),
                    DisplayOrder = request.DisplayOrderStart + index,
                    PhoneExtension = BuildGeneratedCode(phonePrefix, numeric, 20),
                    KeyCardNumber = BuildGeneratedCode(keyCardPrefix, roomNumber, 100)
                };

                ValidateGeneratedRoomItem(item);
                return item;
            })
            .ToList();

        return new BulkRoomGenerationPlan(rooms, statuses);
    }

    private async Task ValidateBulkRoomRequestAsync(Guid hotelId, BulkRoomCreateRequest request, CancellationToken cancellationToken)
    {
        if (request.StartNumber < 0)
        {
            throw RoomSetupValidationException.For("startNumber", "Start number cannot be negative.");
        }

        if (request.EndNumber < request.StartNumber)
        {
            throw RoomSetupValidationException.For("endNumber", "End number must be greater than or equal to start number.");
        }

        if (request.BuildingId <= 0)
        {
            throw RoomSetupValidationException.For("buildingId", "Building / Wing is required.");
        }

        if (request.FloorId <= 0)
        {
            throw RoomSetupValidationException.For("floorId", "Floor is required.");
        }

        if (request.RoomTypeId == Guid.Empty)
        {
            throw RoomSetupValidationException.For("roomTypeId", "Room type is required.");
        }

        if (request.MaxExtraBeds < 0)
        {
            throw RoomSetupValidationException.For("maxExtraBeds", "Max extra beds cannot be negative.");
        }

        if (request.AreaSqFt is <= 0)
        {
            throw RoomSetupValidationException.For("areaSqFt", "Area sq ft must be greater than zero.");
        }

        if (request.AreaSqMtr is <= 0)
        {
            throw RoomSetupValidationException.For("areaSqMtr", "Area sq mtr must be greater than zero.");
        }

        _ = RoomSetupValidation.NormalizeRoomStatuses(new UpsertRoomMasterRequest
        {
            OccupancyStatus = request.OccupancyStatus,
            HousekeepingStatus = request.HousekeepingStatus,
            MaintenanceStatus = request.MaintenanceStatus,
            OperationalStatus = request.OperationalStatus
        });

        var buildingExists = await _roomSetupRepository.Buildings
            .AnyAsync(x => x.Id == request.BuildingId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (!buildingExists)
        {
            throw RoomSetupValidationException.For("buildingId", "Building / Wing must belong to the selected hotel.");
        }

        var floorExists = await _roomSetupRepository.Floors
            .AnyAsync(x =>
                x.Id == request.FloorId &&
                x.HotelId == hotelId &&
                x.BuildingId == request.BuildingId &&
                !x.IsDeleted,
                cancellationToken);
        if (!floorExists)
        {
            throw RoomSetupValidationException.For("floorId", "Floor must belong to the selected hotel and building.");
        }

        var roomTypeExists = await _roomSetupRepository.RoomTypes
            .AnyAsync(x => x.RoomTypeId == request.RoomTypeId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (!roomTypeExists)
        {
            throw RoomSetupValidationException.For("roomTypeId", "Room type must belong to the selected hotel.");
        }

        if (request.BedTypeId is > 0)
        {
            var bedTypeExists = await _roomSetupRepository.BedTypes
                .AnyAsync(x => x.Id == request.BedTypeId.Value && !x.IsDeleted, cancellationToken);
            if (!bedTypeExists)
            {
                throw RoomSetupValidationException.For("bedTypeId", "Bed type is invalid.");
            }
        }

        if (request.RoomViewTypeId is > 0)
        {
            var roomViewTypeExists = await _roomSetupRepository.RoomViewTypes
                .AnyAsync(x => x.Id == request.RoomViewTypeId.Value && !x.IsDeleted, cancellationToken);
            if (!roomViewTypeExists)
            {
                throw RoomSetupValidationException.For("roomViewTypeId", "Room view type is invalid.");
            }
        }
    }

    private static string? BuildGeneratedLabel(string? prefix, string roomNumber, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(prefix)) return null;
        var value = $"{prefix.Trim()} {roomNumber}".Trim();
        return value.Length <= maxLength ? value : throw RoomSetupValidationException.For("roomNamePrefix", $"Generated room label cannot exceed {maxLength} characters.");
    }

    private static string? BuildGeneratedCode(string? prefix, string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(prefix)) return null;
        var generated = $"{prefix.Trim()}{value}".Trim();
        return generated.Length <= maxLength ? generated : throw RoomSetupValidationException.For("roomNumber", $"Generated value cannot exceed {maxLength} characters.");
    }

    private static void ValidateGeneratedRoomItem(BulkRoomCreateItemCommand item)
    {
        if (string.IsNullOrWhiteSpace(item.RoomNumber))
        {
            throw RoomSetupValidationException.For("roomNumber", "Room number is required.");
        }

        if (item.RoomNumber.Length > 50)
        {
            throw RoomSetupValidationException.For("roomNumber", "Generated room number cannot exceed 50 characters.");
        }
    }

    private async Task<ImportRowValidation> ValidateParsedImportRowAsync(
        ParsedRoomImportRow row,
        HashSet<string> seen,
        Guid? batchHotelId,
        CancellationToken cancellationToken)
    {
        try
        {
            ValidateImportOptionalFields(row);
            var references = await ResolveImportReferencesAsync(
                row.HotelCode,
                row.BuildingCode,
                row.FloorCode,
                row.RoomTypeCode,
                row.BedTypeCode,
                row.RoomViewTypeCode,
                cancellationToken);

            if (batchHotelId.HasValue && references.Hotel.HotelId != batchHotelId.Value)
            {
                return new ImportRowValidation("Failed", "All imported rooms must belong to the same hotel.", references.Hotel.HotelId);
            }

            var roomNumber = RoomSetupValidation.TrimToNull(row.RoomNumber);
            if (roomNumber is null)
            {
                return new ImportRowValidation("Failed", "RoomNumber is required.", references.Hotel.HotelId);
            }

            if (roomNumber.Length > 50)
            {
                return new ImportRowValidation("Failed", "RoomNumber cannot exceed 50 characters.", references.Hotel.HotelId);
            }

            var duplicateKey = $"{references.Hotel.HotelId:N}:{roomNumber}";
            if (!seen.Add(duplicateKey))
            {
                return new ImportRowValidation("DuplicateInFile", "Room number is duplicated in the import file.", references.Hotel.HotelId);
            }

            var alreadyExists = await _roomSetupRepository.Rooms.AnyAsync(x =>
                x.HotelId == references.Hotel.HotelId &&
                !x.IsDeleted &&
                x.RoomNumber.ToLower() == roomNumber.ToLower(),
                cancellationToken);
            if (alreadyExists)
            {
                return new ImportRowValidation("AlreadyExists", "Room number already exists for this hotel.", references.Hotel.HotelId);
            }

            return new ImportRowValidation("Valid", "Ready to import.", references.Hotel.HotelId);
        }
        catch (RoomSetupValidationException ex)
        {
            return new ImportRowValidation("Failed", ex.Message, null);
        }
    }

    private async Task<RoomImportResolvedContext> ResolveImportReferencesAsync(
        string? hotelCodeValue,
        string? buildingCodeValue,
        string? floorCodeValue,
        string? roomTypeCodeValue,
        string? bedTypeCodeValue,
        string? roomViewTypeCodeValue,
        CancellationToken cancellationToken)
    {
        var hotelCode = NormalizeRequiredImportCode(hotelCodeValue, "hotelCode", "HotelCode is required.");
        var hotel = await _roomSetupRepository.Hotels
            .FirstOrDefaultAsync(x =>
                !x.IsDeleted &&
                x.HotelCode == hotelCode &&
                (x.IsActive || x.Status == "Active"),
                cancellationToken);
        if (hotel is null)
        {
            throw RoomSetupValidationException.For("hotelCode", $"HotelCode '{hotelCode}' was not found.");
        }

        var buildingCode = NormalizeRequiredImportCode(buildingCodeValue, "buildingCode", "BuildingCode is required.");
        var building = await _roomSetupRepository.Buildings
            .FirstOrDefaultAsync(x =>
                x.HotelId == hotel.HotelId &&
                !x.IsDeleted &&
                x.BuildingCode == buildingCode,
                cancellationToken);
        if (building is null)
        {
            throw RoomSetupValidationException.For("buildingCode", $"BuildingCode '{buildingCode}' was not found for hotel '{hotelCode}'.");
        }

        var floorCode = NormalizeRequiredImportCode(floorCodeValue, "floorCode", "FloorCode is required.");
        var floor = await _roomSetupRepository.Floors
            .FirstOrDefaultAsync(x =>
                x.HotelId == hotel.HotelId &&
                x.BuildingId == building.Id &&
                !x.IsDeleted &&
                x.FloorCode == floorCode,
                cancellationToken);
        if (floor is null)
        {
            throw RoomSetupValidationException.For("floorCode", $"FloorCode '{floorCode}' was not found for building '{buildingCode}'.");
        }

        var roomTypeCode = NormalizeRequiredImportCode(roomTypeCodeValue, "roomTypeCode", "RoomTypeCode is required.");
        var roomType = await _roomSetupRepository.RoomTypes
            .FirstOrDefaultAsync(x =>
                x.HotelId == hotel.HotelId &&
                !x.IsDeleted &&
                x.RoomTypeCode == roomTypeCode,
                cancellationToken);
        if (roomType is null)
        {
            throw RoomSetupValidationException.For("roomTypeCode", $"RoomTypeCode '{roomTypeCode}' was not found for hotel '{hotelCode}'.");
        }

        BedType? bedType = null;
        var bedTypeCode = RoomSetupValidation.TrimToNull(bedTypeCodeValue);
        if (bedTypeCode is not null)
        {
            var normalizedBedTypeCode = RoomSetupValidation.NormalizeCode(bedTypeCode);
            bedType = await _roomSetupRepository.BedTypes
                .FirstOrDefaultAsync(x => !x.IsDeleted && x.BedTypeCode == normalizedBedTypeCode, cancellationToken);
            if (bedType is null)
            {
                throw RoomSetupValidationException.For("bedTypeCode", $"BedTypeCode '{normalizedBedTypeCode}' was not found.");
            }
        }

        RoomViewType? roomViewType = null;
        var roomViewTypeCode = RoomSetupValidation.TrimToNull(roomViewTypeCodeValue);
        if (roomViewTypeCode is not null)
        {
            var normalizedViewTypeCode = RoomSetupValidation.NormalizeCode(roomViewTypeCode);
            roomViewType = await _roomSetupRepository.RoomViewTypes
                .FirstOrDefaultAsync(x => !x.IsDeleted && x.ViewTypeCode == normalizedViewTypeCode, cancellationToken);
            if (roomViewType is null)
            {
                throw RoomSetupValidationException.For("roomViewTypeCode", $"RoomViewTypeCode '{normalizedViewTypeCode}' was not found.");
            }
        }

        return new RoomImportResolvedContext(hotel, building, floor, roomType, bedType, roomViewType);
    }

    private static IReadOnlyList<ParsedRoomImportRow> ParseRoomImportContent(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw RoomSetupValidationException.For("content", "Import content is required.");
        }

        var lines = content
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n')
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();
        if (lines.Count < 2)
        {
            throw RoomSetupValidationException.For("content", "Import content must include a header and at least one row.");
        }

        var headers = ParseCsvLine(lines[0])
            .Select(header => header.Trim().TrimStart('\uFEFF'))
            .ToList();
        var missingHeaders = RoomImportHeaders
            .Where(header => !headers.Contains(header, StringComparer.OrdinalIgnoreCase))
            .ToList();
        if (missingHeaders.Count > 0)
        {
            throw RoomSetupValidationException.For("content", $"Missing import columns: {string.Join(", ", missingHeaders)}.");
        }

        return lines
            .Skip(1)
            .Select((line, index) =>
            {
                var values = ParseCsvLine(line);
                var rowValues = headers
                    .Select((header, valueIndex) => new { header, value = valueIndex < values.Count ? values[valueIndex] : null })
                    .ToDictionary(x => x.header, x => RoomSetupValidation.TrimToNull(x.value), StringComparer.OrdinalIgnoreCase);
                return new ParsedRoomImportRow(
                    RowNumber: index + 2,
                    HotelCode: GetImportColumn(rowValues, "HotelCode"),
                    BuildingCode: GetImportColumn(rowValues, "BuildingCode"),
                    FloorCode: GetImportColumn(rowValues, "FloorCode"),
                    RoomTypeCode: GetImportColumn(rowValues, "RoomTypeCode"),
                    RoomNumber: GetImportColumn(rowValues, "RoomNumber"),
                    RoomName: GetImportColumn(rowValues, "RoomName"),
                    BedTypeCode: GetImportColumn(rowValues, "BedTypeCode"),
                    RoomViewTypeCode: GetImportColumn(rowValues, "RoomViewTypeCode"),
                    PhoneExtension: GetImportColumn(rowValues, "PhoneExtension"),
                    SmokingAllowed: GetImportColumn(rowValues, "SmokingAllowed"),
                    ExtraBedAllowed: GetImportColumn(rowValues, "ExtraBedAllowed"),
                    OccupancyStatus: GetImportColumn(rowValues, "OccupancyStatus"),
                    HousekeepingStatus: GetImportColumn(rowValues, "HousekeepingStatus"),
                    MaintenanceStatus: GetImportColumn(rowValues, "MaintenanceStatus"),
                    OperationalStatus: GetImportColumn(rowValues, "OperationalStatus"),
                    IsAvailableForBooking: GetImportColumn(rowValues, "IsAvailableForBooking"),
                    Remarks: GetImportColumn(rowValues, "Remarks"));
            })
            .ToList();
    }

    private static IReadOnlyList<string> ParseCsvLine(string line)
    {
        var values = new List<string>();
        var value = new StringBuilder();
        var inQuotes = false;
        for (var index = 0; index < line.Length; index++)
        {
            var current = line[index];
            if (current == '"')
            {
                if (inQuotes && index + 1 < line.Length && line[index + 1] == '"')
                {
                    value.Append('"');
                    index++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }

                continue;
            }

            if (current == ',' && !inQuotes)
            {
                values.Add(value.ToString());
                value.Clear();
                continue;
            }

            value.Append(current);
        }

        values.Add(value.ToString());
        return values;
    }

    private static void ValidateImportOptionalFields(ParsedRoomImportRow row)
    {
        _ = RoomSetupValidation.NormalizeOptionalRoomStatus(row.OccupancyStatus, OccupancyStatuses, "occupancyStatus");
        _ = RoomSetupValidation.NormalizeOptionalRoomStatus(row.HousekeepingStatus, HousekeepingStatuses, "housekeepingStatus");
        _ = RoomSetupValidation.NormalizeOptionalRoomStatus(row.MaintenanceStatus, MaintenanceStatuses, "maintenanceStatus");
        _ = RoomSetupValidation.NormalizeOptionalRoomStatus(row.OperationalStatus, OperationalStatuses, "operationalStatus");
        _ = ParseOptionalImportBoolean(row.SmokingAllowed, "smokingAllowed");
        _ = ParseOptionalImportBoolean(row.ExtraBedAllowed, "extraBedAllowed");
        _ = ParseOptionalImportBoolean(row.IsAvailableForBooking, "isAvailableForBooking");
    }

    private static bool? ParseOptionalImportBoolean(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "true" or "yes" or "y" or "1" => true,
            "false" or "no" or "n" or "0" => false,
            _ => throw RoomSetupValidationException.For(field, $"{field} must be true or false.")
        };
    }

    private static string NormalizeRequiredImportCode(string? value, string field, string message)
    {
        var normalized = RoomSetupValidation.TrimToNull(value);
        if (normalized is null)
        {
            throw RoomSetupValidationException.For(field, message);
        }

        return RoomSetupValidation.NormalizeCode(normalized);
    }

    private static string? GetImportColumn(IReadOnlyDictionary<string, string?> values, string name) =>
        values.TryGetValue(name, out var value) ? value : null;

    private async Task<bool> HasFutureRoomAssignmentAsync(Guid roomId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return await _roomSetupRepository.BookingRooms
            .AnyAsync(x => x.RoomId == roomId && x.Booking.CheckOutDate >= today, cancellationToken);
    }

    private static Guid RequireRequestHotelId(UpsertRoomMasterRequest request)
    {
        if (request.HotelId is not { } hotelId || hotelId == Guid.Empty)
        {
            throw RoomSetupValidationException.For("hotelId", "Hotel is required.");
        }

        return hotelId;
    }

    private static void ValidateRouteHotelMatch(Guid hotelId, Guid? requestHotelId)
    {
        if (requestHotelId.HasValue && requestHotelId.Value != Guid.Empty && requestHotelId.Value != hotelId)
        {
            throw RoomSetupValidationException.For("hotelId", "Hotel in the request must match the route hotel.");
        }
    }

    private static byte? ToLegacyFloorNumber(int? floorNumber) =>
        floorNumber is >= byte.MinValue and <= byte.MaxValue ? (byte)floorNumber.Value : null;

    private static IQueryable<Room> ApplyRoomSort(IQueryable<Room> query, string? sort) =>
        sort?.Trim().ToLowerInvariant() switch
        {
            "roomnumber:desc" => query.OrderByDescending(x => x.RoomNumber),
            "roomnumber:asc" => query.OrderBy(x => x.RoomNumber),
            "roomtype:desc" or "roomtypename:desc" => query.OrderByDescending(x => x.RoomType.RoomTypeName).ThenBy(x => x.RoomNumber),
            "roomtype:asc" or "roomtypename:asc" => query.OrderBy(x => x.RoomType.RoomTypeName).ThenBy(x => x.RoomNumber),
            _ => query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.RoomNumber)
        };

    private static RoomSetupListQuery ToListQuery(RoomMasterListQuery query) => new()
    {
        Page = query.Page,
        Size = query.Size,
        Sort = query.Sort,
        Search = query.Search
    };

    private async Task ValidateBuildingRequestAsync(Guid hotelId, UpsertBuildingRequest request, long? id, CancellationToken cancellationToken)
    {
        ValidateRequired(request.BuildingCode, "Building code is required.");
        ValidateRequired(request.BuildingName, "Building name is required.");

        var code = RoomSetupValidation.NormalizeCode(request.BuildingCode);
        var duplicate = await _roomSetupRepository.Buildings.AnyAsync(x =>
            x.Id != id &&
            x.HotelId == hotelId &&
            !x.IsDeleted &&
            x.BuildingCode == code,
            cancellationToken);
        if (duplicate)
        {
            throw RoomSetupConflictException.For("buildingCode", $"Building code '{code}' already exists for this hotel.");
        }
    }

    private async Task ValidateFloorRequestAsync(Guid hotelId, UpsertFloorRequest request, long? id, CancellationToken cancellationToken)
    {
        ValidateRequired(request.FloorCode, "Floor code is required.");
        ValidateRequired(request.FloorName, "Floor name is required.");
        if (request.BuildingId <= 0)
        {
            throw RoomSetupValidationException.For("buildingId", "Building is required.");
        }

        var buildingBelongsToHotel = await _roomSetupRepository.Buildings
            .AnyAsync(x => x.Id == request.BuildingId && x.HotelId == hotelId && !x.IsDeleted, cancellationToken);
        if (!buildingBelongsToHotel)
        {
            throw RoomSetupValidationException.For("buildingId", "Building must belong to the selected hotel.");
        }

        var code = RoomSetupValidation.NormalizeCode(request.FloorCode);
        var duplicate = await _roomSetupRepository.Floors.AnyAsync(x =>
            x.Id != id &&
            x.HotelId == hotelId &&
            !x.IsDeleted &&
            x.FloorCode == code,
            cancellationToken);
        if (duplicate)
        {
            throw RoomSetupConflictException.For("floorCode", $"Floor code '{code}' already exists for this hotel.");
        }
    }

    private async Task ValidateRoomTypeRequestAsync(Guid hotelId, UpsertRoomTypeMasterRequest request, Guid? roomTypeId, CancellationToken cancellationToken)
    {
        ValidateRequired(request.RoomTypeCode, "Room type code is required.");
        ValidateRequired(request.RoomTypeName, "Room type name is required.");
        if (request.BaseOccupancy < 1)
        {
            throw RoomSetupValidationException.For("baseOccupancy", "Base occupancy must be at least 1.");
        }

        if (request.MaxOccupancy < request.BaseOccupancy)
        {
            throw RoomSetupValidationException.For("maxOccupancy", "Max occupancy must be greater than or equal to base occupancy.");
        }

        if (request.MaxAdults < 1)
        {
            throw RoomSetupValidationException.For("maxAdults", "Max adults must be at least 1.");
        }

        if (request.MaxChildren < 0)
        {
            throw RoomSetupValidationException.For("maxChildren", "Max children cannot be negative.");
        }

        if (request.MaxAdults > request.MaxOccupancy)
        {
            throw RoomSetupValidationException.For("maxAdults", "Max adults cannot exceed max occupancy.");
        }

        if (request.MaxChildren > request.MaxOccupancy)
        {
            throw RoomSetupValidationException.For("maxChildren", "Max children cannot exceed max occupancy.");
        }

        if (request.MaxAdults > byte.MaxValue)
        {
            throw RoomSetupValidationException.For("maxAdults", $"Max adults cannot exceed {byte.MaxValue}.");
        }

        if (request.MaxChildren > byte.MaxValue)
        {
            throw RoomSetupValidationException.For("maxChildren", $"Max children cannot exceed {byte.MaxValue}.");
        }

        if (request.BaseRate < 0)
        {
            throw RoomSetupValidationException.For("baseRate", "Base rate cannot be negative.");
        }

        var code = RoomSetupValidation.NormalizeCode(request.RoomTypeCode);
        var duplicate = await _roomSetupRepository.RoomTypes.AnyAsync(x =>
            x.RoomTypeId != roomTypeId &&
            x.HotelId == hotelId &&
            !x.IsDeleted &&
            x.RoomTypeCode == code,
            cancellationToken);
        if (duplicate)
        {
            throw RoomSetupConflictException.For("roomTypeCode", $"Room type code '{code}' already exists for this hotel.");
        }
    }

    private static void ValidateRequired(string? value, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw RoomSetupValidationException.For("required", message);
        }
    }

    private static IQueryable<T> ApplyMasterSort<T>(
        IQueryable<T> query,
        string? sort,
        System.Linq.Expressions.Expression<Func<T, string>> code,
        System.Linq.Expressions.Expression<Func<T, string>> name)
        where T : class
    {
        return sort?.Trim().ToLowerInvariant() switch
        {
            "name:desc" or "bedtypename:desc" or "viewtypename:desc" => query.OrderByDescending(name),
            "name:asc" or "bedtypename:asc" or "viewtypename:asc" => query.OrderBy(name),
            "code:desc" or "bedtypecode:desc" or "viewtypecode:desc" => query.OrderByDescending(code),
            _ => query.OrderBy(x => EF.Property<int>(x, "DisplayOrder")).ThenBy(name)
        };
    }

    private static string NormalizeLanguageCode(string? languageCode) =>
        string.Equals(languageCode, "mr-IN", StringComparison.OrdinalIgnoreCase) ? "mr-IN" : "en-IN";

    private static async Task<RoomSetupPagedResult<T>> ToPagedResultAsync<T>(
        IQueryable<T> query,
        RoomSetupListQuery listQuery,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, listQuery.Page);
        var size = Math.Clamp(listQuery.Size, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);
        return new RoomSetupPagedResult<T>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    private static System.Linq.Expressions.Expression<Func<BedType, BedTypeDto>> ToBedTypeDtoExpression() =>
        x => new BedTypeDto
        {
            Id = x.Id,
            BedTypeCode = x.BedTypeCode,
            BedTypeName = x.BedTypeName,
            Description = x.Description,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        };

    private static System.Linq.Expressions.Expression<Func<RoomViewType, RoomViewTypeDto>> ToRoomViewTypeDtoExpression() =>
        x => new RoomViewTypeDto
        {
            Id = x.Id,
            ViewTypeCode = x.ViewTypeCode,
            ViewTypeName = x.ViewTypeName,
            Description = x.Description,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        };

    private static System.Linq.Expressions.Expression<Func<RoomType, RoomTypeMasterDto>> ToRoomTypeDtoExpression() =>
        x => new RoomTypeMasterDto
        {
            RoomTypeId = x.RoomTypeId,
            HotelId = x.HotelId,
            RoomTypeCode = x.RoomTypeCode,
            RoomTypeName = x.RoomTypeName,
            Description = x.Description,
            BaseOccupancy = x.BaseOccupancy,
            MaxOccupancy = x.MaxOccupancy,
            MaxAdults = x.MaxAdults,
            MaxChildren = x.MaxChildren,
            BaseRate = x.BaseRate,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        };

    private static System.Linq.Expressions.Expression<Func<Room, RoomMasterDto>> ToRoomDtoExpression() =>
        x => new RoomMasterDto
        {
            RoomId = x.RoomId,
            HotelId = x.HotelId!.Value,
            HotelName = x.Hotel != null ? x.Hotel.Name : string.Empty,
            BuildingId = x.BuildingId ?? 0,
            BuildingName = x.Building != null ? x.Building.BuildingName : string.Empty,
            FloorId = x.FloorId ?? 0,
            FloorName = x.FloorMaster != null ? x.FloorMaster.FloorName : string.Empty,
            RoomTypeId = x.RoomTypeId,
            RoomTypeName = x.RoomType.RoomTypeName,
            RoomNumber = x.RoomNumber,
            RoomName = x.RoomName,
            RoomDisplayName = x.RoomDisplayName,
            RoomDescription = x.RoomDescription,
            BedTypeId = x.BedTypeId,
            BedTypeName = x.BedType != null ? x.BedType.BedTypeName : null,
            RoomViewTypeId = x.RoomViewTypeId,
            RoomViewTypeName = x.RoomViewType != null ? x.RoomViewType.ViewTypeName : null,
            PhoneExtension = x.PhoneExtension,
            KeyCardNumber = x.KeyCardNumber,
            AreaSqFt = x.AreaSqFt,
            AreaSqMtr = x.AreaSqMtr,
            SmokingAllowed = x.SmokingAllowed,
            ExtraBedAllowed = x.ExtraBedAllowed,
            MaxExtraBeds = x.MaxExtraBeds,
            OccupancyStatus = x.OccupancyStatus,
            HousekeepingStatus = x.HousekeepingStatus,
            MaintenanceStatus = x.MaintenanceStatus,
            OperationalStatus = x.OperationalStatus,
            IsAvailableForBooking = x.IsAvailableForBooking,
            IsFeatured = x.IsFeatured,
            DisplayOrder = x.DisplayOrder,
            Remarks = x.Remarks
        };

    private static BedTypeDto ToDto(BedType bedType) => new()
    {
        Id = bedType.Id,
        BedTypeCode = bedType.BedTypeCode,
        BedTypeName = bedType.BedTypeName,
        Description = bedType.Description,
        DisplayOrder = bedType.DisplayOrder,
        Status = bedType.Status
    };

    private static BedTypeDto ToDto(BedTypeDataRow bedType) => new()
    {
        Id = bedType.Id,
        BedTypeCode = bedType.BedTypeCode,
        BedTypeName = bedType.BedTypeName,
        Description = bedType.Description,
        DisplayOrder = bedType.DisplayOrder,
        Status = bedType.Status
    };

    private static RoomViewTypeDto ToDto(RoomViewType roomViewType) => new()
    {
        Id = roomViewType.Id,
        ViewTypeCode = roomViewType.ViewTypeCode,
        ViewTypeName = roomViewType.ViewTypeName,
        Description = roomViewType.Description,
        DisplayOrder = roomViewType.DisplayOrder,
        Status = roomViewType.Status
    };

    private static RoomViewTypeDto ToDto(RoomViewTypeDataRow roomViewType) => new()
    {
        Id = roomViewType.Id,
        ViewTypeCode = roomViewType.ViewTypeCode,
        ViewTypeName = roomViewType.ViewTypeName,
        Description = roomViewType.Description,
        DisplayOrder = roomViewType.DisplayOrder,
        Status = roomViewType.Status
    };

    private static BuildingSelectorDto ToDto(BuildingDataRow building) => new()
    {
        Id = building.Id,
        HotelId = building.HotelId,
        BuildingCode = building.BuildingCode,
        BuildingName = building.BuildingName,
        Description = building.Description,
        DisplayOrder = building.DisplayOrder,
        Status = building.Status
    };

    private static FloorDto ToDto(Floor floor, string? buildingName) => new()
    {
        Id = floor.Id,
        HotelId = floor.HotelId,
        BuildingId = floor.BuildingId,
        BuildingName = buildingName,
        FloorCode = floor.FloorCode,
        FloorName = floor.FloorName,
        FloorNumber = floor.FloorNumber,
        Description = floor.Description,
        DisplayOrder = floor.DisplayOrder,
        Status = floor.Status
    };

    private static FloorDto ToDto(FloorDataRow floor) => new()
    {
        Id = floor.Id,
        HotelId = floor.HotelId,
        BuildingId = floor.BuildingId,
        BuildingName = floor.BuildingName,
        FloorCode = floor.FloorCode,
        FloorName = floor.FloorName,
        FloorNumber = floor.FloorNumber,
        Description = floor.Description,
        DisplayOrder = floor.DisplayOrder,
        Status = floor.Status
    };

    private static RoomTypeMasterDto ToDto(RoomType roomType) => new()
    {
        RoomTypeId = roomType.RoomTypeId,
        HotelId = roomType.HotelId,
        RoomTypeCode = roomType.RoomTypeCode,
        RoomTypeName = roomType.RoomTypeName,
        Description = roomType.Description,
        BaseOccupancy = roomType.BaseOccupancy,
        MaxOccupancy = roomType.MaxOccupancy,
        MaxAdults = roomType.MaxAdults,
        MaxChildren = roomType.MaxChildren,
        BaseRate = roomType.BaseRate,
        DisplayOrder = roomType.DisplayOrder,
        Status = roomType.Status
    };

    private static RoomTypeMasterDto ToDto(RoomTypeMasterDataRow roomType) => new()
    {
        RoomTypeId = roomType.RoomTypeId,
        HotelId = roomType.HotelId,
        RoomTypeCode = roomType.RoomTypeCode,
        RoomTypeName = roomType.RoomTypeName,
        Description = roomType.Description,
        BaseOccupancy = roomType.BaseOccupancy,
        MaxOccupancy = roomType.MaxOccupancy,
        MaxAdults = roomType.MaxAdults,
        MaxChildren = roomType.MaxChildren,
        BaseRate = roomType.BaseRate,
        DisplayOrder = roomType.DisplayOrder,
        Status = roomType.Status
    };

    private static RoomPhotoDto ToDto(RoomMediaAsset photo) => new()
    {
        Id = photo.Id,
        RoomId = photo.RoomId,
        HotelId = photo.HotelId,
        AssetType = photo.AssetType,
        FileName = photo.FileName,
        FileUrl = photo.FileUrl,
        FileStoragePath = photo.FileStoragePath,
        ContentType = photo.ContentType,
        FileSizeInBytes = photo.FileSizeInBytes,
        AltText = photo.AltText,
        DisplayOrder = photo.DisplayOrder,
        IsPrimary = photo.IsPrimary,
        Status = photo.Status,
        CreatedOnUtc = photo.CreatedOnUtc,
        ModifiedOnUtc = photo.ModifiedOnUtc
    };

    private static RoomAmenityMappingDto ToDto(RoomAmenity roomAmenity) => new()
    {
        Id = roomAmenity.Id,
        AmenityId = roomAmenity.AmenityId,
        AmenityCode = roomAmenity.Amenity.AmenityCode,
        Name = roomAmenity.Amenity.Name,
        AmenityCategoryId = roomAmenity.Amenity.AmenityCategoryId,
        AmenityCategoryName = roomAmenity.Amenity.AmenityCategory == null ? null : roomAmenity.Amenity.AmenityCategory.CategoryName,
        AmenityLevel = roomAmenity.Amenity.AmenityLevel,
        Icon = roomAmenity.Amenity.Icon,
        IsAvailable = roomAmenity.IsAvailable,
        IsFree = roomAmenity.IsFree,
        ChargeAmount = roomAmenity.ChargeAmount,
        Description = roomAmenity.Description,
        DisplayOrder = 0,
        Status = roomAmenity.Status
    };

    private static RoomStatusChangeResultDto ToStatusChangeDto(Room room, RoomAssignmentEligibilityDto eligibility) => new()
    {
        RoomId = room.RoomId,
        HotelId = room.HotelId ?? Guid.Empty,
        RoomNumber = room.RoomNumber,
        OccupancyStatus = room.OccupancyStatus,
        HousekeepingStatus = room.HousekeepingStatus,
        MaintenanceStatus = room.MaintenanceStatus,
        OperationalStatus = room.OperationalStatus,
        IsAvailableForBooking = room.IsAvailableForBooking,
        IsAssignmentEligible = eligibility.CanAssign,
        AssignmentEligibilityReason = eligibility.Reason
    };

    private static RoomMasterDto ToDto(Room room) => new()
    {
        RoomId = room.RoomId,
        HotelId = room.HotelId!.Value,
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
        Remarks = room.Remarks
    };

    private static RoomMasterDto ToDto(RoomMasterDataRow room) => new()
    {
        RoomId = room.RoomId,
        HotelId = room.HotelId,
        HotelName = room.HotelName,
        BuildingId = room.BuildingId,
        BuildingName = room.BuildingName,
        FloorId = room.FloorId,
        FloorName = room.FloorName,
        RoomTypeId = room.RoomTypeId,
        RoomTypeName = room.RoomTypeName,
        RoomNumber = room.RoomNumber,
        RoomName = room.RoomName,
        RoomDisplayName = room.RoomDisplayName,
        RoomDescription = room.RoomDescription,
        BedTypeId = room.BedTypeId,
        BedTypeName = room.BedTypeName,
        RoomViewTypeId = room.RoomViewTypeId,
        RoomViewTypeName = room.RoomViewTypeName,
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
        Remarks = room.Remarks
    };
}

internal sealed record RoomValidationContext(
    Hotel Hotel,
    Building Building,
    Floor Floor,
    RoomType RoomType,
    BedType? BedType,
    RoomViewType? RoomViewType);

internal sealed record BulkRoomGenerationPlan(
    IReadOnlyList<BulkRoomCreateItemCommand> Rooms,
    RoomStatusValues Statuses);

internal sealed record RoomImportResolvedContext(
    Hotel Hotel,
    Building Building,
    Floor Floor,
    RoomType RoomType,
    BedType? BedType,
    RoomViewType? RoomViewType);

internal sealed record ImportRowValidation(
    string Status,
    string? Message,
    Guid? HotelId);

internal sealed record RoomStatusInventorySnapshot(
    Guid RoomId,
    Guid RoomTypeId,
    string OperationalStatus,
    string MaintenanceStatus,
    bool IsAvailableForBooking);

internal sealed record ParsedRoomImportRow(
    int RowNumber,
    string? HotelCode,
    string? BuildingCode,
    string? FloorCode,
    string? RoomTypeCode,
    string? RoomNumber,
    string? RoomName,
    string? BedTypeCode,
    string? RoomViewTypeCode,
    string? PhoneExtension,
    string? SmokingAllowed,
    string? ExtraBedAllowed,
    string? OccupancyStatus,
    string? HousekeepingStatus,
    string? MaintenanceStatus,
    string? OperationalStatus,
    string? IsAvailableForBooking,
    string? Remarks);

internal sealed record RoomStatusValues(
    string OccupancyStatus,
    string HousekeepingStatus,
    string MaintenanceStatus,
    string OperationalStatus);

public class RoomSetupValidationException : Exception
{
    public RoomSetupValidationException(Dictionary<string, string[]> errors, string message) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }

    public static RoomSetupValidationException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}

public sealed class RoomSetupConflictException : RoomSetupValidationException
{
    private RoomSetupConflictException(Dictionary<string, string[]> errors, string message) : base(errors, message) { }

    public static new RoomSetupConflictException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}
