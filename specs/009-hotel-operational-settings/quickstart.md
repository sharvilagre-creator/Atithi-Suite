# Quickstart: Hotel Operational Settings

## Prerequisites

- Current branch: `009-hotel-operational-settings`
- Feature pointer: `.specify/feature.json` points to `specs/009-hotel-operational-settings`
- Existing database support confirmed in `database/hotel_booking_master_tables.sql`

## Implementation Checklist

1. Add backend DTOs for operational settings list query, request, response, paged result, and error shape if the existing property error shape is not reused.
2. Add FluentValidation rules for required fields, valid status, booking-night range, non-negative advance booking days, and room-status text length.
3. Add application service methods for list, get, create, update, and delete/inactivate.
4. Extend repository access so service code can query `HotelOperationalSettings` with hotel joins and scope checks.
5. Add controller endpoints under `/api/v1/property/hotel-operational-settings`.
6. Add OpenAPI tests asserting the new paths exist in `/swagger/v1/swagger.json`.
7. Add API integration tests for list, create defaults, update, duplicate hotel conflict, validation failures, property scope, and delete/inactivate.
8. Add Angular models and a typed `HotelOperationalSettingsService`.
9. Upgrade `operational-settings.component.ts` from read-only list to list/add/edit/delete with Amenity Master-style toolbar, grid, empty state, dialog/form, confirmation, success/error messages, and unsaved-change behavior.
10. Add Angular tests for service URLs/payloads, default form values, validation messages, list refresh after save/delete, and error states.

## Suggested Verification Commands

```powershell
dotnet build atithi-suite.slnx
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj
Set-Location frontend
npm run build
npm test -- --watch=false
```

## Acceptance Smoke Test

1. Sign in as an Admin, Owner, or Manager.
2. Open Hotel Master or Property Management and select Hotel Operational Settings.
3. Confirm the grid shows Hotel Name, Check-in Time, Checkout Time, Minimum Nights, Maximum Nights, Same Day Booking, Overbooking Allowed, Auto Room Assignment, Default Checkout Room Status, Status, and Actions.
4. Add a setting and confirm defaults: `14:00`, `11:00`, minimum nights `1`, same-day booking Yes, auto assignment Yes, overbooking No, housekeeping required Yes, checkout room status Dirty, status Active.
5. Save, verify success, and confirm the new row appears without leaving the screen.
6. Edit the row, save, and verify the grid updates.
7. Attempt to add another setting for the same hotel and verify a clear conflict message.
8. Delete the row, confirm the action, and verify it is removed from the active list or shown as Inactive according to the implemented delete pattern.

## Rollback

Hide or disable the Hotel Operational Settings tab and block the new API endpoints at routing/authorization level. Existing `dbo.HotelOperationalSettings` data remains intact because the plan reuses the current table.
