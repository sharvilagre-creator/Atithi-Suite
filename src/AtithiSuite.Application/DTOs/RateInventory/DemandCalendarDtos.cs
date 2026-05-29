namespace AtithiSuite.Application.DTOs.RateInventory;

public static class DemandCalendarValues
{
    public static readonly string[] CalendarScopes = ["National", "State", "City", "Hotel", "Bank", "Custom"];
    public static readonly string[] Statuses = ["Active", "Inactive"];
    public static readonly string[] ReviewStatuses = ["Draft", "NeedsReview", "Confirmed", "Rejected"];
    public static readonly string[] HolidayTypes =
    [
        "NationalHoliday",
        "StateHoliday",
        "BankHoliday",
        "ReligiousFestival",
        "LocalFestival",
        "SchoolVacation",
        "WeddingSeason",
        "LongWeekend",
        "LocalEvent",
        "CustomHotelEvent"
    ];
    public static readonly string[] SeasonTypes =
    [
        "PeakSeason",
        "ShoulderSeason",
        "LowSeason",
        "FestivalSeason",
        "WeddingSeason",
        "SchoolVacation",
        "WeekendSeason",
        "CustomSeason"
    ];
    public static readonly string[] DemandLevels = ["Low", "Normal", "High", "Peak"];
    public static readonly string[] OverlayTypes = ["Holiday", "Season", "Event", "LongWeekend", "Weekend", "RateRule"];
    public static readonly string[] AdjustmentTypes =
    [
        "None",
        "FixedIncrease",
        "FixedDecrease",
        "PercentageIncrease",
        "PercentageDecrease",
        "OverrideRate"
    ];
    public static readonly string[] ApprovalStatuses = ["Draft", "PendingApproval", "Approved", "Rejected", "Applied"];
    public static readonly string[] ImportSourceTypes = ["Spreadsheet", "OfficialManual", "OfficialProvider"];
    public static readonly string[] ImportStatuses = ["Uploaded", "Validated", "NeedsReview", "Approved", "Rejected", "Applied"];
}

public sealed class PlannerOverlayQuery
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public bool? IncludeHolidays { get; set; }
    public bool? IncludeSeasons { get; set; }
    public bool? IncludeEvents { get; set; }
    public bool? IncludeWeekends { get; set; }
    public bool? IncludeLongWeekends { get; set; }
    public bool? IncludeRateRules { get; set; }
}

public sealed class PlannerOverlayResponse
{
    public Guid HotelId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public IReadOnlyList<PlannerOverlayDto> Overlays { get; set; } = Array.Empty<PlannerOverlayDto>();
}

public sealed class PlannerOverlayDto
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

public sealed class DemandCalendarErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public IDictionary<string, string[]> Errors { get; set; } = new Dictionary<string, string[]>();
}

public sealed class HolidayCalendarListQuery
{
    public Guid? HotelId { get; set; }
    public int? Year { get; set; }
    public string? Scope { get; set; }
    public string? Status { get; set; }
}

public sealed class HolidayCalendarDto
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

public sealed class UpsertHolidayCalendarRequest
{
    public string? CalendarCode { get; set; }
    public string? CalendarName { get; set; }
    public string? CountryCode { get; set; }
    public string? StateCode { get; set; }
    public string? CityName { get; set; }
    public string? CalendarScope { get; set; }
    public int YearNumber { get; set; }
    public bool IsSystemCalendar { get; set; }
    public string? Status { get; set; }
}

public sealed class HolidayCalendarItemDto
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

public sealed class HolidayCalendarItemListQuery
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? Status { get; set; }
}

public sealed class UpsertHolidayCalendarItemRequest
{
    public Guid HolidayCalendarId { get; set; }
    public DateOnly HolidayDate { get; set; }
    public string? HolidayName { get; set; }
    public string? HolidayNameLocal { get; set; }
    public string? HolidayType { get; set; }
    public bool IsFullDay { get; set; } = true;
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public string? DemandLevel { get; set; }
    public string? DisplayColor { get; set; }
    public string? IconName { get; set; }
    public bool IsPublicHoliday { get; set; } = true;
    public bool IsRateImpact { get; set; }
    public string? Notes { get; set; }
    public string? Status { get; set; }
    public string? ReviewStatus { get; set; }
}

public sealed class HotelHolidayCalendarMappingDto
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

public sealed class UpsertHotelHolidayCalendarMappingRequest
{
    public Guid HolidayCalendarId { get; set; }
    public bool IsPrimary { get; set; }
    public bool ApplyToPlanner { get; set; } = true;
    public bool ApplyToRateRules { get; set; }
    public int Priority { get; set; } = 100;
    public string? Status { get; set; }
}

public sealed class SeasonDto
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

public sealed class SeasonListQuery
{
    public int? Year { get; set; }
    public string? Status { get; set; }
    public string? SeasonType { get; set; }
}

public sealed class UpsertSeasonRequest
{
    public string? SeasonCode { get; set; }
    public string? SeasonName { get; set; }
    public string? SeasonNameLocal { get; set; }
    public string? SeasonType { get; set; }
    public string? DemandLevel { get; set; }
    public string? DisplayColor { get; set; }
    public string? IconName { get; set; }
    public bool IsRateImpact { get; set; } = true;
    public string? Status { get; set; }
}

public sealed class SeasonDateRangeDto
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

public sealed class UpsertSeasonDateRangeRequest
{
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public bool AppliesToWeekdays { get; set; } = true;
    public bool AppliesToWeekends { get; set; } = true;
    public string? Notes { get; set; }
    public string? Status { get; set; }
}

public sealed class SeasonRateRuleDto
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

public sealed class ApplySeasonRateRuleResponse
{
    public SeasonRateRuleDto Rule { get; set; } = new();
    public int AppliedRows { get; set; }
}

public sealed class UpsertSeasonRateRuleRequest
{
    public Guid? RoomTypeId { get; set; }
    public Guid? RatePlanId { get; set; }
    public string? AdjustmentType { get; set; }
    public decimal AdjustmentValue { get; set; }
    public int? MinimumStay { get; set; }
    public int? MaximumStay { get; set; }
    public bool StopSell { get; set; }
    public bool ClosedToArrival { get; set; }
    public bool ClosedToDeparture { get; set; }
    public string? Status { get; set; }
}

public sealed class HolidayImportBatchDto
{
    public Guid HolidayImportBatchId { get; set; }
    public Guid? HotelId { get; set; }
    public Guid HolidayCalendarId { get; set; }
    public string SourceType { get; set; } = "Spreadsheet";
    public string? FileName { get; set; }
    public int YearNumber { get; set; }
    public string Status { get; set; } = "Uploaded";
    public int TotalRows { get; set; }
    public int ValidRows { get; set; }
    public int InvalidRows { get; set; }
    public string? ErrorSummary { get; set; }
    public IReadOnlyList<HolidayImportRowErrorDto> Errors { get; set; } = Array.Empty<HolidayImportRowErrorDto>();
}

public sealed class HolidayImportRowErrorDto
{
    public int RowNumber { get; set; }
    public string Field { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public sealed class HolidayImportRequest
{
    public string SourceType { get; set; } = "Spreadsheet";
    public string? FileName { get; set; }
    public IReadOnlyList<HolidayImportRowRequest> Rows { get; set; } = Array.Empty<HolidayImportRowRequest>();
}

public sealed class HolidayImportRowRequest
{
    public int RowNumber { get; set; }
    public DateOnly? HolidayDate { get; set; }
    public string? HolidayName { get; set; }
    public string? HolidayNameLocal { get; set; }
    public string? HolidayType { get; set; }
    public string? DemandLevel { get; set; }
    public bool? IsPublicHoliday { get; set; }
    public bool? IsRateImpact { get; set; }
    public string? DisplayColor { get; set; }
    public string? Notes { get; set; }
}
