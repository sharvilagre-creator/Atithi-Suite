using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IAccountingPostingService
{
    Task<FinancePagedResult<PostingQueueItemDto>> ListQueueAsync(AccountingPostingQueueQuery query, CancellationToken cancellationToken = default);
    Task<PostingQueueItemDto?> GetQueueItemAsync(Guid postingQueueId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PostingLogDto>> ListLogsAsync(Guid? hotelId, Guid? postingQueueId, CancellationToken cancellationToken = default);
    Task<PostingQueueItemDto> QueueSourceAsync(SourcePostingRequest request, Guid actorId, bool processNow = true, CancellationToken cancellationToken = default);
    Task<PostingQueueItemDto> QueueInvoiceAsync(Guid hotelId, Guid invoiceId, Guid actorId, DateOnly? postingDate = null, CancellationToken cancellationToken = default);
    Task<PostingQueueItemDto> QueuePaymentAsync(Guid hotelId, Guid paymentId, Guid actorId, DateOnly? postingDate = null, CancellationToken cancellationToken = default);
    Task<PostingQueueItemDto> QueueRefundAsync(Guid hotelId, Guid refundId, Guid actorId, DateOnly? postingDate = null, CancellationToken cancellationToken = default);
    Task<PostingQueueItemDto> RetryAsync(Guid postingQueueId, Guid actorId, CancellationToken cancellationToken = default);
    Task<PostingQueueItemDto> ProcessQueueItemAsync(Guid postingQueueId, Guid actorId, string workerId = "manual", CancellationToken cancellationToken = default);
    Task<int> ProcessPendingAsync(int batchSize, string workerId, CancellationToken cancellationToken = default);
}

public sealed class AccountingPostingService : IAccountingPostingService
{
    private readonly IAccountingPostingRepository _repository;
    private readonly IFinanceRepository _financeRepository;
    private readonly IAuditLogService? _audit;
    private readonly TimeProvider _timeProvider;
    private readonly INotificationEventPublisher? _notificationPublisher;

    public AccountingPostingService(
        IAccountingPostingRepository repository,
        IFinanceRepository financeRepository,
        IAuditLogService? audit = null,
        TimeProvider? timeProvider = null,
        INotificationEventPublisher? notificationPublisher = null)
    {
        _repository = repository;
        _financeRepository = financeRepository;
        _audit = audit;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _notificationPublisher = notificationPublisher;
    }

    public async Task<FinancePagedResult<PostingQueueItemDto>> ListQueueAsync(AccountingPostingQueueQuery query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListPostingQueueAsync(query, cancellationToken);
        return new FinancePagedResult<PostingQueueItemDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<PostingQueueItemDto?> GetQueueItemAsync(Guid postingQueueId, CancellationToken cancellationToken = default)
    {
        var row = await _repository.GetPostingQueueAsync(postingQueueId, cancellationToken);
        return row is null ? null : Map(row);
    }

    public async Task<IReadOnlyList<PostingLogDto>> ListLogsAsync(Guid? hotelId, Guid? postingQueueId, CancellationToken cancellationToken = default) =>
        (await _repository.ListPostingLogsAsync(hotelId, postingQueueId, cancellationToken)).Select(Map).ToList();

    public async Task<PostingQueueItemDto> QueueSourceAsync(SourcePostingRequest request, Guid actorId, bool processNow = true, CancellationToken cancellationToken = default)
    {
        var payloadJson = JsonSerializer.Serialize(request);
        var row = await _repository.UpsertPostingQueueAsync(new AccountingPostingQueueRecord
        {
            HotelId = request.HotelId,
            EventCode = request.EventCode.Trim(),
            SourceType = request.SourceType.Trim(),
            SourceId = request.SourceId,
            SourceDocumentNumber = request.SourceDocumentNumber,
            PostingDate = request.PostingDate,
            PayloadJson = payloadJson,
            PayloadHash = Sha256(payloadJson),
            QueueStatus = "Pending"
        }, actorId, cancellationToken);

        if (!row.AccountingPostingQueueId.Equals(Guid.Empty) && row.QueueStatus.Equals("Posted", StringComparison.OrdinalIgnoreCase))
        {
            await AddLogAsync(row, "Duplicate", "Source document is already posted.", actorId, "duplicate", cancellationToken);
            return Map(row);
        }

        await AddLogAsync(row, "Started", "Posting queue item created.", actorId, null, cancellationToken);
        await AuditAsync("AccountingPostingQueue", row.AccountingPostingQueueId, "finance.posting.queue", null, request, actorId, row.HotelId, cancellationToken);
        return processNow ? await ProcessQueueItemAsync(row.AccountingPostingQueueId, actorId, "inline", cancellationToken) : Map(row);
    }

    public async Task<PostingQueueItemDto> QueueInvoiceAsync(Guid hotelId, Guid invoiceId, Guid actorId, DateOnly? postingDate = null, CancellationToken cancellationToken = default) =>
        await QueueLoadedSourceAsync(hotelId, invoiceId, "Invoice", "CHECKOUT_INVOICE_POSTED", actorId, postingDate, cancellationToken);

    public async Task<PostingQueueItemDto> QueuePaymentAsync(Guid hotelId, Guid paymentId, Guid actorId, DateOnly? postingDate = null, CancellationToken cancellationToken = default) =>
        await QueueLoadedSourceAsync(hotelId, paymentId, "Payment", "PAYMENT_COLLECTED", actorId, postingDate, cancellationToken);

    public async Task<PostingQueueItemDto> QueueRefundAsync(Guid hotelId, Guid refundId, Guid actorId, DateOnly? postingDate = null, CancellationToken cancellationToken = default) =>
        await QueueLoadedSourceAsync(hotelId, refundId, "Refund", "REFUND_PROCESSED", actorId, postingDate, cancellationToken);

    public async Task<PostingQueueItemDto> RetryAsync(Guid postingQueueId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var row = await _repository.GetPostingQueueAsync(postingQueueId, cancellationToken)
            ?? throw new FinanceNotFoundException("Posting queue item was not found.");
        if (row.QueueStatus.Equals("Posted", StringComparison.OrdinalIgnoreCase))
        {
            throw new FinanceConflictException("Posted queue items cannot be retried.");
        }

        await _repository.MarkQueueStatusAsync(postingQueueId, "Pending", null, null, null, cancellationToken);
        await AddLogAsync(row, "Started", "Posting retry requested.", actorId, "retry", cancellationToken);
        await AuditAsync("AccountingPostingQueue", postingQueueId, "finance.posting.retry", null, row, actorId, row.HotelId, cancellationToken);
        return await ProcessQueueItemAsync(postingQueueId, actorId, "retry", cancellationToken);
    }

    public async Task<PostingQueueItemDto> ProcessQueueItemAsync(Guid postingQueueId, Guid actorId, string workerId = "manual", CancellationToken cancellationToken = default)
    {
        var row = await _repository.GetPostingQueueAsync(postingQueueId, cancellationToken)
            ?? throw new FinanceNotFoundException("Posting queue item was not found.");

        if (row.QueueStatus.Equals("Posted", StringComparison.OrdinalIgnoreCase) && row.JournalEntryId.HasValue)
        {
            await AddLogAsync(row, "Duplicate", "Queue item was already posted.", actorId, workerId, cancellationToken);
            return Map(row);
        }

        try
        {
            var source = await DeserializeSourceAsync(row, cancellationToken);
            var rule = await _financeRepository.GetActivePostingRuleAsync(row.HotelId, row.EventCode, cancellationToken)
                ?? throw new FinanceValidationException("No active posting rule exists for this event.", Error("eventCode", "No active posting rule exists."));
            var ruleLines = await _financeRepository.ListPostingRuleLinesAsync(rule.PostingRuleId, cancellationToken);
            var openPeriod = await _financeRepository.GetOpenPeriodAsync(row.HotelId, row.PostingDate, cancellationToken)
                ?? throw new FinanceValidationException("Posting date is outside an open accounting period.", Error("postingDate", "Posting date must fall inside an open accounting period."));
            var accounts = await _financeRepository.ListChartOfAccountsAsync(row.HotelId, cancellationToken: cancellationToken);
            var journalLines = new List<JournalEntryLineRecord>();
            foreach (var line in ruleLines.Where(item => item.Status.Equals("Active", StringComparison.OrdinalIgnoreCase)).OrderBy(item => item.LineNumber))
            {
                var account = accounts.FirstOrDefault(item => item.AccountId == line.AccountId);
                if (account is null || !account.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
                {
                    throw new FinanceValidationException("Posting rule references an inactive account.", Error("accountId", $"Line {line.LineNumber} account is inactive or missing."));
                }

                var amount = ResolveAmount(source, line.AmountSource);
                journalLines.Add(new JournalEntryLineRecord
                {
                    HotelId = row.HotelId,
                    LineNumber = line.LineNumber,
                    AccountId = line.AccountId,
                    DebitAmount = line.DebitCredit.Equals("Debit", StringComparison.OrdinalIgnoreCase) ? amount : 0,
                    CreditAmount = line.DebitCredit.Equals("Credit", StringComparison.OrdinalIgnoreCase) ? amount : 0,
                    Description = FillTemplate(line.DescriptionTemplate, row, source),
                    PartyType = source.PartyType,
                    PartyId = source.PartyId,
                    SourceLineType = source.PaymentMethod,
                    IsReceivableLine = line.IsReceivableLine,
                    IsCashBankLine = line.IsCashBankLine,
                    IsTaxLine = line.IsTaxLine
                });
            }

            var totalDebit = journalLines.Sum(line => line.DebitAmount);
            var totalCredit = journalLines.Sum(line => line.CreditAmount);
            if (totalDebit <= 0 || totalDebit != totalCredit)
            {
                throw new FinanceValidationException("Posting rule produced an unbalanced journal.", Error("lines", $"Debit {totalDebit} must equal credit {totalCredit}."));
            }

            var journal = await _repository.CreatePostedJournalForQueueAsync(row.AccountingPostingQueueId, new JournalCreateRecord
            {
                HotelId = row.HotelId,
                JournalType = "System",
                PostingDate = row.PostingDate,
                AccountingPeriodId = openPeriod.AccountingPeriodId,
                SourceType = row.SourceType,
                SourceId = row.SourceId,
                SourceDocumentNumber = row.SourceDocumentNumber,
                Description = $"{row.EventCode} {row.SourceDocumentNumber}".Trim(),
                CreatedBy = actorId,
                Lines = journalLines
            }, cancellationToken);

            var posted = await _repository.GetPostingQueueAsync(row.AccountingPostingQueueId, cancellationToken) ?? row;
            await AddLogAsync(posted, "Succeeded", "Posting created a balanced journal and ledger entries.", actorId, workerId, cancellationToken, journal.JournalEntryId);
            await AuditAsync("JournalEntry", journal.JournalEntryId, "finance.posting.success", null, journal, actorId, row.HotelId, cancellationToken);
            return Map(posted);
        }
        catch (FinanceValidationException ex)
        {
            var failed = await _repository.MarkQueueStatusAsync(row.AccountingPostingQueueId, "Failed", "FINANCE_POSTING_VALIDATION", ex.Message, null, cancellationToken) ?? row;
            await AddLogAsync(failed, "Failed", ex.Message, actorId, workerId, cancellationToken);
            await AuditAsync("AccountingPostingQueue", row.AccountingPostingQueueId, "finance.posting.failure", null, new { ex.Message, ex.Errors }, actorId, row.HotelId, cancellationToken);
            await PublishPostingFailureNotificationAsync(failed, actorId, ex.Message, cancellationToken);
            return Map(failed);
        }
    }

    public async Task<int> ProcessPendingAsync(int batchSize, string workerId, CancellationToken cancellationToken = default)
    {
        var claimed = await _repository.ClaimPendingQueueAsync(batchSize, workerId, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        foreach (var row in claimed)
        {
            await ProcessQueueItemAsync(row.AccountingPostingQueueId, Guid.Empty, workerId, cancellationToken);
        }
        return claimed.Count;
    }

    private async Task AddLogAsync(AccountingPostingQueueRecord row, string status, string message, Guid actorId, string? workerId, CancellationToken cancellationToken, Guid? journalEntryId = null)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _repository.AddPostingLogAsync(new AccountingPostingLogRecord
        {
            AccountingPostingQueueId = row.AccountingPostingQueueId,
            HotelId = row.HotelId,
            AttemptNumber = Math.Max(1, row.AttemptCount + 1),
            LogStatus = status,
            Message = message,
            ErrorCode = status.Equals("Failed", StringComparison.OrdinalIgnoreCase) ? "FINANCE_POSTING_FAILED" : null,
            StartedOnUtc = nowUtc,
            FinishedOnUtc = nowUtc,
            WorkerId = workerId,
            JournalEntryId = journalEntryId
        }, cancellationToken);
    }

    private async Task AuditAsync(string entity, Guid entityId, string action, object? oldValue, object? newValue, Guid actorId, Guid? hotelId, CancellationToken cancellationToken)
    {
        if (_audit is null)
        {
            return;
        }

        await _audit.WriteAsync(new AuditLogWriteRequest
        {
            HotelId = hotelId,
            UserId = actorId,
            EntityName = entity,
            EntityId = entityId.ToString(),
            ActionType = action,
            OldValueJson = oldValue is null ? null : JsonSerializer.Serialize(oldValue),
            NewValueJson = newValue is null ? null : JsonSerializer.Serialize(newValue)
        }, cancellationToken);
    }

    private async Task PublishPostingFailureNotificationAsync(
        AccountingPostingQueueRecord row,
        Guid actorId,
        string message,
        CancellationToken cancellationToken)
    {
        if (_notificationPublisher is null)
        {
            return;
        }

        await _notificationPublisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = "ACCOUNTING_POSTING_FAILED",
            HotelId = row.HotelId,
            Channel = "InApp",
            RecipientType = actorId == Guid.Empty ? "Role" : "User",
            RecipientAddress = actorId == Guid.Empty ? "finance-operations" : null,
            RecipientName = actorId == Guid.Empty ? "Finance operations" : null,
            RecipientUserId = actorId == Guid.Empty ? null : actorId,
            Subject = "Accounting posting failed",
            Body = $"Posting failed for {row.SourceDocumentNumber ?? row.SourceType}.",
            RelatedEntityType = "AccountingPostingQueue",
            RelatedEntityId = row.AccountingPostingQueueId,
            Priority = "High",
            Severity = "Critical",
            DeepLink = $"/admin/finance/accounting-posting/{row.AccountingPostingQueueId:D}",
            ActorId = actorId == Guid.Empty ? null : actorId,
            IdempotencyKey = $"accounting-posting-failed:{row.AccountingPostingQueueId:N}:{actorId:N}".ToLowerInvariant(),
            Variables = new Dictionary<string, string?>
            {
                ["DocumentNumber"] = row.SourceDocumentNumber,
                ["ErrorMessage"] = message
            }
        }, cancellationToken);
    }

    private async Task<PostingQueueItemDto> QueueLoadedSourceAsync(
        Guid hotelId,
        Guid sourceId,
        string sourceType,
        string eventCode,
        Guid actorId,
        DateOnly? postingDate,
        CancellationToken cancellationToken)
    {
        var snapshot = await _repository.GetSourcePostingSnapshotAsync(hotelId, sourceType, sourceId, eventCode, postingDate, cancellationToken)
            ?? throw new FinanceNotFoundException($"{sourceType} source document was not found.");
        return await QueueSourceAsync(Map(snapshot), actorId, true, cancellationToken);
    }

    private async Task<SourcePostingRequest> DeserializeSourceAsync(AccountingPostingQueueRecord row, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(row.PayloadJson))
        {
            var source = JsonSerializer.Deserialize<SourcePostingRequest>(row.PayloadJson);
            if (source is not null)
            {
                return source;
            }
        }

        var snapshot = await _repository.GetSourcePostingSnapshotAsync(row.HotelId, row.SourceType, row.SourceId, row.EventCode, row.PostingDate, cancellationToken);
        if (snapshot is not null)
        {
            return Map(snapshot);
        }

        throw new FinanceValidationException("Source posting snapshot was not found.", Error("sourceId", "Source snapshot is required for accounting posting."));
    }

    private static SourcePostingRequest Map(SourcePostingSnapshotRecord snapshot) => new()
    {
        HotelId = snapshot.HotelId,
        SourceId = snapshot.SourceId,
        SourceType = snapshot.SourceType,
        EventCode = snapshot.EventCode,
        SourceDocumentNumber = snapshot.SourceDocumentNumber,
        PostingDate = snapshot.PostingDate,
        Amount = snapshot.Amount,
        TaxableAmount = snapshot.TaxableAmount,
        TaxAmount = snapshot.TaxAmount,
        CashBankAmount = snapshot.CashBankAmount,
        PartyType = snapshot.PartyType,
        PartyId = snapshot.PartyId,
        PartyName = snapshot.PartyName,
        PaymentMethod = snapshot.PaymentMethod,
        ReferenceNumber = snapshot.ReferenceNumber
    };

    private static decimal ResolveAmount(SourcePostingRequest source, string amountSource)
    {
        return amountSource.Trim().ToLowerInvariant() switch
        {
            "amount" or "total" or "gross" or "invoice.total" or "payment.amount" or "refund.amount" => source.Amount,
            "taxable" or "taxableamount" or "invoice.taxable" => source.TaxableAmount,
            "tax" or "taxamount" or "gst" or "invoice.tax" => source.TaxAmount,
            "cash" or "bank" or "cashbank" or "cashbankamount" => source.CashBankAmount <= 0 ? source.Amount : source.CashBankAmount,
            _ => source.Amount
        };
    }

    private static string? FillTemplate(string? template, AccountingPostingQueueRecord row, SourcePostingRequest source)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            return row.SourceDocumentNumber;
        }

        return template
            .Replace("{sourceDocumentNumber}", row.SourceDocumentNumber ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{eventCode}", row.EventCode, StringComparison.OrdinalIgnoreCase)
            .Replace("{paymentMethod}", source.PaymentMethod ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    private static byte[] Sha256(string value)
    {
        return SHA256.HashData(Encoding.UTF8.GetBytes(value));
    }

    private static PostingQueueItemDto Map(AccountingPostingQueueRecord record) => new()
    {
        AccountingPostingQueueId = record.AccountingPostingQueueId,
        HotelId = record.HotelId,
        EventCode = record.EventCode,
        SourceType = record.SourceType,
        SourceId = record.SourceId,
        SourceDocumentNumber = record.SourceDocumentNumber,
        PostingDate = record.PostingDate,
        QueueStatus = record.QueueStatus,
        AttemptCount = record.AttemptCount,
        LastErrorCode = record.LastErrorCode,
        LastErrorMessage = record.LastErrorMessage,
        JournalEntryId = record.JournalEntryId,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static PostingLogDto Map(AccountingPostingLogRecord record) => new()
    {
        AccountingPostingLogId = record.AccountingPostingLogId,
        AccountingPostingQueueId = record.AccountingPostingQueueId,
        HotelId = record.HotelId,
        AttemptNumber = record.AttemptNumber,
        LogStatus = record.LogStatus,
        Message = record.Message,
        ErrorCode = record.ErrorCode,
        StartedOnUtc = record.StartedOnUtc,
        FinishedOnUtc = record.FinishedOnUtc,
        JournalEntryId = record.JournalEntryId
    };

    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };
}
