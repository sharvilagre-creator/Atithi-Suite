# Quickstart: Remove RoomAvailability Legacy Calendar

## 1. Confirm Active Feature

```powershell
Get-Content .specify\feature.json -Raw
```

Expected:

```json
{
  "feature_directory": "specs/041-remove-roomavailability"
}
```

## 2. Locate Remaining Live References

```powershell
rg -n "RoomAvailability|GenerateAvailabilityAsync|BlockDatesAsync|UnblockDatesAsync|getRoomAvailability|availability-calendar" src frontend tests
```

During implementation, every live reference should either be removed or intentionally replaced. Historical `specs/` references may remain.

## 3. Run Legacy Data Dry Run Before Destructive Migration

Use the planned reconciliation SQL in dry-run mode before dropping anything.

Minimum checks:

```sql
SELECT COUNT(*) AS LegacyRows
FROM dbo.RoomAvailability;

SELECT COUNT(*) AS LegacyBookedRows
FROM dbo.RoomAvailability
WHERE IsBooked = 1;
```

Expected before final drop:

- every `IsBooked = 1` row is classified as booking-backed, manual-block migrated, duplicate, orphaned, or waived;
- unresolved row count is zero;
- manual block migrations have corresponding `RoomMaintenanceBlocks` and `RoomInventories.BlockedRooms` updates.

## 4. Validate Sellable Inventory Paths

Run backend tests covering:

```powershell
dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --filter "Availability|NewReservation|PaymentGateway|RoomSetup|RateInventory|ProductionReadiness"
dotnet test tests\AtithiSuite.Application.Tests\AtithiSuite.Application.Tests.csproj --filter "Room|Inventory|Booking|Payment"
```

Expected:

- availability search uses `RoomInventories`;
- booking confirmation increments `BookedRooms`;
- cancellation/no-show/expiry/payment failure decrements `BookedRooms`;
- room create/deactivate adjusts future `TotalRooms`;
- room block create/release adjusts `BlockedRooms`.

## 5. Validate Physical Room Block Replacement

Exercise existing block APIs:

```text
GET  /api/v1/hotels/{hotelId}/room-blocks
POST /api/v1/rooms/{roomId}/blocks
POST /api/v1/room-blocks/{blockId}/release
POST /api/v1/room-blocks/{blockId}/cancel
```

Expected:

- `RoomMaintenanceBlocks` stores the physical block;
- `RoomInventories.BlockedRooms` changes for stayed dates only;
- audit entries are written;
- no `RoomAvailability` row is read or written.

## 6. Validate Frontend Build And UI Services

```powershell
cd frontend
npm test -- --watch=false
npm run build
```

Expected:

- no `RoomAvailability` TypeScript model remains in live code;
- room-type calendar views use rate inventory data;
- physical block screens use housekeeping/maintenance service methods.

## 7. Verify OpenAPI Contract

Confirm generated OpenAPI no longer includes:

```text
PUT /api/rooms/{roomId}/availability
RoomAvailability
BlockDatesRequest
```

Confirm existing room block endpoints remain documented with authorization and error responses.

## 8. Final Guard Before Merge

```powershell
rg -n "RoomAvailability" src frontend tests database
```

Expected after implementation:

- no live code references remain;
- only migration/report notes may mention the legacy table.

## Implementation Validation Notes

Recorded on 2026-06-28:

- Backend targeted guard/migration slice passed: `dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --no-restore --filter "FullyQualifiedName~RoomAvailabilityRemoval|FullyQualifiedName~RoomAvailabilityMigration|FullyQualifiedName~BookingCancellationInventory"` passed 5 tests.
- Backend targeted SQL/report/payment slice passed: `dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --no-restore --filter "FullyQualifiedName~SqlScriptConvention|FullyQualifiedName~OwnerDashboardInventory|FullyQualifiedName~HotelSearchInventory|FullyQualifiedName~BookingExpiryInventory|FullyQualifiedName~BookingPaymentHoldExpiryJob|FullyQualifiedName~CustomerWebsiteMobileSql|FullyQualifiedName~AvailabilitySearchEndpointsTests.Availability_search_sql_uses_room_type_inventory|FullyQualifiedName~ProductionReadinessSqlScriptTests.Roomavailability_removal_migration_is_discoverable_and_guarded|FullyQualifiedName~NewReservationConcurrencyTests.CreateProcedure_UsesSerializableIsolationAndInventoryLocks"` passed 20 tests.
- Final focused backend validation passed: `dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --no-restore --filter "FullyQualifiedName~RoomAvailabilityRemoval|FullyQualifiedName~RoomAvailabilityMigration|FullyQualifiedName~SqlScriptConvention|FullyQualifiedName~OwnerDashboardInventory|FullyQualifiedName~HotelSearchInventory|FullyQualifiedName~BookingCancellationInventory|FullyQualifiedName~BookingExpiryInventory|FullyQualifiedName~BookingPaymentHoldExpiryJob|FullyQualifiedName~RoomSetupOpenApiTests|FullyQualifiedName~HousekeepingOpenApiTests|FullyQualifiedName~CheckInInventoryAssignmentTests|FullyQualifiedName~RoomBlockInventoryTests|FullyQualifiedName~TestDataStoreTests|FullyQualifiedName~ProductionReadinessConcurrencyTests"` passed 30 tests.
- Frontend targeted spec validation passed: `npx ng test --watch=false --include=src/app/core/services/housekeeping-maintenance.service.spec.ts --include=src/app/core/models/room.model.spec.ts --include=src/app/core/services/owner.service.spec.ts --include=src/app/shared/components/availability-calendar/availability-calendar.component.spec.ts` passed 4 files and 7 tests.
- Frontend development build passed: `npx ng build --configuration development`.
- Frontend full test command note: `npm test -- --run` is not supported by this Angular builder; `npm test -- --watch=false` started after the matcher fix but did not finish before the tool timeout.
- Frontend production build compiled but failed existing budget gates: `npm run build` reported initial bundle 746.67 kB over the 500 kB warning budget and booking planner component CSS 65.95 kB over the 64 kB error budget.
- Final filesystem guard excluding only `remove-roomavailability-migration.sql` and explicit guard/migration tests returned `NO_FORBIDDEN_REFERENCES` for live `src`, `frontend/src/app`, and `tests`.
- Literal `rg --no-ignore -n -g '!**/bin/**' -g '!**/obj/**' -g '!**/node_modules/**' -g '!**/dist/**' -g '!**/.angular/**' "RoomAvailability" src frontend/src/app tests` returned only the migration script plus `RoomAvailabilityRemovalTests`, `RoomAvailabilityMigrationTests`, and the production readiness discovery assertions.
- SQL execution against `localhost` / `AtithiSuite_V1` applied the changed room setup, booking, payment, property setup, reports, and dry-run migration scripts with `sqlcmd -E -C -b`.
- Live database verification showed no stored procedure/module references to the legacy room calendar remain; stale `sp_RoomSetup_RoomAvailability_Generate` and `sp_RoomSetup_RoomAvailability_SetBooked` procedures were dropped by the room setup script.
- The dry-run removal migration created `RoomAvailabilityRemovalAudit`. After classifying historical `CheckedOut` room assignments as booking-backed, it reported `TotalRows = 240`, `BookedRows = 3`, `UnresolvedBookedRows = 0`, `MigratedMaintenanceBlocks = 0`; `dbo.RoomAvailability` remains present because the destructive drop flag is still off by default.
- Copy-only backup before the destructive drop was created and verified at `C:\Program Files\Microsoft SQL Server\MSSQL17.MSSQLSERVER\MSSQL\Backup\AtithiSuite_V1_before_roomavailability_drop_20260628_013916.bak`.
- The removal migration was executed once with `@CanDropRoomAvailability = 1`; latest audit row reports `MigrationStatus = Dropped`, `TotalRows = 240`, `BookedRows = 3`, `UnresolvedBookedRows = 0`, and `dbo.RoomAvailability` is now missing from `AtithiSuite_V1`.
- Post-drop verification showed no `RoomAvailability` references in `sys.sql_modules`, and the focused backend validation slice passed 30 tests.
