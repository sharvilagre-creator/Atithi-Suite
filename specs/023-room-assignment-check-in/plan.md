# Implementation Plan: Room Assignment + Check-in

**Branch**: `023-room-assignment-check-in` | **Date**: 2026-05-13 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/023-room-assignment-check-in/spec.md`

## Summary

Build the Front Office Room Assignment + Check-in module after Payment Collection. The module adds an Arrivals queue, revises existing Room Assignment and Check-in flows, connects confirmed room-type bookings to actual physical room numbers, validates guest/payment/ID/room readiness, confirms check-in in a single backend transaction, updates assigned rooms to Occupied, records check-in audit data, exposes In-house Guests, and prints a basic registration card.

The MVP reuses the existing `BookingRoomAssignments` table for the requested RoomAssignments concept and existing `RoomStatusHistory` for room status audit history. It adds `CheckInRecords`, new/revised API contracts, readiness checks, assignment release, in-house list, registration card projection, Angular routes/services/components, and tests. Room Move, partial check-in, advanced signature capture, key-card integration, early check-in charges, and checkout remain later modules.

## Technical Context

**Language/Version**: .NET 10/C# backend, Angular 21 frontend, SQL Server with Dapper transaction patterns  
**Primary Dependencies**: ASP.NET Core Web API, Dapper, Microsoft.Data.SqlClient, Angular standalone components/forms/router/HttpClient, existing booking operations, room setup, payment collection, hotel operational/policy/billing settings services  
**Storage**: SQL Server tables `Bookings`, `BookingRoomLines`, `BookingGuests`, `Guests`, `GuestDocuments`, `BookingPayments`, `Rooms`, `RoomTypes`, `Floors`, `Buildings`, `BookingRoomAssignments`, `CheckInRecords`, `RoomStatusHistory`, `BookingStatusHistories`, hotel settings tables  
**Testing**: xUnit backend unit/integration/transaction/OpenAPI tests; Angular service/component/route/validation/error tests; targeted `dotnet test`; `npm test -- --watch=false`; Angular build  
**Target Platform**: Authenticated admin/front-office Angular app and public v1 API usable by future mobile/ops clients  
**Project Type**: Modular monolith web application with backend API and Angular frontend  
**Performance Goals**: Arrivals and in-house list under 800 ms p95 for bounded hotel/date queries; readiness under 500 ms p95; assignment/check-in mutation under 1s p95 with transaction locks  
**Constraints**: Backend-owned assignment/readiness/check-in rules; no duplicate assignment/history operational tables; all check-in writes commit or roll back together; hotel-local operational dates with UTC audit timestamps; MVP requires all rooms assigned before check-in  
**Scale/Scope**: Arrivals list, available-room search, assign/release room, check-in readiness, confirm check-in, check-in audit table, booking/room/history updates, In-house Guests list, registration card projection/print, Booking View tab/action updates, Front Office navigation, tests, operations notes

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C#; frontend remains Angular; API remains reusable by future mobile/ops clients.
- Architecture: PASS. API exposes DTO contracts; Application owns use cases/validation/authorization/readiness decisions; Infrastructure owns SQL/Dapper transactions; Angular consumes typed services.
- API-first: PASS. [contracts/room-assignment-check-in.md](./contracts/room-assignment-check-in.md) defines endpoints, schemas, authorization, validation, conflicts, and error responses before implementation.
- System shape: PASS. Modular monolith is preserved; front-office check-in stays inside booking/room operations boundaries.
- Business rules: PASS. Assignment eligibility, overlap, ID/payment policy, readiness, check-in status transitions, and room occupancy updates are backend-owned.
- Booking integrity: PASS. The design uses existing date-wise inventory model and protects physical room assignment/check-in with serializable transactions, RowVersion, and overlap locks.
- Identity/security: PASS. Endpoints require authenticated Admin/Manager/Staff plus permissions for arrivals, assignment, check-in overrides, registration cards, and in-house list.
- Auditability: PASS. Check-in writes `CheckInRecords`, booking status history, room status history, actor/timestamp fields, and structured logs.
- Quality: PASS. Plan includes backend unit/integration/OpenAPI tests and Angular service/UI/validation/error tests.
- Operations: PASS. Schema/index verification, monitoring signals, rollback notes, and bounded hotel/date query behavior are documented.

## Project Structure

### Documentation (this feature)

```text
specs/023-room-assignment-check-in/
|-- plan.md
|-- spec.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- room-assignment-check-in.md
`-- tasks.md              # Created by task generation
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   `-- Controllers/
|       |-- CheckInController.cs
|       `-- FrontOfficeController.cs              # optional split for arrivals/in-house/card
|-- AtithiSuite.Application/
|   |-- DTOs/Booking/
|   |   `-- CheckInDtos.cs
|   `-- Services/
|       `-- CheckInService.cs
|-- AtithiSuite.Core/
|   `-- Interfaces/
|       `-- ICheckInRepository.cs
`-- AtithiSuite.Infrastructure/
    |-- Repositories/
    |   `-- CheckInRepository.cs
    `-- Persistence/Sql/Booking/
        `-- company-standard-booking-tables.sql

tests/
`-- AtithiSuite.API.Tests/NewReservation/
    |-- FrontOfficeArrivalsTests.cs
    |-- RoomAssignmentTests.cs
    |-- CheckInReadinessTests.cs
    |-- ConfirmCheckInTests.cs
    |-- InHouseGuestsTests.cs
    |-- RegistrationCardTests.cs
    `-- CheckInOpenApiTests.cs

frontend/
`-- src/app/
    |-- app.routes.ts
    |-- core/models/
    |   `-- check-in.model.ts
    |-- core/services/
    |   `-- check-in.service.ts
    |-- features/
    |   `-- check-in/
    |       |-- front-office-arrivals-page.component.ts
    |       |-- room-assignment-page.component.ts
    |       |-- check-in-page.component.ts
    |       |-- in-house-guests-page.component.ts
    |       `-- registration-card-dialog.component.ts
    |-- features/booking-operations/
    |   `-- booking-detail-page.component.ts
    `-- shared/navigation/
        `-- masters-setup-menu.config.ts
```

**Structure Decision**: Extend the existing `CheckIn*` backend and Angular feature area instead of introducing a separate module. Keep the controller split flexible: either revise `CheckInController` or add a `FrontOfficeController` for hotel-scoped arrivals/in-house/registration-card endpoints while keeping DTOs and services contract-first.

## Phase 0: Research

Research completed in [research.md](./research.md).

Key decisions:

- Reuse `BookingRoomAssignments` as the physical room assignment table.
- Read legacy `Active` assignments as active while new writes use `Assigned` and `CheckedIn`.
- Add `CheckInRecords` for actual check-in audit detail.
- Reuse existing `RoomStatusHistory` rather than creating duplicate room history tables.
- Add a readiness API and reuse those backend validations during check-in.
- Require all rooms assigned before MVP check-in.
- Integrate with Payment Collection instead of duplicating payment mutation.
- Treat Registration Card as a printable projection.

## Phase 1: Design & Contracts

Design artifacts:

- [data-model.md](./data-model.md)
- [contracts/room-assignment-check-in.md](./contracts/room-assignment-check-in.md)
- [quickstart.md](./quickstart.md)

### UI Design

Front Office navigation:

```text
Front Office
|-- Arrivals
|-- Room Assignment
|-- Check-in
`-- In-house Guests
```

Arrivals:

```text
Filters: Hotel | Arrival Date | Booking Status | Payment Status | Room Assigned | Search
Summary: Arrivals | Room Assigned | Pending Assignment | Pending Payment
Booking No | Guest | Mobile | Room Type | Rooms | ETA | Payment | ID Proof | Room | Status | Action
```

Room Assignment:

```text
Booking Summary
Available Rooms: Room No | Floor | Bed Type | View | Housekeeping | Maintenance | Action
Selected Rooms: Room No | Room Type | Assigned Guest | Status | Action
[Confirm Assignment] [Release]
```

Check-in:

```text
Booking Summary | Guest Verification | Room Assignment | Payment Verification | Deposit | Additional Details
Readiness checklist with issues/warnings
[Verify Guest] [Assign Room] [Collect Payment] [Confirm Check-in]
```

In-house Guests:

```text
Filters: Hotel | Date | Room Type | Floor | Payment Status | Search
Booking No | Guest | Mobile | Room | Room Type | Check-in | Checkout | Nights | Payment | Balance | Actions
```

Registration Card:

```text
Hotel and guest details
Document, room, stay, occupants, payment summary
Terms and guest/staff signature areas
Print action
```

### Backend Transaction Design

Confirm check-in transaction:

1. Load booking with RowVersion and hotel scope using update lock.
2. Validate booking status is Confirmed.
3. Validate operational date/early or late check-in policy.
4. Validate primary guest, blacklist, and ID proof policy.
5. Validate payment/advance/balance rules and override permissions.
6. Validate all required rooms have active assignments.
7. Lock assigned rooms and revalidate active/vacant/clean-or-inspected/no-maintenance/no-out-of-order state.
8. Insert `CheckInRecords`.
9. Update `BookingRoomAssignments.AssignmentStatus` to CheckedIn.
10. Update `Bookings.BookingStatus` and `CheckedInOnUtc`.
11. Update `Rooms.OccupancyStatus` to Occupied.
12. Insert room status history for each room.
13. Insert booking status history.
14. Commit or roll back all changes.

### API Design

New/revised endpoints:

- `GET /api/v1/hotels/{hotelId}/arrivals`
- `GET /api/v1/bookings/{bookingId}/available-rooms`
- `POST /api/v1/bookings/{bookingId}/room-assignments`
- `POST /api/v1/room-assignments/{assignmentId}/release`
- `GET /api/v1/bookings/{bookingId}/check-in-readiness`
- `POST /api/v1/bookings/{bookingId}/check-in`
- `GET /api/v1/hotels/{hotelId}/in-house-guests`
- `GET /api/v1/bookings/{bookingId}/registration-card`

Existing endpoints may remain as compatibility aliases during migration:

- `GET /api/v1/check-in/arrivals`
- `GET /api/v1/bookings/{bookingId}/room-assignment-options`
- `POST /api/v1/bookings/{bookingId}/assign-room`

### Post-Design Constitution Check

- PASS. The design keeps API-first contracts, Clean Architecture boundaries, backend-owned room/check-in/payment/ID rules, serializable assignment/check-in transactions, authorization and override permissions, RowVersion concurrency, audit/status history, tests, monitoring, and rollback planning.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|--------------------------------------|
| None | N/A | N/A |
