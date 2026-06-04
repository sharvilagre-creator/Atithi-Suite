using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.Application.Tests.RateInventory;

public sealed class HolidayCalendarServiceTests
{
    private static readonly Guid ActorId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid HotelId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public async Task CreateHolidayCalendarAsync_NormalizesCodeAndRejectsDuplicateYear()
    {
        var repository = new InMemoryDemandCalendarRepository();
        repository.Calendars.Add(new HolidayCalendarRecord
        {
            HolidayCalendarId = Guid.NewGuid(),
            CalendarCode = "MAHARASHTRA_2026",
            CalendarName = "Maharashtra Holidays",
            CalendarScope = "State",
            CountryCode = "IN",
            YearNumber = 2026,
            Status = "Active"
        });
        var service = new DemandCalendarService(repository);

        var duplicate = await Assert.ThrowsAsync<DemandCalendarValidationException>(() =>
            service.CreateHolidayCalendarAsync(new UpsertHolidayCalendarRequest
            {
                CalendarCode = "maharashtra_2026",
                CalendarName = "Duplicate",
                CalendarScope = "State",
                YearNumber = 2026
            }, ActorId));

        Assert.Contains("calendarCode", duplicate.Errors.Keys);

        var created = await service.CreateHolidayCalendarAsync(new UpsertHolidayCalendarRequest
        {
            CalendarCode = "pune_city_2026",
            CalendarName = "Pune City Events",
            CalendarScope = "City",
            YearNumber = 2026,
            Status = "active"
        }, ActorId);

        Assert.Equal("PUNE_CITY_2026", created.CalendarCode);
        Assert.Equal("City", created.CalendarScope);
        Assert.Equal("Active", created.Status);
    }

    [Fact]
    public async Task CreateHolidayCalendarItemAsync_ValidatesTypeAndPartialDayTimes()
    {
        var repository = new InMemoryDemandCalendarRepository();
        var calendarId = repository.AddCalendar();
        var service = new DemandCalendarService(repository);

        var invalidType = await Assert.ThrowsAsync<DemandCalendarValidationException>(() =>
            service.CreateHolidayCalendarItemAsync(calendarId, new UpsertHolidayCalendarItemRequest
            {
                HolidayDate = new DateOnly(2026, 8, 15),
                HolidayName = "Independence Day",
                HolidayType = "Unknown",
                DemandLevel = "High"
            }, ActorId));

        Assert.Contains("holidayType", invalidType.Errors.Keys);

        var invalidTime = await Assert.ThrowsAsync<DemandCalendarValidationException>(() =>
            service.CreateHolidayCalendarItemAsync(calendarId, new UpsertHolidayCalendarItemRequest
            {
                HolidayDate = new DateOnly(2026, 8, 16),
                HolidayName = "Evening Event",
                HolidayType = "LocalEvent",
                IsFullDay = false,
                StartTime = new TimeOnly(18, 0),
                EndTime = new TimeOnly(17, 0),
                DemandLevel = "High"
            }, ActorId));

        Assert.Contains("endTime", invalidTime.Errors.Keys);

        var created = await service.CreateHolidayCalendarItemAsync(calendarId, new UpsertHolidayCalendarItemRequest
        {
            HolidayDate = new DateOnly(2026, 8, 17),
            HolidayName = "Trade Fair",
            HolidayType = "CustomHotelEvent",
            DemandLevel = "Peak",
            IsRateImpact = true
        }, ActorId);

        Assert.Equal("CustomHotelEvent", created.HolidayType);
        Assert.Equal("Peak", created.DemandLevel);
        Assert.True(created.IsRateImpact);
    }

    [Fact]
    public async Task CreateHotelHolidayCalendarMappingAsync_RejectsDuplicateMapping()
    {
        var repository = new InMemoryDemandCalendarRepository();
        var calendarId = repository.AddCalendar();
        repository.Mappings.Add(new HotelHolidayCalendarMappingRecord
        {
            Id = Guid.NewGuid(),
            HotelId = HotelId,
            HolidayCalendarId = calendarId,
            CalendarName = "India National",
            ApplyToPlanner = true,
            Status = "Active"
        });
        var service = new DemandCalendarService(repository);

        var ex = await Assert.ThrowsAsync<DemandCalendarValidationException>(() =>
            service.CreateHotelHolidayCalendarMappingAsync(HotelId, new UpsertHotelHolidayCalendarMappingRequest
            {
                HolidayCalendarId = calendarId,
                ApplyToPlanner = true,
                Status = "Active"
            }, ActorId));

        Assert.Contains("holidayCalendarId", ex.Errors.Keys);
    }

    [Fact]
    public async Task ImportHolidayCalendarItemsAsync_StoresValidRowsAndReturnsRowErrors()
    {
        var repository = new InMemoryDemandCalendarRepository();
        var calendarId = repository.AddCalendar(year: 2026);
        var service = new DemandCalendarService(repository);

        var batch = await service.ImportHolidayCalendarItemsAsync(calendarId, new HolidayImportRequest
        {
            FileName = "holidays.xlsx",
            Rows =
            [
                new HolidayImportRowRequest
                {
                    RowNumber = 1,
                    HolidayDate = new DateOnly(2026, 8, 15),
                    HolidayName = "Independence Day",
                    HolidayType = "NationalHoliday",
                    DemandLevel = "High",
                    IsPublicHoliday = true,
                    IsRateImpact = true
                },
                new HolidayImportRowRequest
                {
                    RowNumber = 2,
                    HolidayDate = new DateOnly(2026, 10, 1),
                    HolidayType = "ReligiousFestival",
                    DemandLevel = "Peak"
                }
            ]
        }, ActorId);

        Assert.Equal("NeedsReview", batch.Status);
        Assert.Equal(2, batch.TotalRows);
        Assert.Equal(1, batch.ValidRows);
        Assert.Equal(1, batch.InvalidRows);
        Assert.Contains(batch.Errors, error => error.RowNumber == 2 && error.Field == "holidayName");
        Assert.Contains(repository.Items, item => item.HolidayName == "Independence Day" && item.ReviewStatus == "NeedsReview");
    }

    private sealed class InMemoryDemandCalendarRepository : IDemandCalendarRepository
    {
        public List<HolidayCalendarRecord> Calendars { get; } = [];
        public List<HolidayCalendarItemRecord> Items { get; } = [];
        public List<HotelHolidayCalendarMappingRecord> Mappings { get; } = [];

        public Guid AddCalendar(int year = 2026)
        {
            var id = Guid.NewGuid();
            Calendars.Add(new HolidayCalendarRecord
            {
                HolidayCalendarId = id,
                CalendarCode = $"IN_NATIONAL_{year}",
                CalendarName = "India National",
                CountryCode = "IN",
                CalendarScope = "National",
                YearNumber = year,
                Status = "Active"
            });
            return id;
        }

        public Task<IReadOnlyList<PlannerOverlayRecord>> GetPlannerOverlaysAsync(PlannerOverlayCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PlannerOverlayRecord>>([]);

        public Task<IReadOnlyList<HolidayCalendarRecord>> ListHolidayCalendarsAsync(HolidayCalendarListCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<HolidayCalendarRecord>>(Calendars);

        public Task<HolidayCalendarRecord?> GetHolidayCalendarAsync(Guid holidayCalendarId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Calendars.FirstOrDefault(calendar => calendar.HolidayCalendarId == holidayCalendarId));

        public Task<bool> HolidayCalendarCodeExistsAsync(string calendarCode, int yearNumber, Guid? exceptHolidayCalendarId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(Calendars.Any(calendar =>
                calendar.CalendarCode == calendarCode &&
                calendar.YearNumber == yearNumber &&
                calendar.HolidayCalendarId != exceptHolidayCalendarId));

        public Task<HolidayCalendarRecord> CreateHolidayCalendarAsync(UpsertHolidayCalendarCommand command, CancellationToken cancellationToken = default)
        {
            var record = new HolidayCalendarRecord
            {
                HolidayCalendarId = Guid.NewGuid(),
                CalendarCode = command.CalendarCode,
                CalendarName = command.CalendarName,
                CountryCode = command.CountryCode,
                StateCode = command.StateCode,
                CityName = command.CityName,
                CalendarScope = command.CalendarScope,
                YearNumber = command.YearNumber,
                IsSystemCalendar = command.IsSystemCalendar,
                Status = command.Status
            };
            Calendars.Add(record);
            return Task.FromResult(record);
        }

        public Task<bool> UpdateHolidayCalendarAsync(Guid holidayCalendarId, UpsertHolidayCalendarCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<bool> DeleteHolidayCalendarAsync(Guid holidayCalendarId, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<IReadOnlyList<HolidayCalendarItemRecord>> ListHolidayCalendarItemsAsync(HolidayCalendarItemListCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<HolidayCalendarItemRecord>>(Items.Where(item => item.HolidayCalendarId == command.HolidayCalendarId).ToList());

        public Task<HolidayCalendarItemRecord> CreateHolidayCalendarItemAsync(UpsertHolidayCalendarItemCommand command, CancellationToken cancellationToken = default)
        {
            var record = ToItemRecord(command, Guid.NewGuid());
            Items.Add(record);
            return Task.FromResult(record);
        }

        public Task<bool> UpdateHolidayCalendarItemAsync(Guid holidayCalendarItemId, UpsertHolidayCalendarItemCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<bool> DeleteHolidayCalendarItemAsync(Guid holidayCalendarItemId, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<IReadOnlyList<HotelHolidayCalendarMappingRecord>> ListHotelHolidayCalendarMappingsAsync(Guid hotelId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<HotelHolidayCalendarMappingRecord>>(Mappings.Where(mapping => mapping.HotelId == hotelId).ToList());

        public Task<bool> HotelCalendarMappingExistsAsync(Guid hotelId, Guid holidayCalendarId, Guid? exceptMappingId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(Mappings.Any(mapping =>
                mapping.HotelId == hotelId &&
                mapping.HolidayCalendarId == holidayCalendarId &&
                mapping.Status == "Active" &&
                mapping.Id != exceptMappingId));

        public Task<HotelHolidayCalendarMappingRecord> CreateHotelHolidayCalendarMappingAsync(UpsertHotelHolidayCalendarMappingCommand command, CancellationToken cancellationToken = default)
        {
            var record = new HotelHolidayCalendarMappingRecord
            {
                Id = Guid.NewGuid(),
                HotelId = command.HotelId,
                HolidayCalendarId = command.HolidayCalendarId,
                CalendarName = Calendars.First(calendar => calendar.HolidayCalendarId == command.HolidayCalendarId).CalendarName,
                IsPrimary = command.IsPrimary,
                ApplyToPlanner = command.ApplyToPlanner,
                ApplyToRateRules = command.ApplyToRateRules,
                Priority = command.Priority,
                Status = command.Status
            };
            Mappings.Add(record);
            return Task.FromResult(record);
        }

        public Task<bool> UpdateHotelHolidayCalendarMappingAsync(Guid mappingId, UpsertHotelHolidayCalendarMappingCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<bool> DeleteHotelHolidayCalendarMappingAsync(Guid hotelId, Guid mappingId, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<HolidayImportBatchRecord> CreateHolidayImportBatchAsync(CreateHolidayImportBatchCommand command, CancellationToken cancellationToken = default)
        {
            Items.AddRange(command.ValidItems.Select(item => ToItemRecord(item, Guid.NewGuid())));
            return Task.FromResult(new HolidayImportBatchRecord
            {
                HolidayImportBatchId = Guid.NewGuid(),
                HolidayCalendarId = command.HolidayCalendarId,
                SourceType = command.SourceType,
                FileName = command.FileName,
                YearNumber = command.YearNumber,
                Status = command.Status,
                TotalRows = command.TotalRows,
                ValidRows = command.ValidRows,
                InvalidRows = command.InvalidRows,
                ErrorSummary = command.ErrorSummary
            });
        }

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

        private static HolidayCalendarItemRecord ToItemRecord(UpsertHolidayCalendarItemCommand command, Guid id) => new()
        {
            HolidayCalendarItemId = id,
            HolidayCalendarId = command.HolidayCalendarId,
            HolidayDate = command.HolidayDate,
            HolidayName = command.HolidayName,
            HolidayNameLocal = command.HolidayNameLocal,
            HolidayType = command.HolidayType,
            IsFullDay = command.IsFullDay,
            StartTime = command.StartTime,
            EndTime = command.EndTime,
            DemandLevel = command.DemandLevel,
            DisplayColor = command.DisplayColor,
            IconName = command.IconName,
            IsPublicHoliday = command.IsPublicHoliday,
            IsRateImpact = command.IsRateImpact,
            Notes = command.Notes,
            Status = command.Status,
            ReviewStatus = command.ReviewStatus
        };
    }
}
