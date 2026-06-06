using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IFinanceCashBankService
{
    Task<IReadOnlyList<CashBankLedgerEntryDto>> ListAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default);
}

public sealed class FinanceCashBankService : IFinanceCashBankService
{
    private readonly IFinanceRepository _repository;

    public FinanceCashBankService(IFinanceRepository repository) => _repository = repository;

    public async Task<IReadOnlyList<CashBankLedgerEntryDto>> ListAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default) =>
        (await _repository.ListCashBankLedgerAsync(query, cancellationToken)).Select(Map).ToList();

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
