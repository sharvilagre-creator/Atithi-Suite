# Quickstart: Room Setup Master

## Prerequisites

- SQL Server or local test database configured for the API.
- .NET 10 SDK.
- Node/npm matching `frontend/package.json`.
- Current branch: `007-room-setup-master`.

## Backend Setup

1. Confirm room setup schema support:

```powershell
rg -n "CREATE TABLE \\[dbo\\].\\[Rooms\\]|CREATE TABLE \\[dbo\\].\\[BedTypes\\]|CREATE TABLE \\[dbo\\].\\[RoomViewTypes\\]|CREATE TABLE \\[dbo\\].\\[Floors\\]|CREATE TABLE \\[dbo\\].\\[RoomTypes\\]" database/09_AtithiSuite\ Schema.sql
```

2. Apply the room setup migration/check script when implemented:

```powershell
sqlcmd -S "(localdb)\\mssqllocaldb" -d AtithiSuite -i database/11_RoomSetup_Master_Constraints_And_Support.sql
```

3. Build the API:

```powershell
dotnet build atithi-suite.slnx
```

4. Run backend tests:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj
```

5. Start the API:

```powershell
dotnet run --project src/AtithiSuite.API/AtithiSuite.API.csproj
```

6. Verify OpenAPI in development:

```text
https://localhost:{port}/swagger
```

## Frontend Setup

1. Install packages:

```powershell
cd frontend
npm install
```

2. Run frontend tests:

```powershell
npm test
```

3. Build the frontend:

```powershell
npm run build
```

4. Start the Angular app:

```powershell
npm start
```

## Manual Acceptance Checks

1. Sign in as an authorized Admin or Owner.
2. Open Property Setup and verify Room Setup appears alongside Hotel Master and Amenities Master.
3. Open Room Setup and verify tab order:

```text
Bed Type Master
Room View Type Master
Floor Master
Room Type Master
Room Master
Bulk Room Creation
Room Status Update
Room Photo Upload
```

4. Create a bed type and room view type; verify duplicate codes are blocked.
5. Create a floor for a selected hotel/building; verify cross-hotel building selection is blocked.
6. Create a room type; verify it appears in room form selectors for the same hotel only.
7. Create a room with default statuses and verify:

```text
Occupancy Status = Vacant
Housekeeping Status = Clean
Maintenance Status = None
Operational Status = Active
Is Available For Booking = true
```

8. Attempt to create a duplicate room number in the same hotel; expect `409 Conflict` and a field-level UI error.
9. Attempt to select a room type, floor, or building from another hotel; expect backend validation failure and a clear UI message.
10. Use Room Status Update to set a room Dirty; verify assignment eligibility blocks assignment unless manager override is allowed.
11. Mark a room OutOfOrder for a date range; verify inventory/report output reflects blocked dates.
12. Run bulk room preview with a prefix and range; verify generated rows are shown before save.
13. Save valid bulk rows; verify success and failed-row counts.
14. Download import template, upload a mixed valid/invalid file, validate, preview, and commit valid rows.
15. Upload room photos, mark one primary, and verify only one active primary photo remains.
16. Map room amenities and verify room-level mappings do not change room type defaults.
17. Open room reports and status/history views with filters.

## Required Test Coverage

Backend:

- Master create/update/delete success and validation.
- Room number uniqueness within hotel, including concurrent save protection.
- Room type, floor, and building hotel-scope validation.
- Soft delete and booking-history conflict.
- Future assignment blocks room type change.
- Assignment eligibility matrix.
- Dirty-room manager override authorization.
- Inventory updates on active room create, deactivate, and out-of-order date range.
- Bulk preview/save and import validate/commit.
- Photo upload validation and primary-photo uniqueness.
- OpenAPI includes new contracts and auth/error responses.

Frontend:

- Room Setup route and tab sequence.
- Menu visibility in admin/owner layouts.
- List query params, filters, search, paging, and sort.
- Room form required/default field validation.
- Backend field/screen error display.
- Bulk preview and result rendering.
- Import validate/preview/commit states.
- Status dialog validation and override messaging.
- Photo upload success/failure states.
- Unsaved changes guard.

## Rollback

- Hide Room Setup menu entries and routes.
- Disable new `/api/v1` room setup endpoints behind route/controller removal or authorization policy.
- Keep migration rollback non-destructive: do not delete rooms or booking history; remove only empty support tables or disable new indexes after duplicate-data review.
- Uploaded files should remain orphan-safe and removable by a maintenance job if room photo metadata rollback is required.
