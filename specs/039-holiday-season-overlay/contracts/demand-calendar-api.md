# API Contract: Demand Calendar And Planner Overlays

All endpoints require authentication, hotel access checks when `hotelId` is present, OpenAPI metadata, and standard `400`, `401`, `403`, and relevant `404`/`409` responses.

## Permissions

- `holiday-calendar.view`
- `holiday-calendar.create`
- `holiday-calendar.edit`
- `holiday-calendar.import`
- `holiday-calendar.delete`
- `season.view`
- `season.create`
- `season.edit`
- `season.rate-rule.manage`
- `planner.overlay.view`
- `planner.overlay.manage`
- `rate-rule.apply`
- `rate-rule.approve`

## Get Planner Overlays

`GET /api/v1/hotels/{hotelId}/planner-overlays`

**Permission**: `planner.overlay.view`

**Query parameters**

| Name | Type | Required | Notes |
|------|------|----------|-------|
| `fromDate` | date | yes | Visible range start |
| `toDate` | date | yes | Visible range end, matching current planner query convention |
| `includeHolidays` | bool | no | Default `true` |
| `includeSeasons` | bool | no | Default `true` |
| `includeEvents` | bool | no | Default `true` |
| `includeWeekends` | bool | no | Default `true` |
| `includeLongWeekends` | bool | no | Default hotel setting |
| `includeRateRules` | bool | no | Default `false`; returns guidance only |

**Response 200**

```json
{
  "hotelId": "aaaaaaaa-0000-0000-0000-000000000001",
  "fromDate": "2026-08-01",
  "toDate": "2026-08-31",
  "overlays": [
    {
      "overlayId": "bbbbbbbb-0000-0000-0000-000000000001",
      "date": "2026-08-15",
      "fromDate": null,
      "toDate": null,
      "overlayType": "Holiday",
      "title": "Independence Day",
      "titleLocal": null,
      "holidayType": "NationalHoliday",
      "seasonType": null,
      "demandLevel": "High",
      "displayColor": "#FFF3CD",
      "iconName": "flag",
      "priority": 300,
      "isRateImpact": true,
      "minimumStay": 2,
      "rateRuleSummary": "Suggested holiday rate; approval required before applying.",
      "tooltip": "National holiday. Expected high demand.",
      "source": "IN_NATIONAL_2026"
    },
    {
      "overlayId": "cccccccc-0000-0000-0000-000000000001",
      "date": null,
      "fromDate": "2026-12-20",
      "toDate": "2027-01-05",
      "overlayType": "Season",
      "title": "Year End Peak Season",
      "titleLocal": null,
      "holidayType": null,
      "seasonType": "PeakSeason",
      "demandLevel": "Peak",
      "displayColor": "#F8D7DA",
      "iconName": "trending-up",
      "priority": 400,
      "isRateImpact": true,
      "minimumStay": 2,
      "rateRuleSummary": "30% increase suggested; manager approval pending.",
      "tooltip": "Peak season. Review inventory and rates.",
      "source": "YEAR_END_PEAK"
    }
  ]
}
```

**Validation**

- `fromDate` and `toDate` are required.
- `fromDate <= toDate`.
- Range cannot exceed the existing planner maximum.
- Unknown include flags are ignored by model binding but must not alter behavior.

## Reports And Dashboard Demand Filters

Demand Calendar context is also exposed through existing manager report/dashboard endpoints:

- `GET /api/v1/hotels/{hotelId}/dashboard/management`
- `GET /api/v1/hotels/{hotelId}/dashboard/revenue`
- `GET /api/v1/reports/{reportCode}`
- `POST /api/v1/reports/{reportCode}/export`

**Query/filter parameters**

| Name | Type | Required | Notes |
|------|------|----------|-------|
| `overlayType` | string | no | One of `Holiday`, `Season`, `Event`, `LongWeekend`, `Weekend`, `RateRule` |
| `demandLevel` | string | no | One of `Low`, `Normal`, `High`, `Peak` |

For report execution, `hotelId` is required when `overlayType` or `demandLevel` is supplied because overlay dates are hotel-specific.

**Dashboard warning metadata**

Management and revenue dashboard responses include `demandWarnings` for selected high-demand dates:

```json
{
  "demandWarnings": [
    {
      "date": "2026-08-15",
      "warningType": "LowInventory",
      "title": "Independence Day: low inventory",
      "message": "Available rooms are below the high-demand threshold. Review inventory and staffing plans.",
      "demandLevel": "High",
      "overlayType": "Holiday",
      "source": "IN_NATIONAL_2026",
      "availableRooms": 1,
      "totalRooms": 12
    }
  ]
}
```

Supported warning types are `MissingRateGuidance` and `LowInventory`. Warnings are manager-facing only and must not be exposed on customer booking APIs.

## Holiday Calendar Master

`GET /api/v1/holiday-calendars?hotelId=&year=&scope=&status=`

Returns calendars visible to the actor, including system calendars and hotel calendars in scope.

`POST /api/v1/holiday-calendars`

Creates a calendar.

```json
{
  "calendarCode": "MAHARASHTRA_2026",
  "calendarName": "Maharashtra Holidays 2026",
  "countryCode": "IN",
  "stateCode": "Maharashtra",
  "cityName": null,
  "calendarScope": "State",
  "yearNumber": 2026,
  "isSystemCalendar": false,
  "status": "Active"
}
```

`PUT /api/v1/holiday-calendars/{holidayCalendarId}`

Updates mutable calendar fields and writes audit history.

`DELETE /api/v1/holiday-calendars/{holidayCalendarId}`

Disables the calendar by setting `status` to `Inactive`.

## Holiday Calendar Items

`GET /api/v1/holiday-calendars/{holidayCalendarId}/items?fromDate=&toDate=&status=`

`POST /api/v1/holiday-calendars/{holidayCalendarId}/items`

```json
{
  "holidayDate": "2026-08-15",
  "holidayName": "Independence Day",
  "holidayNameLocal": null,
  "holidayType": "NationalHoliday",
  "isFullDay": true,
  "startTime": null,
  "endTime": null,
  "demandLevel": "High",
  "displayColor": "#FFF3CD",
  "iconName": "flag",
  "isPublicHoliday": true,
  "isRateImpact": true,
  "notes": "National holiday",
  "status": "Active"
}
```

`PUT /api/v1/holiday-calendar-items/{holidayCalendarItemId}`

Updates a holiday item and writes audit history.

`DELETE /api/v1/holiday-calendar-items/{holidayCalendarItemId}`

Disables the holiday item by setting `status` to `Inactive`.

## Hotel Calendar Mappings

`GET /api/v1/hotels/{hotelId}/holiday-calendar-mappings`

`POST /api/v1/hotels/{hotelId}/holiday-calendar-mappings`

```json
{
  "holidayCalendarId": "bbbbbbbb-0000-0000-0000-000000000001",
  "isPrimary": true,
  "applyToPlanner": true,
  "applyToRateRules": false,
  "priority": 100,
  "status": "Active"
}
```

`PUT /api/v1/hotels/{hotelId}/holiday-calendar-mappings/{mappingId}`

Updates planner/rate-rule applicability, priority, primary flag, and status.

`DELETE /api/v1/holiday-calendar-mappings/{mappingId}`

Disables a mapping by setting `status` to `Inactive`.

## Seasons

`GET /api/v1/hotels/{hotelId}/seasons?year=&status=&seasonType=`

`POST /api/v1/hotels/{hotelId}/seasons`

```json
{
  "seasonCode": "DIWALI_PEAK",
  "seasonName": "Diwali Peak Season",
  "seasonNameLocal": null,
  "seasonType": "FestivalSeason",
  "demandLevel": "Peak",
  "displayColor": "#F8D7DA",
  "iconName": "sparkles",
  "isRateImpact": true,
  "status": "Active"
}
```

`PUT /api/v1/hotels/{hotelId}/seasons/{seasonId}`

Updates season code, name, type, demand level, visual display fields, rate-impact flag, and status.

`DELETE /api/v1/seasons/{seasonId}`

Disables the season by setting `status` to `Inactive`.

`GET /api/v1/seasons/{seasonId}/date-ranges`

`POST /api/v1/seasons/{seasonId}/date-ranges`

```json
{
  "fromDate": "2026-11-06",
  "toDate": "2026-11-16",
  "appliesToWeekdays": true,
  "appliesToWeekends": true,
  "notes": "Festival demand window",
  "status": "Active"
}
```

`PUT /api/v1/season-date-ranges/{seasonDateRangeId}`

Updates the exclusive-end date range, weekday/weekend applicability, notes, and status.

`DELETE /api/v1/season-date-ranges/{seasonDateRangeId}`

Disables the season date range by setting `status` to `Inactive`.

## Season Rate Rules

`GET /api/v1/seasons/{seasonId}/rate-rules`

`POST /api/v1/seasons/{seasonId}/rate-rules`

```json
{
  "roomTypeId": null,
  "ratePlanId": null,
  "adjustmentType": "PercentageIncrease",
  "adjustmentValue": 30,
  "minimumStay": 2,
  "maximumStay": null,
  "stopSell": false,
  "closedToArrival": false,
  "closedToDeparture": false,
  "status": "Active"
}
```

`PUT /api/v1/season-rate-rules/{seasonRateRuleId}`

Updates rule scope, adjustment, stays, restrictions, and status. Updating a rule returns it to `Draft`.

`DELETE /api/v1/season-rate-rules/{seasonRateRuleId}`

Disables the rule by setting `status` to `Inactive`.

`POST /api/v1/season-rate-rules/{seasonRateRuleId}/submit-approval`

`POST /api/v1/season-rate-rules/{seasonRateRuleId}/approve`

`POST /api/v1/season-rate-rules/{seasonRateRuleId}/apply`

**Rule**: `apply` is rejected unless the rule is approved and the actor has `rate-rule.apply`.

**Apply response 200**

```json
{
  "appliedRows": 4,
  "rule": {
    "seasonRateRuleId": "eeeeeeee-0000-0000-0000-000000000001",
    "approvalStatus": "Applied",
    "status": "Active"
  }
}
```

## Holiday Import

`POST /api/v1/holiday-calendars/{holidayCalendarId}/imports`

Accepts spreadsheet-compatible upload or parsed rows.

**Columns**

| Column | Required |
|--------|----------|
| `HolidayDate` | yes |
| `HolidayName` | yes |
| `HolidayNameLocal` | no |
| `HolidayType` | yes |
| `DemandLevel` | yes |
| `IsPublicHoliday` | yes |
| `IsRateImpact` | yes |
| `DisplayColor` | no |
| `Notes` | no |

The current implementation accepts parsed rows in JSON; a file upload adapter can be added later without changing the review result shape.

**Response 200**

```json
{
  "holidayImportBatchId": "dddddddd-0000-0000-0000-000000000001",
  "status": "NeedsReview",
  "totalRows": 25,
  "validRows": 24,
  "invalidRows": 1,
  "errors": [
    {
      "rowNumber": 7,
      "field": "HolidayType",
      "message": "Holiday type is not supported."
    }
  ]
}
```
