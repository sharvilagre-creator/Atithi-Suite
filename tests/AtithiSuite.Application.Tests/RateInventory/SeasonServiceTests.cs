using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.RateInventory;

public sealed class SeasonServiceTests
{
    private static readonly Guid ActorId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid HotelId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public async Task CreateSeasonAsync_NormalizesCodeAndRejectsDuplicateHotelCode()
    {
        var repository = new SeasonDemandCalendarRepository();
        repository.Seasons.Add(new SeasonRecord
        {
            SeasonId = Guid.NewGuid(),
            HotelId = HotelId,
            SeasonCode = "DIWALI_PEAK",
            SeasonName = "Diwali Peak",
            SeasonType = "FestivalSeason",
            DemandLevel = "Peak",
            Status = "Active"
        });
        var service = new DemandCalendarService(repository);

        var duplicate = await Assert.ThrowsAsync<DemandCalendarValidationException>(() =>
            service.CreateSeasonAsync(HotelId, new UpsertSeasonRequest
            {
                SeasonCode = "diwali_peak",
                SeasonName = "Duplicate",
                SeasonType = "FestivalSeason",
                DemandLevel = "Peak"
            }, ActorId));

        Assert.Contains("seasonCode", duplicate.Errors.Keys);

        var created = await service.CreateSeasonAsync(HotelId, new UpsertSeasonRequest
        {
            SeasonCode = "year_end_peak",
            SeasonName = "Year End Peak",
            SeasonType = "peakseason",
            DemandLevel = "peak",
            IsRateImpact = true,
            Status = "active"
        }, ActorId);

        Assert.Equal("YEAR_END_PEAK", created.SeasonCode);
        Assert.Equal("PeakSeason", created.SeasonType);
        Assert.Equal("Peak", created.DemandLevel);
        Assert.Equal("Active", created.Status);
    }

    [Fact]
    public async Task CreateSeasonDateRangeAsync_ValidatesExclusiveEndDateAndApplicability()
    {
        var repository = new SeasonDemandCalendarRepository();
        var seasonId = repository.AddSeason(HotelId);
        var service = new DemandCalendarService(repository);

        var invalidEnd = await Assert.ThrowsAsync<DemandCalendarValidationException>(() =>
            service.CreateSeasonDateRangeAsync(HotelId, seasonId, new UpsertSeasonDateRangeRequest
            {
                FromDate = new DateOnly(2026, 12, 20),
                ToDate = new DateOnly(2026, 12, 20),
                AppliesToWeekdays = true,
                AppliesToWeekends = true
            }, ActorId));

        Assert.Contains("toDate", invalidEnd.Errors.Keys);

        var invalidApplicability = await Assert.ThrowsAsync<DemandCalendarValidationException>(() =>
            service.CreateSeasonDateRangeAsync(HotelId, seasonId, new UpsertSeasonDateRangeRequest
            {
                FromDate = new DateOnly(2026, 12, 20),
                ToDate = new DateOnly(2027, 1, 5),
                AppliesToWeekdays = false,
                AppliesToWeekends = false
            }, ActorId));

        Assert.Contains("appliesTo", invalidApplicability.Errors.Keys);

        var created = await service.CreateSeasonDateRangeAsync(HotelId, seasonId, new UpsertSeasonDateRangeRequest
        {
            FromDate = new DateOnly(2026, 12, 20),
            ToDate = new DateOnly(2027, 1, 5),
            AppliesToWeekdays = true,
            AppliesToWeekends = false,
            Notes = "Weekday business demand",
            Status = "active"
        }, ActorId);

        Assert.Equal(new DateOnly(2027, 1, 5), created.ToDate);
        Assert.True(created.AppliesToWeekdays);
        Assert.False(created.AppliesToWeekends);
        Assert.Equal("Active", created.Status);
    }
}

internal sealed class SeasonDemandCalendarRepository : IDemandCalendarRepository
{
    public List<SeasonRecord> Seasons { get; } = [];
    public List<SeasonDateRangeRecord> DateRanges { get; } = [];
    public List<SeasonRateRuleRecord> RateRules { get; } = [];
    public int RoomRateCalendarMutationCount { get; private set; }
    public int ApplyAffectedRows { get; set; } = 3;

    public Guid AddSeason(Guid hotelId)
    {
        var id = Guid.NewGuid();
        Seasons.Add(new SeasonRecord
        {
            SeasonId = id,
            HotelId = hotelId,
            SeasonCode = $"SEASON_{Seasons.Count + 1}",
            SeasonName = "Test Season",
            SeasonType = "PeakSeason",
            DemandLevel = "Peak",
            Status = "Active"
        });
        return id;
    }

    public Task<IReadOnlyList<PlannerOverlayRecord>> GetPlannerOverlaysAsync(PlannerOverlayCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<HolidayCalendarRecord>> ListHolidayCalendarsAsync(HolidayCalendarListCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<HolidayCalendarRecord?> GetHolidayCalendarAsync(Guid holidayCalendarId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<bool> HolidayCalendarCodeExistsAsync(string calendarCode, int yearNumber, Guid? exceptHolidayCalendarId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<HolidayCalendarRecord> CreateHolidayCalendarAsync(UpsertHolidayCalendarCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<bool> UpdateHolidayCalendarAsync(Guid holidayCalendarId, UpsertHolidayCalendarCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<bool> DeleteHolidayCalendarAsync(Guid holidayCalendarId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<HolidayCalendarItemRecord>> ListHolidayCalendarItemsAsync(HolidayCalendarItemListCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<HolidayCalendarItemRecord> CreateHolidayCalendarItemAsync(UpsertHolidayCalendarItemCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<bool> UpdateHolidayCalendarItemAsync(Guid holidayCalendarItemId, UpsertHolidayCalendarItemCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<bool> DeleteHolidayCalendarItemAsync(Guid holidayCalendarItemId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<HotelHolidayCalendarMappingRecord>> ListHotelHolidayCalendarMappingsAsync(Guid hotelId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<bool> HotelCalendarMappingExistsAsync(Guid hotelId, Guid holidayCalendarId, Guid? exceptMappingId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<HotelHolidayCalendarMappingRecord> CreateHotelHolidayCalendarMappingAsync(UpsertHotelHolidayCalendarMappingCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<bool> UpdateHotelHolidayCalendarMappingAsync(Guid mappingId, UpsertHotelHolidayCalendarMappingCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<bool> DeleteHotelHolidayCalendarMappingAsync(Guid hotelId, Guid mappingId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<HolidayImportBatchRecord> CreateHolidayImportBatchAsync(CreateHolidayImportBatchCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<IReadOnlyList<SeasonRecord>> ListSeasonsAsync(SeasonListCommand command, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<SeasonRecord>>(Seasons.Where(season =>
            season.HotelId == command.HotelId &&
            (command.Status is null || season.Status == command.Status) &&
            (command.SeasonType is null || season.SeasonType == command.SeasonType)).ToList());

    public Task<SeasonRecord?> GetSeasonAsync(Guid seasonId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Seasons.FirstOrDefault(season => season.SeasonId == seasonId));

    public Task<bool> SeasonCodeExistsAsync(Guid hotelId, string seasonCode, Guid? exceptSeasonId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(Seasons.Any(season =>
            season.HotelId == hotelId &&
            season.SeasonCode == seasonCode &&
            season.SeasonId != exceptSeasonId));

    public Task<SeasonRecord> CreateSeasonAsync(UpsertSeasonCommand command, CancellationToken cancellationToken = default)
    {
        var record = new SeasonRecord
        {
            SeasonId = Guid.NewGuid(),
            HotelId = command.HotelId,
            SeasonCode = command.SeasonCode,
            SeasonName = command.SeasonName,
            SeasonNameLocal = command.SeasonNameLocal,
            SeasonType = command.SeasonType,
            DemandLevel = command.DemandLevel,
            DisplayColor = command.DisplayColor,
            IconName = command.IconName,
            IsRateImpact = command.IsRateImpact,
            Status = command.Status
        };
        Seasons.Add(record);
        return Task.FromResult(record);
    }

    public Task<bool> UpdateSeasonAsync(Guid seasonId, UpsertSeasonCommand command, CancellationToken cancellationToken = default) => Task.FromResult(true);
    public Task<bool> DeleteSeasonAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default) => Task.FromResult(true);

    public Task<IReadOnlyList<SeasonDateRangeRecord>> ListSeasonDateRangesAsync(Guid seasonId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<SeasonDateRangeRecord>>(DateRanges.Where(range => range.SeasonId == seasonId).ToList());

    public Task<SeasonDateRangeRecord?> GetSeasonDateRangeAsync(Guid seasonDateRangeId, CancellationToken cancellationToken = default) =>
        Task.FromResult(DateRanges.FirstOrDefault(range => range.SeasonDateRangeId == seasonDateRangeId));

    public Task<SeasonDateRangeRecord> CreateSeasonDateRangeAsync(UpsertSeasonDateRangeCommand command, CancellationToken cancellationToken = default)
    {
        var record = new SeasonDateRangeRecord
        {
            SeasonDateRangeId = Guid.NewGuid(),
            SeasonId = command.SeasonId,
            FromDate = command.FromDate,
            ToDate = command.ToDate,
            AppliesToWeekdays = command.AppliesToWeekdays,
            AppliesToWeekends = command.AppliesToWeekends,
            Notes = command.Notes,
            Status = command.Status
        };
        DateRanges.Add(record);
        return Task.FromResult(record);
    }

    public Task<bool> UpdateSeasonDateRangeAsync(Guid seasonDateRangeId, UpsertSeasonDateRangeCommand command, CancellationToken cancellationToken = default) => Task.FromResult(true);
    public Task<bool> DeleteSeasonDateRangeAsync(Guid hotelId, Guid seasonDateRangeId, CancellationToken cancellationToken = default) => Task.FromResult(true);

    public Task<IReadOnlyList<SeasonRateRuleRecord>> ListSeasonRateRulesAsync(Guid seasonId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<SeasonRateRuleRecord>>(RateRules.Where(rule => rule.SeasonId == seasonId).ToList());

    public Task<SeasonRateRuleRecord?> GetSeasonRateRuleAsync(Guid seasonRateRuleId, CancellationToken cancellationToken = default) =>
        Task.FromResult(RateRules.FirstOrDefault(rule => rule.SeasonRateRuleId == seasonRateRuleId));

    public Task<SeasonRateRuleRecord> CreateSeasonRateRuleAsync(UpsertSeasonRateRuleCommand command, CancellationToken cancellationToken = default)
    {
        var record = new SeasonRateRuleRecord
        {
            SeasonRateRuleId = Guid.NewGuid(),
            SeasonId = command.SeasonId,
            HotelId = command.HotelId,
            RoomTypeId = command.RoomTypeId,
            RatePlanId = command.RatePlanId,
            AdjustmentType = command.AdjustmentType,
            AdjustmentValue = command.AdjustmentValue,
            MinimumStay = command.MinimumStay,
            MaximumStay = command.MaximumStay,
            StopSell = command.StopSell,
            ClosedToArrival = command.ClosedToArrival,
            ClosedToDeparture = command.ClosedToDeparture,
            ApprovalStatus = "Draft",
            Status = command.Status
        };
        RateRules.Add(record);
        return Task.FromResult(record);
    }

    public Task<bool> UpdateSeasonRateRuleAsync(Guid seasonRateRuleId, UpsertSeasonRateRuleCommand command, CancellationToken cancellationToken = default) => Task.FromResult(true);
    public Task<bool> DeleteSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, CancellationToken cancellationToken = default) => Task.FromResult(true);

    public Task<bool> UpdateSeasonRateRuleApprovalStatusAsync(Guid hotelId, Guid seasonRateRuleId, string approvalStatus, Guid actorId, CancellationToken cancellationToken = default)
    {
        var rule = RateRules.FirstOrDefault(rule => rule.SeasonRateRuleId == seasonRateRuleId);
        if (rule is null) return Task.FromResult(false);
        rule.ApprovalStatus = approvalStatus;
        return Task.FromResult(true);
    }

    public Task<int> ApplyApprovedSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var rule = RateRules.First(rule => rule.SeasonRateRuleId == seasonRateRuleId);
        rule.ApprovalStatus = "Applied";
        RoomRateCalendarMutationCount += ApplyAffectedRows;
        return Task.FromResult(ApplyAffectedRows);
    }
}
