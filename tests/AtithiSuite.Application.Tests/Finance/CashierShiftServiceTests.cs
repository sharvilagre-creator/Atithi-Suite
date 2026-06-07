using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Application.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Finance;

public sealed class CashierShiftServiceTests
{
    [Fact]
    public async Task OpenCloseApproveShift_TracksVarianceAndFinalStatus()
    {
        var repository = new FinanceRepositoryStub();
        var service = new CashierShiftService(repository);
        var hotelId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var open = await service.OpenAsync(new OpenCashierShiftRequest { HotelId = hotelId, UserId = userId, OpeningCashAmount = 100 }, userId);
        var closed = await service.CloseAsync(open.CashierShiftSessionId, new CloseCashierShiftRequest { CountedCashAmount = 90, Remarks = "Short" }, userId);
        var approved = await service.ApproveAsync(open.CashierShiftSessionId, "Approved by manager", userId);

        Assert.Equal(-10, closed.VarianceAmount);
        Assert.Equal("Approved", approved.ShiftStatus);
    }

    [Fact]
    public async Task Open_RejectsSecondOpenShiftForSameCashierOutlet()
    {
        var repository = new FinanceRepositoryStub();
        var service = new CashierShiftService(repository);
        var hotelId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        await service.OpenAsync(new OpenCashierShiftRequest { HotelId = hotelId, UserId = userId, OpeningCashAmount = 100 }, userId);

        await Assert.ThrowsAsync<FinanceConflictException>(() => service.OpenAsync(new OpenCashierShiftRequest { HotelId = hotelId, UserId = userId, OpeningCashAmount = 50 }, userId));
    }

    [Fact]
    public async Task Open_WithPlannedTimes_ReturnsShiftWindowAndGrace()
    {
        var repository = new FinanceRepositoryStub();
        var service = new CashierShiftService(repository, options: Options.Create(new CashierShiftOptions { TimeZoneId = "UTC", DefaultGraceMinutesAfterEnd = 20 }));
        var hotelId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var open = await service.OpenAsync(new OpenCashierShiftRequest
        {
            HotelId = hotelId,
            UserId = userId,
            OpeningCashAmount = 100,
            PlannedStartLocalTime = "09:00",
            PlannedEndLocalTime = "18:00"
        }, userId);

        Assert.Equal("09:00", open.PlannedStartLocalTime);
        Assert.Equal("18:00", open.PlannedEndLocalTime);
        Assert.Equal(20, open.GraceMinutesAfterEnd);
        Assert.NotNull(open.PlannedEndOnUtc);
    }

    [Fact]
    public async Task Open_UsesHotelTimeZoneWhenCalculatingPlannedEndUtc()
    {
        var repository = new FinanceRepositoryStub();
        var hotelId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        repository.HotelTimeZoneCodes[hotelId] = "India Standard Time";
        var service = new CashierShiftService(
            repository,
            options: Options.Create(new CashierShiftOptions { TimeZoneId = "UTC", DefaultGraceMinutesAfterEnd = 20 }),
            timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 5, 25, 19, 0, 0, TimeSpan.Zero)));

        var open = await service.OpenAsync(new OpenCashierShiftRequest
        {
            HotelId = hotelId,
            UserId = userId,
            OpeningCashAmount = 100,
            PlannedStartLocalTime = "00:00",
            PlannedEndLocalTime = "01:00"
        }, userId);

        Assert.Equal(new DateTime(2026, 5, 25, 19, 30, 0, DateTimeKind.Utc), open.PlannedEndOnUtc);
    }

    [Fact]
    public async Task Close_AllowsOverdueShift()
    {
        var repository = new FinanceRepositoryStub();
        var service = new CashierShiftService(repository);
        var hotelId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var open = await service.OpenAsync(new OpenCashierShiftRequest { HotelId = hotelId, UserId = userId, OpeningCashAmount = 100 }, userId);
        repository.CashierShifts.Single().ShiftStatus = "Overdue";

        var closed = await service.CloseAsync(open.CashierShiftSessionId, new CloseCashierShiftRequest { CountedCashAmount = 100 }, userId);

        Assert.Equal("Closed", closed.ShiftStatus);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }
}
