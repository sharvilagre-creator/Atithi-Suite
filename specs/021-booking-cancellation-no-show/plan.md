# Implementation Plan: Booking Cancellation + No-show

**Branch**: `021-booking-cancellation-no-show` | **Date**: 2026-05-13 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/021-booking-cancellation-no-show/spec.md`

## Summary

Build the Front Office Booking Cancellation + No-show module after Booking List + View/Edit. The module adds backend-owned cancellation/no-show quotes, transactional status changes, inventory release, financial refund/balance calculations, audit snapshots, status history, No-show Pending, and cancelled/no-show list presets.

The design reuses the company-standard booking model and existing policy tables. `Bookings`, `BookingRoomLines`, `RoomInventories`, `BookingPayments`, `CancellationPolicies`, `HotelBookingPolicySettings`, `RatePlans`, and `BookingStatusHistories` remain authoritative. Two detail tables, `BookingCancellations` and `BookingNoShows`, store immutable snapshots so policy/amount history survives later booking, payment, or policy changes.

## Technical Context

**Language/Version**: .NET 10/C# backend, Angular 21 frontend, SQL Server with Dapper transaction patterns  
**Primary Dependencies**: ASP.NET Core Web API, Dapper, Microsoft.Data.SqlClient, Angular standalone components/forms/router/HttpClient, existing booking operations and quote services  
**Storage**: SQL Server shared booking tables plus `BookingCancellations` and `BookingNoShows`; verify existing `Bookings` cancellation/no-show fields and `RoomInventories` date-wise inventory  
**Testing**: xUnit backend unit/integration/transaction/OpenAPI tests; Angular service/component/route/validation/error tests; targeted `dotnet test`; `npm test -- --watch=false`; Angular build  
**Target Platform**: Authenticated admin/front-office Angular app and public v1 API usable by future mobile/ops clients  
**Project Type**: Modular monolith web application with backend API and Angular frontend  
**Performance Goals**: Cancellation/no-show quote under 500 ms p95 in seeded tests; mutation transaction under 1s p95 for 1-14 night bookings; no-show candidate list under 800 ms p95 for a bounded hotel/date query  
**Constraints**: Backend-owned policy, payment, status, inventory, authorization, and RowVersion rules; checkout date excluded from inventory release; refund processing out of scope; no domain entities exposed through API  
**Scale/Scope**: Cancellation quote/cancel, no-show candidates, no-show quote/mark no-show, snapshot schema, Front Office navigation entries, modal actions from Booking View, Booking List filters/presets, tests, operations notes

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C#; frontend remains Angular; API remains reusable by future mobile/ops clients.
- Architecture: PASS. API exposes DTO contracts; Application owns use cases/validation/authorization decisions; Infrastructure owns SQL/Dapper transactions; Angular consumes typed services.
- API-first: PASS. [contracts/booking-cancellation-no-show.md](./contracts/booking-cancellation-no-show.md) defines endpoints, schemas, authorization, validation, conflicts, and error responses before implementation.
- System shape: PASS. Modular monolith is preserved; cancellation/no-show stays inside the booking module boundary.
- Business rules: PASS. Cancellation/no-show policy selection, charge calculation, refund/balance calculation, inventory release, and status transitions are backend-owned.
- Booking integrity: PASS. Design releases date-wise inventory inside a transaction, excludes checkout date, uses RowVersion/concurrency validation, and prevents negative `BookedRooms`.
- Identity/security: PASS. Endpoints require authenticated Admin/Manager/Staff plus permissions such as `booking.cancel`, `booking.no-show`, `booking.view-cancelled`, and `booking.view-no-show`.
- Auditability: PASS. Mutations insert status history and snapshot rows with actor, timestamp, reason/remarks, policy, amounts, and inventory release result.
- Quality: PASS. Plan includes backend unit/integration/OpenAPI tests and Angular service/UI/validation/error tests.
- Operations: PASS. Schema migration impact, monitoring signals, rollback notes, and bounded candidate query behavior are documented.

## Project Structure

### Documentation (this feature)

```text
specs/021-booking-cancellation-no-show/
|-- plan.md
|-- spec.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- booking-cancellation-no-show.md
`-- tasks.md              # Created by task generation
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   `-- Controllers/
|       `-- BookingsV1Controller.cs
|-- AtithiSuite.Application/
|   |-- DTOs/Booking/
|   |   |-- BookingOperationsDtos.cs
|   |   `-- BookingLifecycleDtos.cs
|   `-- Services/
|       |-- BookingOperationsService.cs
|       `-- BookingLifecycleService.cs
|-- AtithiSuite.Core/
|   `-- Interfaces/
|       `-- IBookingLifecycleRepository.cs
`-- AtithiSuite.Infrastructure/
    |-- Repositories/
    |   `-- BookingLifecycleRepository.cs
    `-- Persistence/Sql/Booking/
        `-- company-standard-booking-tables.sql

tests/
`-- AtithiSuite.API.Tests/NewReservation/
    |-- BookingCancellationQuoteTests.cs
    |-- BookingCancellationTransactionTests.cs
    |-- BookingNoShowCandidateTests.cs
    |-- BookingNoShowTransactionTests.cs
    |-- BookingLifecycleAuthorizationTests.cs
    `-- BookingLifecycleOpenApiTests.cs

frontend/
`-- src/app/
    |-- app.routes.ts
    |-- core/models/
    |   |-- booking-operations.model.ts
    |   `-- booking-lifecycle.model.ts
    |-- core/services/
    |   |-- booking-operations.service.ts
    |   `-- booking-lifecycle.service.ts
    `-- features/
        |-- booking-operations/
        |   |-- booking-detail-page.component.ts
        |   `-- booking-list-page.component.ts
        `-- booking-lifecycle/
            |-- cancel-booking-dialog.component.ts
            |-- mark-no-show-dialog.component.ts
            `-- no-show-pending-page.component.ts
```

**Structure Decision**: Add a focused `BookingLifecycle*` service/repository/model set for status-changing actions while reusing `BookingsV1Controller` and the existing booking-operations list/detail UI. This keeps lifecycle mutations separate from read/edit operations without creating a separate booking domain model.

## Phase 0: Research

Research completed in [research.md](./research.md).

Key decisions:

- Use quote-then-confirm for both cancellation and no-show.
- Add `BookingCancellations` and `BookingNoShows` snapshot tables before production.
- Reuse `CancellationPolicies` for both cancellation and no-show policies.
- Release all stayed-date inventory for cancelled confirmed bookings and first-version no-shows.
- Mark refund due but defer actual refund processing to Payment Collection/refund work.
- No-show first version allows only Confirmed bookings with check-in date today or past.
- Reuse Booking List filters for Cancelled and NoShow lists, plus add No-show Pending as a dedicated queue.

## Phase 1: Design & Contracts

Design artifacts:

- [data-model.md](./data-model.md)
- [contracts/booking-cancellation-no-show.md](./contracts/booking-cancellation-no-show.md)
- [quickstart.md](./quickstart.md)

### UI Design

Front Office navigation:

```text
Front Office
|-- Booking List
|-- Cancelled Bookings
|-- No-show Bookings
`-- No-show Pending
```

Booking View header actions:

- Cancel Booking: visible for Draft, Hold, PendingPayment, Confirmed.
- Mark No-show: visible for Confirmed when check-in date is today or past.
- Cancelled/NoShow bookings show View and Status History only.

Cancel modal:

```text
Cancel Booking
Booking Number | Guest | Check-in | Checkout | Booking Status | Payment Status
Cancellation Policy
Paid Amount | Cancellation Charge | Refund Due | Balance to Collect
Cancellation Reason * | Remarks
[Preview Charges] [Confirm Cancellation] [Close]
```

No-show Pending page:

```text
No-show Pending
Hotel | Date
Booking No | Guest | Mobile | Check-in | ETA | Payment | Status | Action
```

No-show modal:

```text
Mark as No-show
Booking Number | Guest | Check-in | Checkout
No-show Policy
Grand Total | Paid Amount | No-show Charge | Balance to Collect | Refund Due
Remarks *
[Preview Charges] [Confirm No-show] [Close]
```

### Backend Transaction Design

Cancel booking transaction:

1. Load booking with RowVersion and hotel scope.
2. Validate `booking.cancel` and allowed status.
3. Resolve cancellation policy from rate plan then hotel default.
4. Recalculate cancellation charge, paid amount, refund due, and balance to collect.
5. Lock and release `RoomInventories` for stayed dates if inventory is blocked.
6. Update `Bookings` status, cancellation fields, refund due, payment status, modified actor/timestamp.
7. Update `BookingRoomLines` to Cancelled.
8. Insert `BookingCancellations` snapshot.
9. Insert `BookingStatusHistories`.
10. Commit or roll back all changes.

Mark no-show transaction:

1. Load booking with RowVersion and hotel scope.
2. Validate `booking.no-show`, Confirmed status, and `CheckInDate <= selected/current hotel date`.
3. Resolve no-show policy from rate plan then hotel default.
4. Recalculate no-show charge, paid amount, refund due, and balance to collect.
5. Lock and release `RoomInventories` for stayed dates.
6. Update `Bookings` status, no-show fields, refund due, payment status, modified actor/timestamp.
7. Update `BookingRoomLines` to NoShow.
8. Insert `BookingNoShows` snapshot.
9. Insert `BookingStatusHistories`.
10. Commit or roll back all changes.

### API Design

New endpoints:

- `POST /api/v1/bookings/{bookingId}/cancellation-quote`
- `POST /api/v1/bookings/{bookingId}/cancel`
- `GET /api/v1/hotels/{hotelId}/bookings/no-show-candidates?date=2026-05-13`
- `POST /api/v1/bookings/{bookingId}/no-show-quote`
- `POST /api/v1/bookings/{bookingId}/mark-no-show`

Existing endpoints reused:

- `GET /api/v1/hotels/{hotelId}/bookings?bookingStatus=Cancelled`
- `GET /api/v1/hotels/{hotelId}/bookings?bookingStatus=NoShow`
- `GET /api/v1/bookings/{bookingId}`

### Post-Design Constitution Check

- PASS. The design keeps API-first contracts, Clean Architecture boundaries, backend-owned lifecycle rules, date-wise inventory release, authorization, RowVersion concurrency, audit snapshots/history, tests, and operational rollback planning.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|--------------------------------------|
| Snapshot tables for cancellation/no-show | Finance and audit need immutable policy/amount/reason snapshots even if policy or booking amounts change later | Storing only fields on `Bookings` loses exact calculation history and makes refund/payment audit weaker |
