using System.Text.Json;
using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IBankReconciliationService
{
    Task<IReadOnlyList<BankReconciliationLineDto>> ListAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BankReconciliationLineDto>> ImportAsync(BankReconciliationImportRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BankReconciliationLineDto> MatchAsync(Guid lineId, BankMatchRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<BankReconciliationLineDto> IgnoreAsync(Guid lineId, string reason, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CashBankLedgerEntryDto>> CandidatesAsync(Guid hotelId, Guid bankAccountId, decimal amount, DateOnly statementDate, CancellationToken cancellationToken = default);
}

public sealed class BankReconciliationService : IBankReconciliationService
{
    private readonly IFinanceRepository _repository;
    private readonly IAuditLogService? _audit;

    public BankReconciliationService(IFinanceRepository repository, IAuditLogService? audit = null)
    {
        _repository = repository;
        _audit = audit;
    }

    public async Task<IReadOnlyList<BankReconciliationLineDto>> ListAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default) =>
        (await _repository.ListBankReconciliationLinesAsync(query, cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<BankReconciliationLineDto>> ImportAsync(BankReconciliationImportRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var created = await _repository.ImportBankReconciliationLinesAsync(new BankReconciliationImportCommand
        {
            HotelId = request.HotelId,
            BankAccountId = request.BankAccountId,
            ActorId = actorId,
            Lines = request.Lines.Select(line => new BankReconciliationImportLineRecord
            {
                StatementDate = line.StatementDate,
                BankReferenceNumber = line.BankReferenceNumber,
                Description = line.Description,
                DebitAmount = line.DebitAmount,
                CreditAmount = line.CreditAmount
            }).ToList()
        }, cancellationToken);

        var matched = new List<BankReconciliationLineRecord>();
        foreach (var line in created)
        {
            var amount = line.DebitAmount > 0 ? line.DebitAmount : line.CreditAmount;
            var candidates = await _repository.ListReconciliationCandidatesAsync(line.HotelId, line.BankAccountId, amount, line.StatementDate, cancellationToken);
            var referenceMatch = candidates.FirstOrDefault(candidate =>
                !string.IsNullOrWhiteSpace(line.BankReferenceNumber) &&
                string.Equals(candidate.ReferenceNumber, line.BankReferenceNumber, StringComparison.OrdinalIgnoreCase));
            if (referenceMatch is not null)
            {
                matched.Add(await _repository.MatchBankReconciliationLineAsync(new BankReconciliationMatchCommand
                {
                    LineId = line.BankReconciliationLineId,
                    CashBankLedgerEntryId = referenceMatch.CashBankLedgerEntryId,
                    MatchStatus = "Matched",
                    Reason = "Auto-matched by reference, amount, and date tolerance.",
                    ActorId = actorId
                }, cancellationToken) ?? line);
            }
            else
            {
                matched.Add(line);
            }
        }

        await AuditAsync("BankReconciliationLine", request.BankAccountId, "finance.bank-recon.import", null, request, actorId, request.HotelId, cancellationToken);
        return matched.Select(Map).ToList();
    }

    public async Task<BankReconciliationLineDto> MatchAsync(Guid lineId, BankMatchRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new FinanceValidationException("Match reason is required.", new() { ["reason"] = ["Reason is required."] });
        }

        var line = await _repository.GetBankReconciliationLineAsync(lineId, cancellationToken)
            ?? throw new FinanceNotFoundException("Bank reconciliation line was not found.");
        if (!line.MatchStatus.Equals("Unmatched", StringComparison.OrdinalIgnoreCase))
        {
            throw new FinanceConflictException("Bank reconciliation line is already matched or ignored.");
        }

        var ledger = await _repository.GetCashBankLedgerEntryAsync(request.CashBankLedgerEntryId, cancellationToken)
            ?? throw new FinanceNotFoundException("Cash/bank ledger entry was not found.");
        if (ledger.HotelId != line.HotelId || ledger.BankAccountId != line.BankAccountId)
        {
            throw new FinanceValidationException("Ledger entry does not belong to the same hotel and bank account.", new() { ["cashBankLedgerEntryId"] = ["Ledger entry must match the reconciliation line hotel and bank account."] });
        }

        if (!ledger.ReconciliationStatus.Equals("Unreconciled", StringComparison.OrdinalIgnoreCase))
        {
            throw new FinanceConflictException("Cash/bank ledger entry is already reconciled.");
        }

        var statementAmount = line.DebitAmount > 0 ? line.DebitAmount : line.CreditAmount;
        var ledgerAmount = ledger.DebitAmount > 0 ? ledger.DebitAmount : ledger.CreditAmount;
        if (statementAmount != ledgerAmount)
        {
            throw new FinanceValidationException("Ledger entry amount does not match the bank statement line.", new() { ["cashBankLedgerEntryId"] = ["Amount must match the selected statement line."] });
        }

        if (Math.Abs(line.StatementDate.DayNumber - ledger.TransactionDate.DayNumber) > 3)
        {
            throw new FinanceValidationException("Ledger entry date is outside the reconciliation tolerance.", new() { ["cashBankLedgerEntryId"] = ["Transaction date must be within three days of the statement date."] });
        }

        var saved = await _repository.MatchBankReconciliationLineAsync(new BankReconciliationMatchCommand
        {
            LineId = lineId,
            CashBankLedgerEntryId = request.CashBankLedgerEntryId,
            MatchStatus = "ManuallyMatched",
            Reason = request.Reason,
            ActorId = actorId
        }, cancellationToken) ?? throw new FinanceConflictException("Bank reconciliation match could not be saved because the line or ledger entry changed.");
        await AuditAsync("BankReconciliationLine", lineId, "finance.bank-recon.match", line, request, actorId, saved.HotelId, cancellationToken);
        return Map(saved);
    }

    public async Task<BankReconciliationLineDto> IgnoreAsync(Guid lineId, string reason, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new FinanceValidationException("Ignore reason is required.", new() { ["reason"] = ["Reason is required."] });
        }

        var line = await _repository.GetBankReconciliationLineAsync(lineId, cancellationToken)
            ?? throw new FinanceNotFoundException("Bank reconciliation line was not found.");
        if (!line.MatchStatus.Equals("Unmatched", StringComparison.OrdinalIgnoreCase))
        {
            throw new FinanceConflictException("Only unmatched bank reconciliation lines can be ignored.");
        }

        var saved = await _repository.IgnoreBankReconciliationLineAsync(lineId, reason, actorId, cancellationToken)
            ?? throw new FinanceNotFoundException("Bank reconciliation line was not found.");
        await AuditAsync("BankReconciliationLine", lineId, "finance.bank-recon.ignore", line, new { reason }, actorId, saved.HotelId, cancellationToken);
        return Map(saved);
    }

    public async Task<IReadOnlyList<CashBankLedgerEntryDto>> CandidatesAsync(Guid hotelId, Guid bankAccountId, decimal amount, DateOnly statementDate, CancellationToken cancellationToken = default) =>
        (await _repository.ListReconciliationCandidatesAsync(hotelId, bankAccountId, amount, statementDate, cancellationToken)).Select(Map).ToList();

    private async Task AuditAsync(string entity, Guid id, string action, object? oldValue, object? newValue, Guid actorId, Guid? hotelId, CancellationToken cancellationToken)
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
            EntityId = id.ToString(),
            ActionType = action,
            OldValueJson = oldValue is null ? null : JsonSerializer.Serialize(oldValue),
            NewValueJson = newValue is null ? null : JsonSerializer.Serialize(newValue)
        }, cancellationToken);
    }

    private static BankReconciliationLineDto Map(BankReconciliationLineRecord record) => new()
    {
        BankReconciliationLineId = record.BankReconciliationLineId,
        HotelId = record.HotelId,
        BankAccountId = record.BankAccountId,
        StatementDate = record.StatementDate,
        BankReferenceNumber = record.BankReferenceNumber,
        Description = record.Description,
        DebitAmount = record.DebitAmount,
        CreditAmount = record.CreditAmount,
        MatchedCashBankLedgerEntryId = record.MatchedCashBankLedgerEntryId,
        MatchStatus = record.MatchStatus
    };

    private static CashBankLedgerEntryDto Map(CashBankLedgerEntryRecord record) => new()
    {
        CashBankLedgerEntryId = record.CashBankLedgerEntryId,
        HotelId = record.HotelId,
        AccountId = record.AccountId,
        BankAccountId = record.BankAccountId,
        PaymentMethod = record.PaymentMethod,
        TransactionDate = record.TransactionDate,
        ReferenceNumber = record.ReferenceNumber,
        DebitAmount = record.DebitAmount,
        CreditAmount = record.CreditAmount,
        ReconciliationStatus = record.ReconciliationStatus
    };
}
