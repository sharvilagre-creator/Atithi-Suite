using AtithiSuite.Application.Caching;
using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface IRoomBlockService
{
    Task<RoomBlockListResponse> GetBlocksAsync(Guid hotelId, RoomBlockListQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<RoomMaintenanceBlockDto>> CreateBlockAsync(Guid roomId, CreateRoomBlockRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<RoomMaintenanceBlockDto>> ReleaseBlockAsync(Guid blockId, ReleaseRoomBlockRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<RoomMaintenanceBlockDto>> CancelBlockAsync(Guid blockId, ReleaseRoomBlockRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class RoomBlockService : IRoomBlockService
{
    private static readonly HashSet<string> BlockTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "OutOfService", "OutOfOrder", "Maintenance", "Renovation", "DeepCleaning", "OwnerBlocked"
    };

    private static readonly HashSet<string> BlockStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Active", "Released", "Cancelled", "Expired"
    };

    private readonly IRoomBlockRepository _repository;
    private readonly IIdentityAccessRepository _identityRepository;
    private readonly ILogger<RoomBlockService> _logger;
    private readonly IAuditLogService? _auditLogService;
    private readonly IOtaAriSyncService? _otaAriSyncService;

    public RoomBlockService(
        IRoomBlockRepository repository,
        IIdentityAccessRepository identityRepository,
        ILogger<RoomBlockService> logger,
        IAuditLogService? auditLogService = null,
        IOtaAriSyncService? otaAriSyncService = null)
    {
        _repository = repository;
        _identityRepository = identityRepository;
        _logger = logger;
        _auditLogService = auditLogService;
        _otaAriSyncService = otaAriSyncService;
    }

    public async Task<RoomBlockListResponse> GetBlocksAsync(Guid hotelId, RoomBlockListQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        HousekeepingService.ValidateOptional("blockType", query.BlockType, BlockTypes, errors);
        HousekeepingService.ValidateOptional("blockStatus", query.BlockStatus, BlockStatuses, errors);
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.ToDate.Value <= query.FromDate.Value)
        {
            errors["toDate"] = ["To date must be after from date."];
        }

        HousekeepingService.ThrowIfInvalid("Room block query is invalid.", errors);
        await EnsureHotelAccessAsync(actorId, hotelId, cancellationToken);

        var pageNumber = HousekeepingService.Page(query.PageNumber);
        var pageSize = HousekeepingService.PageSize(query.PageSize);
        var result = await _repository.GetBlocksAsync(new RoomBlockListCommand
        {
            HotelId = hotelId,
            LanguageCode = HousekeepingService.CurrentLanguageCode(),
            RoomNumber = HousekeepingService.NormalizeOptional(query.RoomNumber),
            BlockType = HousekeepingService.NormalizeOptional(query.BlockType),
            BlockStatus = HousekeepingService.NormalizeOptional(query.BlockStatus),
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            MaintenanceRequestId = query.MaintenanceRequestId,
            PageNumber = pageNumber,
            PageSize = pageSize
        }, cancellationToken);

        return new RoomBlockListResponse
        {
            HotelId = result.HotelId,
            Items = result.Items.Select(MapBlock).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<HousekeepingApiResponse<RoomMaintenanceBlockDto>> CreateBlockAsync(Guid roomId, CreateRoomBlockRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        _ = CacheSafety.AuthoritativeSourceMessage("RoomBlock.CreateBlockAsync");
        var errors = new Dictionary<string, string[]>();
        if (roomId == Guid.Empty) errors["roomId"] = ["Room is required."];
        if (request.HotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        HousekeepingService.ValidateRequired("blockType", request.BlockType, BlockTypes, errors);
        if (string.IsNullOrWhiteSpace(request.Reason)) errors["reason"] = ["Reason is required."];
        if (request.ToDate <= request.FromDate) errors["toDate"] = ["To date must be after from date."];
        var rowVersion = HousekeepingService.DecodeRowVersion(request.RoomRowVersion, "roomRowVersion", errors, required: false);
        HousekeepingService.ThrowIfInvalid("Room block request is invalid.", errors);
        await EnsureHotelAccessAsync(actorId, request.HotelId, cancellationToken);

        var result = await _repository.CreateBlockAsync(new CreateRoomBlockCommand
        {
            HotelId = request.HotelId,
            LanguageCode = HousekeepingService.CurrentLanguageCode(),
            RoomId = roomId,
            MaintenanceRequestId = request.MaintenanceRequestId,
            BlockType = HousekeepingService.Normalize(request.BlockType, "OutOfService"),
            Reason = HousekeepingService.Normalize(request.Reason),
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            FromDateTime = request.FromDateTime,
            ToDateTime = request.ToDateTime,
            Description = HousekeepingService.NormalizeOptional(request.Description),
            RoomRowVersion = rowVersion,
            ActorUserId = actorId
        }, cancellationToken);

        var response = CreatedOrNotFound(result, "Room blocked.");
        var block = response.Data ?? throw new HousekeepingNotFoundException("Room block was not found.");
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomMaintenanceBlock", AuditLogWriter.Create, actorId, request.HotelId, block.Id, newValue: block, cancellationToken: cancellationToken);
        await QueueOtaSyncQuietlyAsync(request.HotelId, "RoomBlockCreate", block.Id, actorId, cancellationToken);
        return response;
    }

    public Task<HousekeepingApiResponse<RoomMaintenanceBlockDto>> ReleaseBlockAsync(Guid blockId, ReleaseRoomBlockRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunActionAsync(blockId, request, actorId, "Room block released.", _repository.ReleaseBlockAsync, cancellationToken);

    public Task<HousekeepingApiResponse<RoomMaintenanceBlockDto>> CancelBlockAsync(Guid blockId, ReleaseRoomBlockRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        RunActionAsync(blockId, request, actorId, "Room block cancelled.", _repository.CancelBlockAsync, cancellationToken);

    private async Task<HousekeepingApiResponse<RoomMaintenanceBlockDto>> RunActionAsync(
        Guid blockId,
        ReleaseRoomBlockRequest request,
        Guid actorId,
        string message,
        Func<RoomBlockActionCommand, CancellationToken, Task<RoomMaintenanceBlockResult?>> action,
        CancellationToken cancellationToken)
    {
        _ = CacheSafety.AuthoritativeSourceMessage("RoomBlock.RunActionAsync");
        var errors = blockId == Guid.Empty
            ? HousekeepingService.Error("blockId", "Room block is required.")
            : new Dictionary<string, string[]>();
        var rowVersion = HousekeepingService.DecodeRowVersion(request.BlockRowVersion, "blockRowVersion", errors, required: false);
        HousekeepingService.ThrowIfInvalid("Room block action is invalid.", errors);
        await EnsureBlockAccessAsync(blockId, actorId, cancellationToken);

        var result = await action(new RoomBlockActionCommand
        {
            BlockId = blockId,
            LanguageCode = HousekeepingService.CurrentLanguageCode(),
            BlockRowVersion = rowVersion,
            ActorUserId = actorId,
            ReleaseRemarks = HousekeepingService.NormalizeOptional(request.ReleaseRemarks),
            Remarks = HousekeepingService.NormalizeOptional(request.Remarks)
        }, cancellationToken);

        var response = CreatedOrNotFound(result, message);
        var block = response.Data ?? throw new HousekeepingNotFoundException("Room block was not found.");
        await AuditLogWriter.WriteAsync(_auditLogService, "RoomMaintenanceBlock", AuditLogWriter.StatusChange, actorId, block.HotelId, blockId, newValue: new
        {
            block.Id,
            block.BlockStatus,
            request.ReleaseRemarks,
            request.Remarks
        }, cancellationToken: cancellationToken);
        await QueueOtaSyncQuietlyAsync(block.HotelId, message.Contains("released", StringComparison.OrdinalIgnoreCase) ? "RoomBlockRelease" : "RoomBlockCancel", blockId, actorId, cancellationToken);
        return response;
    }

    private HousekeepingApiResponse<RoomMaintenanceBlockDto> CreatedOrNotFound(RoomMaintenanceBlockResult? result, string message)
    {
        if (result is null)
        {
            throw new HousekeepingNotFoundException("Room block was not found.");
        }

        _logger.LogInformation("Room block {BlockId} changed to {Status}", result.Id, result.BlockStatus);
        return new HousekeepingApiResponse<RoomMaintenanceBlockDto> { Message = message, Data = MapBlock(result) };
    }

    private async Task EnsureBlockAccessAsync(Guid blockId, Guid actorId, CancellationToken cancellationToken)
    {
        var access = await _repository.GetBlockAccessAsync(blockId, cancellationToken)
            ?? throw new HousekeepingNotFoundException("Room block was not found.");

        await EnsureHotelAccessAsync(actorId, access.HotelId, cancellationToken);
    }

    private async Task EnsureHotelAccessAsync(Guid actorId, Guid hotelId, CancellationToken cancellationToken)
    {
        if (actorId == Guid.Empty)
            throw new UnauthorizedAccessException("A signed-in user is required.");

        var context = await _identityRepository.GetContextAsync(actorId, cancellationToken)
            ?? throw new UnauthorizedAccessException("A signed-in user is required.");
        if (context.Roles.Any(role => role.RoleCode.Equals("SUPER_ADMIN", StringComparison.OrdinalIgnoreCase))) return;

        if (await _identityRepository.HasHotelAccessAsync(actorId, hotelId, cancellationToken))
        {
            return;
        }

        throw new UnauthorizedAccessException("You do not have access to this hotel.");
    }

    private static RoomMaintenanceBlockDto MapBlock(RoomMaintenanceBlockResult block) => new()
    {
        Id = block.Id,
        HotelId = block.HotelId,
        RoomId = block.RoomId,
        RoomNumber = block.RoomNumber,
        RoomTypeName = block.RoomTypeName,
        MaintenanceRequestId = block.MaintenanceRequestId,
        BlockType = block.BlockType,
        Reason = block.Reason,
        FromDate = block.FromDate,
        ToDate = block.ToDate,
        FromDateTime = block.FromDateTime,
        ToDateTime = block.ToDateTime,
        Description = block.Description,
        BlockStatus = block.BlockStatus,
        ReleasedOnUtc = block.ReleasedOnUtc,
        ReleasedBy = block.ReleasedBy,
        ReleaseRemarks = block.ReleaseRemarks,
        RowVersion = HousekeepingService.EncodeRowVersion(block.RowVersion),
        Actions = HousekeepingService.MapActions(block.Actions)
    };

    private async Task QueueOtaSyncQuietlyAsync(Guid hotelId, string relatedEntityType, Guid relatedEntityId, Guid actorId, CancellationToken cancellationToken)
    {
        if (_otaAriSyncService is null)
        {
            return;
        }

        try
        {
            await _otaAriSyncService.QueuePostCommitAriSyncAsync(hotelId, relatedEntityType, relatedEntityId, actorId, cancellationToken);
        }
        catch
        {
            // Room-block workflows should not fail after commit because an OTA queue hook is unavailable.
        }
    }
}
