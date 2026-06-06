using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IFinanceReceivableService
{
    Task<IReadOnlyList<ReceivableEntryDto>> ListAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReceivableAgeingBucketDto>> GetAgeingAsync(Guid hotelId, DateOnly asOfDate, CancellationToken cancellationToken = default);
}

public sealed class FinanceReceivableService : IFinanceReceivableService
{
    private readonly IFinanceRepository _repository;

    public FinanceReceivableService(IFinanceRepository repository) => _repository = repository;

    public async Task<IReadOnlyList<ReceivableEntryDto>> ListAsync(FinanceLedgerQuery query, CancellationToken cancellationToken = default) =>
        (await _repository.ListReceivablesAsync(query, cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<ReceivableAgeingBucketDto>> GetAgeingAsync(Guid hotelId, DateOnly asOfDate, CancellationToken cancellationToken = default)
    {
        var rows = await _repository.ListReceivablesAsync(new FinanceLedgerQuery { HotelId = hotelId, Status = "Open", AsOfDate = asOfDate }, cancellationToken);
        return rows
            .GroupBy(row => Bucket(row.DueDate ?? row.DocumentDate, asOfDate))
            .Select(group => new ReceivableAgeingBucketDto
            {
                Bucket = group.Key,
                BalanceAmount = group.Sum(row => row.BalanceAmount),
                DocumentCount = group.Count()
            })
            .OrderBy(row => BucketOrder(row.Bucket))
            .ToList();
    }

    private static string Bucket(DateOnly dueDate, DateOnly asOfDate)
    {
        var days = Math.Max(0, asOfDate.DayNumber - dueDate.DayNumber);
        return days switch
        {
            <= 7 => "0-7",
            <= 15 => "8-15",
            <= 30 => "16-30",
            <= 60 => "31-60",
            _ => "60+"
        };
    }

    private static int BucketOrder(string bucket) => bucket switch
    {
        "0-7" => 1,
        "8-15" => 2,
        "16-30" => 3,
        "31-60" => 4,
        _ => 5
    };

    private static ReceivableEntryDto Map(ReceivableEntryRecord record) => new()
    {
        ReceivableEntryId = record.ReceivableEntryId,
        HotelId = record.HotelId,
        PartyType = record.PartyType,
        PartyNameSnapshot = record.PartyNameSnapshot,
        DocumentNumber = record.DocumentNumber,
        DocumentDate = record.DocumentDate,
        DueDate = record.DueDate,
        DebitAmount = record.DebitAmount,
        CreditAmount = record.CreditAmount,
        BalanceAmount = record.BalanceAmount,
        ReceivableStatus = record.ReceivableStatus
    };
}
