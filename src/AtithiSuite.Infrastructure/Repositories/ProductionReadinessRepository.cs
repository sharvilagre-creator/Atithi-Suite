using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class ProductionReadinessRepository : IProductionReadinessRepository
{
    private readonly IDbConnectionFactory _db;

    public ProductionReadinessRepository(IDbConnectionFactory db) => _db = db;

    public async Task<Guid> InsertApiErrorLogAsync(ApiErrorLogRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<Guid>(new CommandDefinition(
            "dbo.sp_System_ApiError_Insert",
            new
            {
                record.TraceId,
                record.UserId,
                record.CustomerAccountId,
                record.HotelId,
                record.RequestPath,
                record.HttpMethod,
                record.StatusCode,
                record.ElapsedMs,
                record.ErrorCode,
                record.ErrorMessage,
                record.ExceptionType,
                record.Exception
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<ApiErrorLogRecord>> ListApiErrorLogsAsync(ApiErrorLogQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<ApiErrorLogRecord>(new CommandDefinition(
            "dbo.sp_System_ApiError_List",
            new
            {
                query.HotelId,
                query.StatusCode,
                query.ErrorCode,
                query.TraceId,
                query.FromUtc,
                query.ToUtc,
                query.Path,
                PageNumber = NormalizePage(query.PageNumber),
                PageSize = NormalizePageSize(query.PageSize)
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<ApiErrorLogRecord>
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0,
            PageNumber = NormalizePage(query.PageNumber),
            PageSize = NormalizePageSize(query.PageSize)
        };
    }

    public async Task<ApiErrorLogRecord?> GetApiErrorLogAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ApiErrorLogRecord>(new CommandDefinition(
            "dbo.sp_System_ApiError_Get",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<Guid> InsertSupportOperationAsync(SupportOperationLogRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<Guid>(new CommandDefinition(
            "dbo.sp_System_SupportOperation_Insert",
            new
            {
                record.OperationType,
                record.HotelId,
                record.EntityName,
                record.EntityId,
                record.RequestedByUserId,
                record.Reason,
                record.Status,
                record.ResultJson,
                record.TraceId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<SupportOperationLogRecord>> ListSupportOperationsAsync(PagedQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<SupportOperationLogRecord>(new CommandDefinition(
            "dbo.sp_System_SupportOperation_List",
            new
            {
                PageNumber = NormalizePage(query.PageNumber),
                PageSize = NormalizePageSize(query.PageSize)
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<SupportOperationLogRecord>
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0,
            PageNumber = NormalizePage(query.PageNumber),
            PageSize = NormalizePageSize(query.PageSize)
        };
    }

    public async Task<IdempotencyRecord?> TryCreateIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<IdempotencyRecord>(new CommandDefinition(
            "dbo.sp_System_Idempotency_TryCreate",
            new
            {
                record.Scope,
                record.IdempotencyKey,
                record.HotelId,
                record.RequestHash,
                record.LockedUntilUtc
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IdempotencyRecord?> GetIdempotencyRecordAsync(string scope, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<IdempotencyRecord>(new CommandDefinition(
            "dbo.sp_System_Idempotency_Get",
            new { Scope = scope, IdempotencyKey = idempotencyKey },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IdempotencyRecord?> CompleteIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<IdempotencyRecord>(new CommandDefinition(
            "dbo.sp_System_Idempotency_Complete",
            new { Scope = scope, IdempotencyKey = idempotencyKey, ResponseJson = responseJson },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IdempotencyRecord?> FailIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<IdempotencyRecord>(new CommandDefinition(
            "dbo.sp_System_Idempotency_Fail",
            new { Scope = scope, IdempotencyKey = idempotencyKey, ResponseJson = responseJson },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<DatabaseCleanupResult> RunDatabaseCleanupAsync(DatabaseCleanupCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QueryFirstAsync<DatabaseCleanupResult>(new CommandDefinition(
            "dbo.sp_System_DatabaseCleanup_Run",
            command,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<FileAssetRecord>> ListFileAssetsAsync(FileAssetQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<FileAssetRecord>(new CommandDefinition(
            "dbo.sp_System_FileAssets_List",
            new
            {
                query.HotelId,
                query.Visibility,
                query.FileCategory,
                PageNumber = NormalizePage(query.PageNumber),
                PageSize = NormalizePageSize(query.PageSize)
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<FileAssetRecord>
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0,
            PageNumber = NormalizePage(query.PageNumber),
            PageSize = NormalizePageSize(query.PageSize)
        };
    }

    public async Task<FileAssetRecord?> GetFileAssetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<FileAssetRecord>(new CommandDefinition(
            "dbo.sp_System_FileAsset_Get",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<ReadinessChecklistRunRecord>> ListReadinessChecklistRunsAsync(ReadinessChecklistRunQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<ReadinessChecklistRunRecord>(new CommandDefinition(
            "dbo.sp_System_ReadinessChecklistRuns_List",
            new
            {
                query.EnvironmentName,
                query.ChecklistType,
                query.Status
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<ReadinessChecklistItemRecord>> ListReadinessChecklistItemsAsync(Guid runId, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<ReadinessChecklistItemRecord>(new CommandDefinition(
            "dbo.sp_System_ReadinessChecklistItems_List",
            new { RunId = runId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<ReadinessChecklistRunRecord?> CreateReadinessChecklistRunAsync(ReadinessChecklistCreateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ReadinessChecklistRunRecord>(new CommandDefinition(
            "dbo.sp_System_ReadinessChecklistRun_Create",
            new
            {
                command.EnvironmentName,
                command.ChecklistType,
                command.StartedByUserId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<ReadinessChecklistItemRecord?> UpdateReadinessChecklistItemAsync(ReadinessChecklistItemUpdateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ReadinessChecklistItemRecord>(new CommandDefinition(
            "dbo.sp_System_ReadinessChecklistItem_Update",
            new
            {
                command.RunId,
                command.ItemId,
                command.Status,
                command.EvidenceUrl,
                command.Notes,
                command.UpdatedByUserId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<ReadinessChecklistRunRecord?> ApproveReadinessChecklistRunAsync(ReadinessChecklistApprovalCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ReadinessChecklistRunRecord>(new CommandDefinition(
            "dbo.sp_System_ReadinessChecklistRun_Approve",
            new
            {
                command.RunId,
                command.ApprovedByUserId,
                command.Notes
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    private static int NormalizePage(int pageNumber) => pageNumber < 1 ? 1 : pageNumber;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
}
