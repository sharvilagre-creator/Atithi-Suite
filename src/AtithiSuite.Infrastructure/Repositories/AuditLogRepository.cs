using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;
using ProductionAuditLogQuery = AtithiSuite.Core.Entities.AuditLogQuery;
using ProductionAuditLogRecord = AtithiSuite.Core.Entities.AuditLogRecord;
using ProductionPagedResult = AtithiSuite.Core.Entities.PagedResult<AtithiSuite.Core.Entities.AuditLogRecord>;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly IDbConnectionFactory _db;

    public AuditLogRepository(IDbConnectionFactory db) => _db = db;

    public async Task<Guid> InsertAsync(ProductionAuditLogRecord record, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<Guid>(new CommandDefinition(
            "dbo.sp_System_Audit_Insert",
            new
            {
                record.HotelId,
                record.UserId,
                record.CustomerAccountId,
                record.EntityName,
                record.EntityId,
                record.ActionType,
                record.OldValueJson,
                record.NewValueJson,
                record.IpAddress,
                record.UserAgent,
                record.TraceId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<ProductionPagedResult> ListAsync(ProductionAuditLogQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<ProductionAuditLogRecord>(new CommandDefinition(
            "dbo.sp_System_Audit_List",
            new
            {
                query.HotelId,
                query.UserId,
                query.CustomerAccountId,
                query.EntityName,
                query.EntityId,
                query.ActionType,
                query.FromUtc,
                query.ToUtc,
                query.Search,
                PageNumber = NormalizePage(query.PageNumber),
                PageSize = NormalizePageSize(query.PageSize)
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return ToPaged(rows, query.PageNumber, query.PageSize);
    }

    public async Task<ProductionAuditLogRecord?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ProductionAuditLogRecord>(new CommandDefinition(
            "dbo.sp_System_Audit_Get",
            new { Id = id },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    private static ProductionPagedResult ToPaged(IReadOnlyList<ProductionAuditLogRecord> rows, int pageNumber, int pageSize) => new()
    {
        Items = rows,
        TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0,
        PageNumber = NormalizePage(pageNumber),
        PageSize = NormalizePageSize(pageSize)
    };

    private static int NormalizePage(int pageNumber) => pageNumber < 1 ? 1 : pageNumber;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
}
