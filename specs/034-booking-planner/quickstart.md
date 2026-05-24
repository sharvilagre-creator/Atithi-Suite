# Quickstart: Admin Booking Planner

1. Apply the SQL stored procedures in `src/AtithiSuite.Infrastructure/Persistence/Sql/BookingPlanner/booking-planner-stored-procedures.sql` to the target SQL Server database.
2. Start the API and Angular frontend.
3. Sign in as an Admin.
4. Navigate to `/admin/front-office/bookings/planner`.
5. Select a hotel and verify the default Week Room Rack appears.
6. Switch between Today, Day, Week, Month, Room Rack, and List.
7. Click a booking bar or row to open the quick drawer.
8. Click an empty rack cell to open New Reservation with hotel, room, room type, and date query parameters.

## API Smoke Checks

```http
GET /api/v1/hotels/{hotelId}/booking-planner?fromDate=2026-05-10&toDate=2026-05-16&view=week
GET /api/v1/hotels/{hotelId}/booking-summary/day?date=2026-05-10
GET /api/v1/hotels/{hotelId}/booking-summary/month?year=2026&month=5
```

## Verification Commands

```powershell
dotnet build src/AtithiSuite.API/AtithiSuite.API.csproj -p:OutDir=C:\Data\GitRepos\Atithi-Suite\.artifacts\verify-api\
cd frontend
npm run build
npx tsc --noEmit --strict --skipLibCheck --isolatedModules --experimentalDecorators --target ES2022 --module preserve --moduleResolution bundler --types vitest/globals src/app/core/services/booking-planner.service.spec.ts src/app/features/booking-planner/booking-planner-page.component.spec.ts
```

Focused backend test check:

```powershell
dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter "FullyQualifiedName~BookingPlanner" --no-restore
dotnet test tests/AtithiSuite.Application.Tests/AtithiSuite.Application.Tests.csproj --filter "FullyQualifiedName~BookingPlanner"
```

## Deployment Notes

- The planner SQL script is additive and uses `CREATE OR ALTER PROCEDURE`, so it can be applied repeatedly during deployment.
- The planner endpoint is read-only; booking mutations continue through the existing booking, payment, check-in, checkout, cancel, room-move, housekeeping, and maintenance routes.
- If the API build reports locked output files, stop the running AtithiSuite API process or use an isolated `OutDir` as shown above.
- `npm run build` currently passes with budget warnings. The Booking Planner component is below the configured 12 kB hard component-style error limit, but above the 4 kB warning threshold.
- `npm test -- --watch=false --include ...booking-planner...` is currently blocked before execution by an unrelated existing type mismatch in `frontend/src/app/features/property-management/hotels/building-list.component.spec.ts` (`editingBuildingKey` vs `editingBuilding`). The planner spec files type-check with the `npx tsc` command above.

## Rollback

- Remove or disable `dbo.sp_BookingPlanner_Get` in the database.
- Remove the Booking Planner controller, service, repository registration, Angular route, menu item, and frontend feature files.
- No base table migration rollback is required for this feature slice.
