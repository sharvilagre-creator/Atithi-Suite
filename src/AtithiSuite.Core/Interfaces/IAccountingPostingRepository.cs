using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IAccountingPostingRepository
{
    Task<PagedResult<AccountingPostingQueueRecord>> ListPostingQueueAsync(AccountingPostingQueueQuery query, CancellationToken cancellationToken = default);
    Task<AccountingPostingQueueRecord?> GetPostingQueueAsync(Guid postingQueueId, CancellationToken cancellationToken = default);
    Task<AccountingPostingQueueRecord> UpsertPostingQueueAsync(AccountingPostingQueueRecord record, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AccountingPostingQueueRecord>> ClaimPendingQueueAsync(int batchSize, string workerId, DateTime utcNow, CancellationToken cancellationToken = default);
    Task<AccountingPostingQueueRecord?> MarkQueueStatusAsync(Guid postingQueueId, string status, string? errorCode, string? errorMessage, Guid? journalEntryId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AccountingPostingLogRecord>> ListPostingLogsAsync(Guid? hotelId, Guid? postingQueueId, CancellationToken cancellationToken = default);
    Task AddPostingLogAsync(AccountingPostingLogRecord record, CancellationToken cancellationToken = default);
    Task<SourcePostingSnapshotRecord?> GetSourcePostingSnapshotAsync(Guid hotelId, string sourceType, Guid sourceId, string eventCode, DateOnly? postingDate, CancellationToken cancellationToken = default);
    Task<Guid?> GetPostingQueueHotelIdAsync(Guid postingQueueId, CancellationToken cancellationToken = default);

    Task<PagedResult<JournalEntryRecord>> ListJournalsAsync(JournalListQuery query, CancellationToken cancellationToken = default);
    Task<JournalEntryRecord?> GetJournalAsync(Guid journalEntryId, CancellationToken cancellationToken = default);
    Task<Guid?> GetJournalHotelIdAsync(Guid journalEntryId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JournalEntryLineRecord>> ListJournalLinesAsync(Guid journalEntryId, CancellationToken cancellationToken = default);
    Task<JournalEntryRecord> CreatePostedJournalAsync(JournalCreateRecord record, CancellationToken cancellationToken = default);
    Task<JournalEntryRecord> CreatePostedJournalForQueueAsync(Guid postingQueueId, JournalCreateRecord record, CancellationToken cancellationToken = default);
    Task<JournalEntryRecord?> CreateReversalJournalAsync(Guid journalEntryId, string reason, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> HasReversalAsync(Guid journalEntryId, CancellationToken cancellationToken = default);
    Task UpdateSourcePostingStatusAsync(string sourceType, Guid sourceId, Guid postingQueueId, Guid journalEntryId, CancellationToken cancellationToken = default);
}

public sealed class AccountingPostingQueueQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public string? QueueStatus { get; set; }
    public string? EventCode { get; set; }
    public string? SourceDocumentNumber { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public class AccountingPostingQueueRecord
{
    public Guid AccountingPostingQueueId { get; set; }
    public Guid HotelId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public Guid SourceId { get; set; }
    public string? SourceDocumentNumber { get; set; }
    public DateOnly PostingDate { get; set; }
    public string? PayloadJson { get; set; }
    public byte[]? PayloadHash { get; set; }
    public string QueueStatus { get; set; } = "Pending";
    public int AttemptCount { get; set; }
    public string? LastErrorCode { get; set; }
    public string? LastErrorMessage { get; set; }
    public Guid? JournalEntryId { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class SourcePostingSnapshotRecord
{
    public Guid HotelId { get; set; }
    public Guid SourceId { get; set; }
    public string SourceType { get; set; } = string.Empty;
    public string EventCode { get; set; } = string.Empty;
    public string? SourceDocumentNumber { get; set; }
    public DateOnly PostingDate { get; set; }
    public decimal Amount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal CashBankAmount { get; set; }
    public string? PartyType { get; set; }
    public Guid? PartyId { get; set; }
    public string? PartyName { get; set; }
    public string? PaymentMethod { get; set; }
    public string? ReferenceNumber { get; set; }
}

public sealed class AccountingPostingLogRecord
{
    public Guid AccountingPostingLogId { get; set; }
    public Guid AccountingPostingQueueId { get; set; }
    public Guid HotelId { get; set; }
    public int AttemptNumber { get; set; }
    public string LogStatus { get; set; } = "Started";
    public string? Message { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorDetailsJson { get; set; }
    public DateTime StartedOnUtc { get; set; }
    public DateTime? FinishedOnUtc { get; set; }
    public string? WorkerId { get; set; }
    public Guid? JournalEntryId { get; set; }
}

public sealed class JournalListQuery : PagedQuery
{
    public Guid? HotelId { get; set; }
    public string? JournalType { get; set; }
    public string? JournalStatus { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public class JournalEntryRecord
{
    public Guid JournalEntryId { get; set; }
    public Guid HotelId { get; set; }
    public string JournalNumber { get; set; } = string.Empty;
    public string JournalType { get; set; } = "System";
    public DateOnly PostingDate { get; set; }
    public Guid AccountingPeriodId { get; set; }
    public string? SourceType { get; set; }
    public Guid? SourceId { get; set; }
    public string? SourceDocumentNumber { get; set; }
    public string? Description { get; set; }
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    public string JournalStatus { get; set; } = "Draft";
    public Guid? ReversalOfJournalEntryId { get; set; }
}

public sealed class JournalEntryLineRecord
{
    public Guid JournalEntryLineId { get; set; }
    public Guid JournalEntryId { get; set; }
    public Guid HotelId { get; set; }
    public int LineNumber { get; set; }
    public Guid AccountId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public string? Description { get; set; }
    public string? PartyType { get; set; }
    public Guid? PartyId { get; set; }
    public string? SourceLineType { get; set; }
    public Guid? SourceLineId { get; set; }
    public bool IsReceivableLine { get; set; }
    public bool IsTaxLine { get; set; }
    public bool IsCashBankLine { get; set; }
}

public sealed class JournalCreateRecord
{
    public Guid HotelId { get; set; }
    public string JournalType { get; set; } = "System";
    public DateOnly PostingDate { get; set; }
    public Guid AccountingPeriodId { get; set; }
    public string? SourceType { get; set; }
    public Guid? SourceId { get; set; }
    public string? SourceDocumentNumber { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid CreatedBy { get; set; }
    public Guid? ReversalOfJournalEntryId { get; set; }
    public IReadOnlyList<JournalEntryLineRecord> Lines { get; set; } = Array.Empty<JournalEntryLineRecord>();
}
