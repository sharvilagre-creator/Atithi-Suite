using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class FinancePeriodServiceTests
{
    [Fact]
    public async Task LockAndReopenAccountingPeriod_UpdatePeriodStatus()
    {
        var repository = new FinanceRepositoryStub();
        var service = new FinanceSetupService(repository);
        var hotelId = Guid.NewGuid();
        var fiscalYear = await service.SaveFiscalYearAsync(new SaveFiscalYearRequest
        {
            HotelId = hotelId,
            FiscalYearCode = "FY26",
            FiscalYearName = "FY 2026",
            StartDate = new DateOnly(2026, 4, 1),
            EndDate = new DateOnly(2027, 3, 31),
            IsCurrent = true
        }, Guid.NewGuid());
        var period = await service.SaveAccountingPeriodAsync(new SaveAccountingPeriodRequest
        {
            HotelId = hotelId,
            FiscalYearId = fiscalYear.FiscalYearId,
            PeriodCode = "APR26",
            PeriodName = "April 2026",
            StartDate = new DateOnly(2026, 4, 1),
            EndDate = new DateOnly(2026, 4, 30),
            PeriodStatus = "Open"
        }, Guid.NewGuid());

        var locked = await service.LockAccountingPeriodAsync(period.AccountingPeriodId, Guid.NewGuid(), "Month close");
        var reopened = await service.ReopenAccountingPeriodAsync(period.AccountingPeriodId, Guid.NewGuid(), "Audit adjustment");

        Assert.Equal("Locked", locked.PeriodStatus);
        Assert.Equal("Open", reopened.PeriodStatus);
    }

    [Fact]
    public async Task SaveAccountingPeriod_RejectsOverlappingPeriod()
    {
        var repository = new FinanceRepositoryStub();
        var service = new FinanceSetupService(repository);
        var hotelId = Guid.NewGuid();
        var fiscalYearId = Guid.NewGuid();
        repository.AccountingPeriods.Add(new()
        {
            AccountingPeriodId = Guid.NewGuid(),
            FiscalYearId = fiscalYearId,
            HotelId = hotelId,
            PeriodCode = "APR",
            PeriodName = "April",
            StartDate = new DateOnly(2026, 4, 1),
            EndDate = new DateOnly(2026, 4, 30),
            PeriodStatus = "Open"
        });

        await Assert.ThrowsAsync<FinanceConflictException>(() => service.SaveAccountingPeriodAsync(new SaveAccountingPeriodRequest
        {
            HotelId = hotelId,
            FiscalYearId = fiscalYearId,
            PeriodCode = "APR2",
            PeriodName = "April overlap",
            StartDate = new DateOnly(2026, 4, 15),
            EndDate = new DateOnly(2026, 5, 15),
            PeriodStatus = "Open"
        }, Guid.NewGuid()));
    }
}
