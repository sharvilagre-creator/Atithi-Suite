namespace AtithiSuite.Core.Interfaces;

public interface IDemandCalendarRepository
{
    Task<IReadOnlyList<PlannerOverlayRecord>> GetPlannerOverlaysAsync(PlannerOverlayCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HolidayCalendarRecord>> ListHolidayCalendarsAsync(HolidayCalendarListCommand command, CancellationToken cancellationToken = default);
    Task<HolidayCalendarRecord?> GetHolidayCalendarAsync(Guid holidayCalendarId, CancellationToken cancellationToken = default);
    Task<bool> HolidayCalendarCodeExistsAsync(string calendarCode, int yearNumber, Guid? exceptHolidayCalendarId = null, CancellationToken cancellationToken = default);
    Task<HolidayCalendarRecord> CreateHolidayCalendarAsync(UpsertHolidayCalendarCommand command, CancellationToken cancellationToken = default);
    Task<bool> UpdateHolidayCalendarAsync(Guid holidayCalendarId, UpsertHolidayCalendarCommand command, CancellationToken cancellationToken = default);
    Task<bool> DeleteHolidayCalendarAsync(Guid holidayCalendarId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HolidayCalendarItemRecord>> ListHolidayCalendarItemsAsync(HolidayCalendarItemListCommand command, CancellationToken cancellationToken = default);
    Task<HolidayCalendarItemRecord> CreateHolidayCalendarItemAsync(UpsertHolidayCalendarItemCommand command, CancellationToken cancellationToken = default);
    Task<bool> UpdateHolidayCalendarItemAsync(Guid holidayCalendarItemId, UpsertHolidayCalendarItemCommand command, CancellationToken cancellationToken = default);
    Task<bool> DeleteHolidayCalendarItemAsync(Guid holidayCalendarItemId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HotelHolidayCalendarMappingRecord>> ListHotelHolidayCalendarMappingsAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<bool> HotelCalendarMappingExistsAsync(Guid hotelId, Guid holidayCalendarId, Guid? exceptMappingId = null, CancellationToken cancellationToken = default);
    Task<HotelHolidayCalendarMappingRecord> CreateHotelHolidayCalendarMappingAsync(UpsertHotelHolidayCalendarMappingCommand command, CancellationToken cancellationToken = default);
    Task<bool> UpdateHotelHolidayCalendarMappingAsync(Guid mappingId, UpsertHotelHolidayCalendarMappingCommand command, CancellationToken cancellationToken = default);
    Task<bool> DeleteHotelHolidayCalendarMappingAsync(Guid hotelId, Guid mappingId, CancellationToken cancellationToken = default);
    Task<HolidayImportBatchRecord> CreateHolidayImportBatchAsync(CreateHolidayImportBatchCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SeasonRecord>> ListSeasonsAsync(SeasonListCommand command, CancellationToken cancellationToken = default);
    Task<SeasonRecord?> GetSeasonAsync(Guid seasonId, CancellationToken cancellationToken = default);
    Task<bool> SeasonCodeExistsAsync(Guid hotelId, string seasonCode, Guid? exceptSeasonId = null, CancellationToken cancellationToken = default);
    Task<SeasonRecord> CreateSeasonAsync(UpsertSeasonCommand command, CancellationToken cancellationToken = default);
    Task<bool> UpdateSeasonAsync(Guid seasonId, UpsertSeasonCommand command, CancellationToken cancellationToken = default);
    Task<bool> DeleteSeasonAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SeasonDateRangeRecord>> ListSeasonDateRangesAsync(Guid seasonId, CancellationToken cancellationToken = default);
    Task<SeasonDateRangeRecord?> GetSeasonDateRangeAsync(Guid seasonDateRangeId, CancellationToken cancellationToken = default);
    Task<SeasonDateRangeRecord> CreateSeasonDateRangeAsync(UpsertSeasonDateRangeCommand command, CancellationToken cancellationToken = default);
    Task<bool> UpdateSeasonDateRangeAsync(Guid seasonDateRangeId, UpsertSeasonDateRangeCommand command, CancellationToken cancellationToken = default);
    Task<bool> DeleteSeasonDateRangeAsync(Guid hotelId, Guid seasonDateRangeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SeasonRateRuleRecord>> ListSeasonRateRulesAsync(Guid seasonId, CancellationToken cancellationToken = default);
    Task<SeasonRateRuleRecord?> GetSeasonRateRuleAsync(Guid seasonRateRuleId, CancellationToken cancellationToken = default);
    Task<SeasonRateRuleRecord> CreateSeasonRateRuleAsync(UpsertSeasonRateRuleCommand command, CancellationToken cancellationToken = default);
    Task<bool> UpdateSeasonRateRuleAsync(Guid seasonRateRuleId, UpsertSeasonRateRuleCommand command, CancellationToken cancellationToken = default);
    Task<bool> DeleteSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, CancellationToken cancellationToken = default);
    Task<bool> UpdateSeasonRateRuleApprovalStatusAsync(Guid hotelId, Guid seasonRateRuleId, string approvalStatus, Guid actorId, CancellationToken cancellationToken = default);
    Task<int> ApplyApprovedSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class PlannerOverlayCommand
{
    public Guid HotelId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public bool IncludeHolidays { get; set; } = true;
    public bool IncludeSeasons { get; set; } = true;
    public bool IncludeEvents { get; set; } = true;
    public bool IncludeWeekends { get; set; } = true;
    public bool IncludeLongWeekends { get; set; }
    public bool IncludeRateRules { get; set; }
}

public sealed class PlannerOverlayRecord
{
    public Guid? OverlayId { get; set; }
    public DateOnly? Date { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string OverlayType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? TitleLocal { get; set; }
    public string? HolidayType { get; set; }
    public string? SeasonType { get; set; }
    public string DemandLevel { get; set; } = "Normal";
    public string? DisplayColor { get; set; }
    public string? IconName { get; set; }
    public int Priority { get; set; }
    public bool IsRateImpact { get; set; }
    public int? MinimumStay { get; set; }
    public string? RateRuleSummary { get; set; }
    public string? Tooltip { get; set; }
    public string? Source { get; set; }
}

public sealed class HolidayCalendarListCommand
{
    public Guid? HotelId { get; set; }
    public int? YearNumber { get; set; }
    public string? Scope { get; set; }
    public string? Status { get; set; }
}

public sealed class HolidayCalendarRecord
{
    public Guid HolidayCalendarId { get; set; }
    public string CalendarCode { get; set; } = string.Empty;
    public string CalendarName { get; set; } = string.Empty;
    public string CountryCode { get; set; } = "IN";
    public string? StateCode { get; set; }
    public string? CityName { get; set; }
    public string CalendarScope { get; set; } = "National";
    public int YearNumber { get; set; }
    public bool IsSystemCalendar { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertHolidayCalendarCommand
{
    public string CalendarCode { get; set; } = string.Empty;
    public string CalendarName { get; set; } = string.Empty;
    public string CountryCode { get; set; } = "IN";
    public string? StateCode { get; set; }
    public string? CityName { get; set; }
    public string CalendarScope { get; set; } = "National";
    public int YearNumber { get; set; }
    public bool IsSystemCalendar { get; set; }
    public string Status { get; set; } = "Active";
    public Guid ActorId { get; set; }
}

public sealed class HolidayCalendarItemListCommand
{
    public Guid HolidayCalendarId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? Status { get; set; }
}

public sealed class HolidayCalendarItemRecord
{
    public Guid HolidayCalendarItemId { get; set; }
    public Guid HolidayCalendarId { get; set; }
    public DateOnly HolidayDate { get; set; }
    public string HolidayName { get; set; } = string.Empty;
    public string? HolidayNameLocal { get; set; }
    public string HolidayType { get; set; } = "NationalHoliday";
    public bool IsFullDay { get; set; } = true;
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public string DemandLevel { get; set; } = "Normal";
    public string? DisplayColor { get; set; }
    public string? IconName { get; set; }
    public bool IsPublicHoliday { get; set; } = true;
    public bool IsRateImpact { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = "Active";
    public string ReviewStatus { get; set; } = "Confirmed";
}

public sealed class UpsertHolidayCalendarItemCommand
{
    public Guid HolidayCalendarId { get; set; }
    public DateOnly HolidayDate { get; set; }
    public string HolidayName { get; set; } = string.Empty;
    public string? HolidayNameLocal { get; set; }
    public string HolidayType { get; set; } = "NationalHoliday";
    public bool IsFullDay { get; set; } = true;
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public string DemandLevel { get; set; } = "Normal";
    public string? DisplayColor { get; set; }
    public string? IconName { get; set; }
    public bool IsPublicHoliday { get; set; } = true;
    public bool IsRateImpact { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = "Active";
    public string ReviewStatus { get; set; } = "Confirmed";
    public Guid ActorId { get; set; }
}

public sealed class HotelHolidayCalendarMappingRecord
{
    public Guid Id { get; set; }
    public Guid HotelId { get; set; }
    public Guid HolidayCalendarId { get; set; }
    public string? CalendarName { get; set; }
    public bool IsPrimary { get; set; }
    public bool ApplyToPlanner { get; set; } = true;
    public bool ApplyToRateRules { get; set; }
    public int Priority { get; set; } = 100;
    public string Status { get; set; } = "Active";
}

public sealed class UpsertHotelHolidayCalendarMappingCommand
{
    public Guid HotelId { get; set; }
    public Guid HolidayCalendarId { get; set; }
    public bool IsPrimary { get; set; }
    public bool ApplyToPlanner { get; set; } = true;
    public bool ApplyToRateRules { get; set; }
    public int Priority { get; set; } = 100;
    public string Status { get; set; } = "Active";
    public Guid ActorId { get; set; }
}

public sealed class CreateHolidayImportBatchCommand
{
    public Guid? HotelId { get; set; }
    public Guid HolidayCalendarId { get; set; }
    public string SourceType { get; set; } = "Spreadsheet";
    public string? FileName { get; set; }
    public int YearNumber { get; set; }
    public string Status { get; set; } = "NeedsReview";
    public int TotalRows { get; set; }
    public int ValidRows { get; set; }
    public int InvalidRows { get; set; }
    public string? ErrorSummary { get; set; }
    public Guid ActorId { get; set; }
    public IReadOnlyList<UpsertHolidayCalendarItemCommand> ValidItems { get; set; } = Array.Empty<UpsertHolidayCalendarItemCommand>();
}

public sealed class HolidayImportBatchRecord
{
    public Guid HolidayImportBatchId { get; set; }
    public Guid? HotelId { get; set; }
    public Guid HolidayCalendarId { get; set; }
    public string SourceType { get; set; } = "Spreadsheet";
    public string? FileName { get; set; }
    public int YearNumber { get; set; }
    public string Status { get; set; } = "NeedsReview";
    public int TotalRows { get; set; }
    public int ValidRows { get; set; }
    public int InvalidRows { get; set; }
    public string? ErrorSummary { get; set; }
}

public sealed class SeasonListCommand
{
    public Guid HotelId { get; set; }
    public int? YearNumber { get; set; }
    public string? Status { get; set; }
    public string? SeasonType { get; set; }
}

public sealed class SeasonRecord
{
    public Guid SeasonId { get; set; }
    public Guid HotelId { get; set; }
    public string SeasonCode { get; set; } = string.Empty;
    public string SeasonName { get; set; } = string.Empty;
    public string? SeasonNameLocal { get; set; }
    public string SeasonType { get; set; } = "PeakSeason";
    public string DemandLevel { get; set; } = "Normal";
    public string? DisplayColor { get; set; }
    public string? IconName { get; set; }
    public bool IsRateImpact { get; set; } = true;
    public string Status { get; set; } = "Active";
}

public sealed class UpsertSeasonCommand
{
    public Guid HotelId { get; set; }
    public string SeasonCode { get; set; } = string.Empty;
    public string SeasonName { get; set; } = string.Empty;
    public string? SeasonNameLocal { get; set; }
    public string SeasonType { get; set; } = "PeakSeason";
    public string DemandLevel { get; set; } = "Normal";
    public string? DisplayColor { get; set; }
    public string? IconName { get; set; }
    public bool IsRateImpact { get; set; } = true;
    public string Status { get; set; } = "Active";
    public Guid ActorId { get; set; }
}

public sealed class SeasonDateRangeRecord
{
    public Guid SeasonDateRangeId { get; set; }
    public Guid SeasonId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public bool AppliesToWeekdays { get; set; } = true;
    public bool AppliesToWeekends { get; set; } = true;
    public string? Notes { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class UpsertSeasonDateRangeCommand
{
    public Guid SeasonId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public bool AppliesToWeekdays { get; set; } = true;
    public bool AppliesToWeekends { get; set; } = true;
    public string? Notes { get; set; }
    public string Status { get; set; } = "Active";
    public Guid ActorId { get; set; }
}

public sealed class SeasonRateRuleRecord
{
    public Guid SeasonRateRuleId { get; set; }
    public Guid SeasonId { get; set; }
    public Guid HotelId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public string AdjustmentType { get; set; } = "None";
    public decimal AdjustmentValue { get; set; }
    public int? MinimumStay { get; set; }
    public int? MaximumStay { get; set; }
    public bool StopSell { get; set; }
    public bool ClosedToArrival { get; set; }
    public bool ClosedToDeparture { get; set; }
    public string ApprovalStatus { get; set; } = "Draft";
    public string Status { get; set; } = "Active";
}

public sealed class UpsertSeasonRateRuleCommand
{
    public Guid SeasonId { get; set; }
    public Guid HotelId { get; set; }
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public string AdjustmentType { get; set; } = "None";
    public decimal AdjustmentValue { get; set; }
    public int? MinimumStay { get; set; }
    public int? MaximumStay { get; set; }
    public bool StopSell { get; set; }
    public bool ClosedToArrival { get; set; }
    public bool ClosedToDeparture { get; set; }
    public string Status { get; set; } = "Active";
    public Guid ActorId { get; set; }
}
