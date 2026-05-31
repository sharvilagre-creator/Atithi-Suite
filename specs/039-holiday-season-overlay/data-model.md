# Data Model: Holiday / Season Demand Calendar Overlay

## Entities

### HolidayCalendar

Defines yearly calendar ownership and scope.

**Fields**: `HolidayCalendarId`, `CalendarCode`, `CalendarName`, `CountryCode`, `StateCode`, `CityName`, `CalendarScope`, `YearNumber`, `IsSystemCalendar`, `Status`, `CreatedBy`, `CreatedOnUtc`, `ModifiedBy`, `ModifiedOnUtc`, `RowVersion`.

**Validation**:

- `CalendarScope`: `National`, `State`, `City`, `Hotel`, `Bank`, `Custom`.
- `Status`: `Active`, `Inactive`.
- `CalendarCode + YearNumber` is unique.
- State and city are optional, but required by validation when scope is `State` or `City`.

### HolidayCalendarItem

Stores actual holiday, festival, school vacation, local event, or hotel custom event dates.

**Fields**: `HolidayCalendarItemId`, `HolidayCalendarId`, `HolidayDate`, `HolidayName`, `HolidayNameLocal`, `HolidayType`, `IsFullDay`, `StartTime`, `EndTime`, `DemandLevel`, `DisplayColor`, `IconName`, `IsPublicHoliday`, `IsRateImpact`, `Notes`, `Status`, `ReviewStatus`, `ImportBatchId`, `CreatedBy`, `CreatedOnUtc`, `ModifiedBy`, `ModifiedOnUtc`, `RowVersion`.

**Validation**:

- `HolidayType`: `NationalHoliday`, `StateHoliday`, `BankHoliday`, `ReligiousFestival`, `LocalFestival`, `SchoolVacation`, `WeddingSeason`, `LongWeekend`, `LocalEvent`, `CustomHotelEvent`.
- `DemandLevel`: `Low`, `Normal`, `High`, `Peak`.
- `Status`: `Active`, `Inactive`.
- `ReviewStatus`: `Draft`, `NeedsReview`, `Confirmed`, `Rejected`.
- Partial-day rows require `StartTime` and `EndTime`; full-day rows leave both null.

### HotelHolidayCalendarMapping

Connects a hotel to one or more calendars.

**Fields**: `Id`, `HotelId`, `HolidayCalendarId`, `IsPrimary`, `ApplyToPlanner`, `ApplyToRateRules`, `Priority`, `Status`, `CreatedBy`, `CreatedOnUtc`.

**Validation**:

- `HotelId + HolidayCalendarId` is unique.
- Inactive mappings are excluded from overlay resolution.
- Hotel-scope calendars must map only to their owning hotel.

### Season

Defines hotel-specific demand periods.

**Fields**: `SeasonId`, `HotelId`, `SeasonCode`, `SeasonName`, `SeasonNameLocal`, `SeasonType`, `DemandLevel`, `DisplayColor`, `IconName`, `IsRateImpact`, `Status`, `CreatedBy`, `CreatedOnUtc`, `ModifiedBy`, `ModifiedOnUtc`, `RowVersion`.

**Validation**:

- `SeasonType`: `PeakSeason`, `ShoulderSeason`, `LowSeason`, `FestivalSeason`, `WeddingSeason`, `SchoolVacation`, `WeekendSeason`, `CustomSeason`.
- `DemandLevel`: `Low`, `Normal`, `High`, `Peak`.
- `Status`: `Active`, `Inactive`.
- `HotelId + SeasonCode` is unique.

### SeasonDateRange

Defines one active date interval for a season.

**Fields**: `SeasonDateRangeId`, `SeasonId`, `FromDate`, `ToDate`, `AppliesToWeekdays`, `AppliesToWeekends`, `Notes`, `Status`, `CreatedBy`, `CreatedOnUtc`.

**Validation**:

- `FromDate` is inclusive.
- `ToDate` is exclusive.
- `ToDate > FromDate`.
- At least one of `AppliesToWeekdays` or `AppliesToWeekends` must be true.
- `Status`: `Active`, `Inactive`.

### SeasonRateRule

Stores optional season pricing and restriction guidance.

**Fields**: `SeasonRateRuleId`, `SeasonId`, `HotelId`, `RoomTypeId`, `RatePlanId`, `AdjustmentType`, `AdjustmentValue`, `MinimumStay`, `MaximumStay`, `StopSell`, `ClosedToArrival`, `ClosedToDeparture`, `ApprovalStatus`, `ApprovedBy`, `ApprovedOnUtc`, `AppliedOnUtc`, `Status`, `CreatedBy`, `CreatedOnUtc`.

**Validation**:

- `AdjustmentType`: `None`, `FixedIncrease`, `FixedDecrease`, `PercentageIncrease`, `PercentageDecrease`, `OverrideRate`.
- `ApprovalStatus`: `Draft`, `PendingApproval`, `Approved`, `Rejected`, `Applied`.
- `MinimumStay` and `MaximumStay` must be positive when present.
- `MaximumStay >= MinimumStay` when both are present.
- No write to `RoomRateCalendars` is allowed unless `ApprovalStatus = Approved` and the actor has `rate-rule.apply`.

### HolidayImportBatch

Tracks spreadsheet or official-data import review.

**Fields**: `HolidayImportBatchId`, `HotelId`, `HolidayCalendarId`, `SourceType`, `FileName`, `YearNumber`, `Status`, `TotalRows`, `ValidRows`, `InvalidRows`, `ErrorSummary`, `CreatedBy`, `CreatedOnUtc`, `ReviewedBy`, `ReviewedOnUtc`.

**Validation**:

- `SourceType`: `Spreadsheet`, `OfficialManual`, `OfficialProvider`.
- `Status`: `Uploaded`, `Validated`, `NeedsReview`, `Approved`, `Rejected`, `Applied`.
- Invalid rows cannot become active `HolidayCalendarItem` records.

### PlannerOverlay

Read model returned to planner, dashboard, and reports.

**Fields**: `OverlayId`, `Date`, `FromDate`, `ToDate`, `OverlayType`, `Title`, `TitleLocal`, `HolidayType`, `SeasonType`, `DemandLevel`, `DisplayColor`, `IconName`, `Priority`, `IsRateImpact`, `RateRuleSummary`, `MinimumStay`, `Tooltip`, `Source`.

**Validation**:

- `OverlayType`: `Holiday`, `Season`, `Event`, `LongWeekend`, `Weekend`, `RateRule`.
- Single-date overlays use `Date`.
- Range overlays use inclusive `FromDate` and exclusive `ToDate`.
- Primary planner background is selected by priority, but all overlays are returned.

## Relationships

- `HolidayCalendar` 1-to-many `HolidayCalendarItem`.
- `HolidayCalendar` many-to-many `Hotel` through `HotelHolidayCalendarMapping`.
- `Hotel` 1-to-many `Season`.
- `Season` 1-to-many `SeasonDateRange`.
- `Season` 1-to-many `SeasonRateRule`.
- `HolidayImportBatch` 1-to-many imported `HolidayCalendarItem`.
- `SeasonRateRule` optionally references `RoomType` and `RatePlan`.

## State Transitions

### Import batch

`Uploaded -> Validated -> NeedsReview -> Approved -> Applied`

`Uploaded`, `Validated`, or `NeedsReview` can move to `Rejected`.

### Holiday calendar item review

`Draft -> NeedsReview -> Confirmed`

`Draft` or `NeedsReview` can move to `Rejected`.

### Season rate rule approval

`Draft -> PendingApproval -> Approved -> Applied`

`PendingApproval` can move to `Rejected`; `Rejected` can be revised back to `Draft`.

## Indexes

- `HolidayCalendarItems(HolidayDate, Status, ReviewStatus)`.
- `HolidayCalendarItems(HolidayCalendarId, HolidayDate, Status)`.
- `HotelHolidayCalendarMappings(HotelId, Status, ApplyToPlanner)`.
- `SeasonDateRanges(FromDate, ToDate, Status)`.
- `Seasons(HotelId, Status, SeasonType)`.
- `SeasonRateRules(HotelId, RoomTypeId, RatePlanId, ApprovalStatus, Status)`.

## Overlay Resolution Rules

1. Load active mapped calendars where `ApplyToPlanner = 1`.
2. Exclude inactive, rejected, or unconfirmed imported holiday items.
3. Load active hotel seasons and active season date ranges overlapping the requested range.
4. Optionally compute weekends and long weekends.
5. Apply custom override and priority:
   - Blackout or stop-sell
   - Peak Season
   - National Holiday
   - State Holiday
   - Local Event
   - Long Weekend
   - Weekend
   - Low Season
6. Return every applicable overlay for badges and details; expose the primary overlay priority for date background selection.
