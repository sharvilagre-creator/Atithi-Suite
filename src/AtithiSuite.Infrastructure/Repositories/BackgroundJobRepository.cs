using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class BackgroundJobRepository : IBackgroundJobRepository
{
    private readonly IDbConnectionFactory _db;

    public BackgroundJobRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<BackgroundJobDefinitionRecord>> ListDefinitionsAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = await connection.QueryAsync<BackgroundJobDefinitionRecord>(new CommandDefinition(
            "dbo.sp_System_BackgroundJobs_List",
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<PagedResult<BackgroundJobRunRecord>> ListRunsAsync(BackgroundJobRunQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<BackgroundJobRunRecord>(new CommandDefinition(
            "dbo.sp_System_BackgroundJobRuns_List",
            new
            {
                query.JobName,
                query.Status,
                query.FromUtc,
                query.ToUtc,
                PageNumber = NormalizePage(query.PageNumber),
                PageSize = NormalizePageSize(query.PageSize)
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<BackgroundJobRunRecord>
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0,
            PageNumber = NormalizePage(query.PageNumber),
            PageSize = NormalizePageSize(query.PageSize)
        };
    }

    public async Task<BackgroundJobRunRecord?> CreateRunAsync(BackgroundJobRunRecord run, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<BackgroundJobRunRecord>(new CommandDefinition(
            "dbo.sp_System_BackgroundJobRun_Create",
            new
            {
                run.JobName,
                run.TriggerType,
                run.TriggeredByUserId,
                run.ScheduledForUtc,
                run.Status,
                run.ErrorMessage,
                run.TraceId,
                run.ParentRunId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<BackgroundJobRunRecord?> EnqueueScheduledRunAsync(BackgroundJobScheduleRunCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<BackgroundJobRunRecord>(new CommandDefinition(
            "dbo.sp_System_BackgroundJobRun_EnqueueScheduled",
            new
            {
                command.JobName,
                command.UtcNow,
                command.ScheduledForUtc,
                command.NextRunOnUtc,
                command.MinimumIntervalSeconds,
                command.TraceId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<BackgroundJobRunRecord?> ClaimNextQueuedRunAsync(BackgroundJobClaimCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<BackgroundJobRunRecord>(new CommandDefinition(
            "dbo.sp_System_BackgroundJobRun_ClaimNext",
            new { command.WorkerId, command.UtcNow, command.LeaseSeconds },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<BackgroundJobRunRecord?> HeartbeatRunAsync(BackgroundJobHeartbeatCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<BackgroundJobRunRecord>(new CommandDefinition(
            "dbo.sp_System_BackgroundJobRun_Heartbeat",
            new { command.RunId, command.WorkerId, command.UtcNow, command.LeaseSeconds },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<int> MarkStaleRunningAsync(BackgroundJobStaleRunCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "dbo.sp_System_BackgroundJobRuns_MarkStale",
            new { command.UtcNow, command.StaleAfterSeconds },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<BackgroundJobRunRecord?> CompleteRunAsync(Guid runId, string status, string? errorMessage, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<BackgroundJobRunRecord>(new CommandDefinition(
            "dbo.sp_System_BackgroundJobRun_Complete",
            new { Id = runId, Status = status, ErrorMessage = errorMessage },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<BackgroundJobDefinitionRecord?> SetEnabledAsync(string jobName, bool isEnabled, Guid actorId, string? reason, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        var rows = (await connection.QueryAsync<BackgroundJobDefinitionRecord>(new CommandDefinition(
            "dbo.sp_System_BackgroundJob_SetEnabled",
            new { JobName = jobName, IsEnabled = isEnabled, ActorUserId = actorId, Reason = reason },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).ToList();

        return rows.FirstOrDefault(row => row.JobName.Equals(jobName, StringComparison.OrdinalIgnoreCase));
    }

    public async Task UpdateHeartbeatAsync(string jobName, string status, string? message, CancellationToken cancellationToken = default)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_System_BackgroundJobHeartbeat_Upsert",
            new { JobName = jobName, Status = status, Message = message },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    private static int NormalizePage(int pageNumber) => pageNumber < 1 ? 1 : pageNumber;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
}
