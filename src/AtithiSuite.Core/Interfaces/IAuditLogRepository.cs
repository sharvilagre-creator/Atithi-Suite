namespace AtithiSuite.Core.Interfaces;

public interface IAuditLogRepository
{
    Task<Guid> InsertAsync(AtithiSuite.Core.Entities.AuditLogRecord record, CancellationToken cancellationToken = default);
    Task<AtithiSuite.Core.Entities.PagedResult<AtithiSuite.Core.Entities.AuditLogRecord>> ListAsync(AtithiSuite.Core.Entities.AuditLogQuery query, CancellationToken cancellationToken = default);
    Task<AtithiSuite.Core.Entities.AuditLogRecord?> GetAsync(Guid id, CancellationToken cancellationToken = default);
}
