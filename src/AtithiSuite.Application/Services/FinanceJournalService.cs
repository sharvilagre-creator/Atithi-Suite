using System.Text.Json;
using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IFinanceJournalService
{
    Task<FinancePagedResult<JournalEntryDto>> ListJournalsAsync(JournalListQuery query, CancellationToken cancellationToken = default);
    Task<JournalEntryDto?> GetJournalAsync(Guid journalEntryId, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> CreateManualJournalAsync(ManualJournalRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<JournalEntryDto> ReverseJournalAsync(Guid journalEntryId, string reason, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class FinanceJournalService : IFinanceJournalService
{
    private readonly IAccountingPostingRepository _repository;
    private readonly IFinanceRepository _financeRepository;
    private readonly IAuditLogService? _audit;

    public FinanceJournalService(
        IAccountingPostingRepository repository,
        IFinanceRepository financeRepository,
        IAuditLogService? audit = null)
    {
        _repository = repository;
        _financeRepository = financeRepository;
        _audit = audit;
    }

    public async Task<FinancePagedResult<JournalEntryDto>> ListJournalsAsync(JournalListQuery query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListJournalsAsync(query, cancellationToken);
        return new FinancePagedResult<JournalEntryDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<JournalEntryDto?> GetJournalAsync(Guid journalEntryId, CancellationToken cancellationToken = default)
    {
        var record = await _repository.GetJournalAsync(journalEntryId, cancellationToken);
        if (record is null)
        {
            return null;
        }

        var dto = Map(record);
        dto.Lines = (await _repository.ListJournalLinesAsync(journalEntryId, cancellationToken)).Select(Map).ToList();
        return dto;
    }

    public async Task<JournalEntryDto> CreateManualJournalAsync(ManualJournalRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var totalDebit = request.Lines.Sum(line => line.DebitAmount);
        var totalCredit = request.Lines.Sum(line => line.CreditAmount);
        if (totalDebit <= 0 || totalDebit != totalCredit)
        {
            throw new FinanceValidationException("Manual journal must be balanced.", Error("lines", "Total debit must equal total credit."));
        }

        var period = await _financeRepository.GetOpenPeriodAsync(request.HotelId, request.PostingDate, cancellationToken)
            ?? throw new FinanceValidationException("Posting date is outside an open period.", Error("postingDate", "Posting date must fall inside an open accounting period."));
        var accounts = await _financeRepository.ListChartOfAccountsAsync(request.HotelId, cancellationToken: cancellationToken);
        var lines = new List<JournalEntryLineRecord>();
        foreach (var (line, index) in request.Lines.Select((line, index) => (line, index)))
        {
            var account = accounts.FirstOrDefault(item => item.AccountId == line.AccountId);
            if (account is null || !account.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
            {
                throw new FinanceValidationException("Manual journal references inactive account.", Error("accountId", "All journal accounts must be active."));
            }

            if (!account.AllowManualPosting || account.IsControlAccount)
            {
                throw new FinanceValidationException("Manual posting to this account is restricted.", Error("accountId", "Control accounts require a system posting workflow."));
            }

            lines.Add(new JournalEntryLineRecord
            {
                HotelId = request.HotelId,
                LineNumber = index + 1,
                AccountId = line.AccountId,
                DebitAmount = line.DebitAmount,
                CreditAmount = line.CreditAmount,
                Description = line.Description
            });
        }

        var journal = await _repository.CreatePostedJournalAsync(new JournalCreateRecord
        {
            HotelId = request.HotelId,
            JournalType = request.JournalType,
            PostingDate = request.PostingDate,
            AccountingPeriodId = period.AccountingPeriodId,
            Description = request.Description,
            CreatedBy = actorId,
            Lines = lines
        }, cancellationToken);
        await AuditAsync("JournalEntry", journal.JournalEntryId, "finance.journal.manual", null, request, actorId, journal.HotelId, cancellationToken);
        return (await GetJournalAsync(journal.JournalEntryId, cancellationToken))!;
    }

    public async Task<JournalEntryDto> ReverseJournalAsync(Guid journalEntryId, string reason, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new FinanceValidationException("Reversal reason is required.", Error("reason", "Reason is required."));
        }

        var original = await _repository.GetJournalAsync(journalEntryId, cancellationToken)
            ?? throw new FinanceNotFoundException("Journal was not found.");
        if (await _repository.HasReversalAsync(journalEntryId, cancellationToken))
        {
            throw new FinanceConflictException("Journal has already been reversed.");
        }

        var reversal = await _repository.CreateReversalJournalAsync(journalEntryId, reason, actorId, cancellationToken)
            ?? throw new FinanceConflictException("Journal could not be reversed.");
        await AuditAsync("JournalEntry", journalEntryId, "finance.journal.reverse", original, new { reversal, reason }, actorId, original.HotelId, cancellationToken);
        return (await GetJournalAsync(reversal.JournalEntryId, cancellationToken))!;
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

    private static JournalEntryDto Map(JournalEntryRecord record) => new()
    {
        JournalEntryId = record.JournalEntryId,
        HotelId = record.HotelId,
        JournalNumber = record.JournalNumber,
        JournalType = record.JournalType,
        PostingDate = record.PostingDate,
        SourceType = record.SourceType,
        SourceId = record.SourceId,
        SourceDocumentNumber = record.SourceDocumentNumber,
        Description = record.Description,
        TotalDebit = record.TotalDebit,
        TotalCredit = record.TotalCredit,
        JournalStatus = record.JournalStatus
    };

    private static JournalEntryLineDto Map(JournalEntryLineRecord record) => new()
    {
        JournalEntryLineId = record.JournalEntryLineId,
        LineNumber = record.LineNumber,
        AccountId = record.AccountId,
        AccountCode = record.AccountCode,
        AccountName = record.AccountName,
        DebitAmount = record.DebitAmount,
        CreditAmount = record.CreditAmount,
        Description = record.Description
    };

    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };
}
