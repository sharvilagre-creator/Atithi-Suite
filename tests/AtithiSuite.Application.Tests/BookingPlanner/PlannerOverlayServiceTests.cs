using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.BookingPlanner;

public sealed class PlannerOverlayServiceTests
{
    private static readonly Guid HotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid ActorId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task GetPlannerOverlaysAsync_RejectsInvalidRange()
    {
        var service = new DemandCalendarService(new StubDemandCalendarRepository());

        var ex = await Assert.ThrowsAsync<DemandCalendarValidationException>(() =>
            service.GetPlannerOverlaysAsync(HotelId, new PlannerOverlayQuery
            {
                FromDate = new DateOnly(2026, 8, 1),
                ToDate = new DateOnly(2026, 11, 1)
            }, ActorId));

        Assert.Contains("dateRange", ex.Errors.Keys);
    }

    [Fact]
    public async Task GetPlannerOverlaysAsync_NormalizesFlagsAndAddsComputedWeekendOverlays()
    {
        var repository = new StubDemandCalendarRepository();
        var service = new DemandCalendarService(repository);

        var response = await service.GetPlannerOverlaysAsync(HotelId, new PlannerOverlayQuery
        {
            FromDate = new DateOnly(2026, 8, 14),
            ToDate = new DateOnly(2026, 8, 17),
            IncludeHolidays = true,
            IncludeSeasons = false,
            IncludeEvents = true,
            IncludeWeekends = true,
            IncludeLongWeekends = true,
            IncludeRateRules = false
        }, ActorId);

        Assert.NotNull(repository.LastCommand);
        Assert.Equal(HotelId, repository.LastCommand!.HotelId);
        Assert.False(repository.LastCommand.IncludeSeasons);
        Assert.Contains(response.Overlays, overlay => overlay.OverlayType == "Weekend");
        Assert.Contains(response.Overlays, overlay => overlay.OverlayType == "LongWeekend");
        Assert.DoesNotContain(response.Overlays, overlay => overlay.OverlayType == "Season");
    }

    [Fact]
    public async Task GetPlannerOverlaysAsync_FetchesHolidaySourcesForLongWeekendWhenHolidayOverlayIsHidden()
    {
        var repository = new StubDemandCalendarRepository();
        var service = new DemandCalendarService(repository);

        var response = await service.GetPlannerOverlaysAsync(HotelId, new PlannerOverlayQuery
        {
            FromDate = new DateOnly(2026, 8, 14),
            ToDate = new DateOnly(2026, 8, 17),
            IncludeHolidays = false,
            IncludeSeasons = false,
            IncludeEvents = false,
            IncludeWeekends = false,
            IncludeLongWeekends = true,
            IncludeRateRules = false
        }, ActorId);

        Assert.NotNull(repository.LastCommand);
        Assert.True(repository.LastCommand!.IncludeHolidays);
        Assert.True(repository.LastCommand.IncludeEvents);
        Assert.Contains(response.Overlays, overlay => overlay.OverlayType == "LongWeekend");
        Assert.DoesNotContain(response.Overlays, overlay => overlay.OverlayType == "Holiday");
        Assert.DoesNotContain(response.Overlays, overlay => overlay.OverlayType == "Event");
    }

    private sealed class StubDemandCalendarRepository : IDemandCalendarRepository
    {
        public PlannerOverlayCommand? LastCommand { get; private set; }

        public Task<IReadOnlyList<PlannerOverlayRecord>> GetPlannerOverlaysAsync(PlannerOverlayCommand command, CancellationToken cancellationToken = default)
        {
            LastCommand = command;
            IReadOnlyList<PlannerOverlayRecord> rows =
            [
                new PlannerOverlayRecord
                {
                    OverlayId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                    Date = new DateOnly(2026, 8, 14),
                    OverlayType = "Holiday",
                    Title = "Friday Festival",
                    HolidayType = "ReligiousFestival",
                    DemandLevel = "High",
                    DisplayColor = "#FFF3CD",
                    Priority = 240,
                    IsRateImpact = true
                },
                new PlannerOverlayRecord
                {
                    OverlayId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                    FromDate = new DateOnly(2026, 8, 10),
                    ToDate = new DateOnly(2026, 8, 20),
                    OverlayType = "Season",
                    Title = "Festival Season",
                    SeasonType = "FestivalSeason",
                    DemandLevel = "Peak",
                    DisplayColor = "#F8D7DA",
                    Priority = 400,
                    IsRateImpact = true,
                    MinimumStay = 2,
                    RateRuleSummary = "Suggested rate only"
                }
            ];

            return Task.FromResult(rows);
        }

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
        public Task<IReadOnlyList<SeasonRecord>> ListSeasonsAsync(SeasonListCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<SeasonRecord?> GetSeasonAsync(Guid seasonId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> SeasonCodeExistsAsync(Guid hotelId, string seasonCode, Guid? exceptSeasonId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<SeasonRecord> CreateSeasonAsync(UpsertSeasonCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> UpdateSeasonAsync(Guid seasonId, UpsertSeasonCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteSeasonAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<SeasonDateRangeRecord>> ListSeasonDateRangesAsync(Guid seasonId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<SeasonDateRangeRecord?> GetSeasonDateRangeAsync(Guid seasonDateRangeId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<SeasonDateRangeRecord> CreateSeasonDateRangeAsync(UpsertSeasonDateRangeCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> UpdateSeasonDateRangeAsync(Guid seasonDateRangeId, UpsertSeasonDateRangeCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteSeasonDateRangeAsync(Guid hotelId, Guid seasonDateRangeId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<SeasonRateRuleRecord>> ListSeasonRateRulesAsync(Guid seasonId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<SeasonRateRuleRecord?> GetSeasonRateRuleAsync(Guid seasonRateRuleId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<SeasonRateRuleRecord> CreateSeasonRateRuleAsync(UpsertSeasonRateRuleCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> UpdateSeasonRateRuleAsync(Guid seasonRateRuleId, UpsertSeasonRateRuleCommand command, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DeleteSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> UpdateSeasonRateRuleApprovalStatusAsync(Guid hotelId, Guid seasonRateRuleId, string approvalStatus, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> ApplyApprovedSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
