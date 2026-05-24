# Implementation Plan: Walk-in Booking Front-Desk Screen

**Branch**: `019-walk-in-booking` | **Date**: 2026-05-12 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/019-walk-in-booking/spec.md`

## Summary

Build Walk-in Booking as a separate, compact Front Office screen at `/admin/front-office/walk-in` for reception staff who need speed: search/reuse guest, select stay and assign an actual clean vacant room, capture ID proof, collect payment/deposit, and Confirm & Check-in in one flow.

The feature must not create a separate booking model. It reuses the company-standard booking tables and existing booking/check-in concepts: `Bookings`, `BookingRoomLines`, `BookingDailyRates`, `BookingGuests`, `BookingPayments`, `BookingStatusHistories`, `RoomInventories`, `Rooms`, `BookingRoomAssignments`/room assignment support, and `RoomStatusHistory`. Backend services own availability, room assignability, pricing, payment status, inventory mutation, booking status, and room status updates; Angular only presents a fast workflow and usability validation.

## Technical Context

**Language/Version**: .NET 10/C# backend, Angular 21 frontend, SQL Server stored procedures/Dapper  
**Primary Dependencies**: ASP.NET Core Web API, Dapper, Microsoft.Data.SqlClient, Angular standalone components/forms/router/HttpClient, existing availability/quote/new-reservation/check-in services  
**Storage**: SQL Server. Walk-in creation uses shared booking tables plus physical room assignment/status tables. Existing `BookingRoomAssignments` may be upgraded or aliased as the RoomAssignments concept required by the feature; no separate walk-in booking table  
**Testing**: xUnit + ASP.NET Core integration tests; OpenAPI assertions; Angular service/component/route tests; targeted `dotnet test`; `npm test -- --watch=false`; Angular build  
**Target Platform**: Authenticated web admin/front-office Angular app and API; contracts remain mobile-ready  
**Project Type**: Modular monolith web application with backend API and Angular frontend  
**Performance Goals**: One-room walk-in can be completed by trained staff in under 2 minutes; quote/availability/confirm actions stay responsive for 1-14 night stays; transactional confirm path remains under 1s p95 in seeded integration tests  
**Constraints**: Backend-owned pricing/payment/inventory/status rules; physical room required for Confirm & Check-in; checkout date excluded from occupied nights; dirty/occupied/inactive/maintenance rooms must be rejected; all Confirm & Check-in mutations commit or rollback together; no domain entities exposed directly through API  
**Scale/Scope**: One compact front-desk screen, walk-in quote/availability/confirm API contracts, guest search/reuse, ID proof capture metadata, payment capture, physical room assignment, booking detail redirect, success dialog/print action links, tests, operational notes

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C#; frontend remains Angular; API remains reusable by future mobile.
- Architecture: PASS. API exposes contracts/DTOs, Application orchestrates use cases and validation, Infrastructure owns Dapper/SQL transactions, Angular consumes typed services.
- API-first: PASS. [contracts/walk-in-bookings.md](./contracts/walk-in-bookings.md) defines endpoints, schemas, authorization, validation, conflicts, and success behavior before implementation.
- System shape: PASS. Modular monolith is preserved; no microservice or separate backend model is introduced.
- Business rules: PASS. Availability, pricing, tax, payment status, room assignability, inventory, booking status, and room occupancy updates are backend-owned.
- Booking integrity: PASS. Design uses date-wise `RoomInventories`, physical room locks/status checks, transactional booking creation/check-in, rollback tests, and conflict handling for double assignment.
- Identity/security: PASS. Endpoints require authenticated Admin/Manager/Staff and hotel/property scope checks.
- Auditability: PASS. Booking status, payment, room assignment, room status, and inventory changes create history/audit entries with actor/correlation context.
- Quality: PASS. Plan includes backend unit/integration/OpenAPI tests and Angular service/UI/validation/error tests.
- Operations: PASS. Migration impact, monitoring signals, conflict rollback, and route/API rollback are planned.

## Project Structure

### Documentation (this feature)

```text
specs/019-walk-in-booking/
|-- plan.md
|-- spec.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- walk-in-bookings.md
`-- tasks.md              # Created later by /speckit.tasks
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   `-- Controllers/
|       |-- BookingsV1Controller.cs
|       `-- CheckInController.cs
|-- AtithiSuite.Application/
|   |-- DTOs/Booking/
|   |   |-- NewReservationDtos.cs
|   |   |-- CheckInDtos.cs
|   |   `-- WalkInBookingDtos.cs
|   `-- Services/
|       |-- NewReservationService.cs
|       |-- CheckInService.cs
|       `-- WalkInBookingService.cs
|-- AtithiSuite.Core/
|   `-- Interfaces/
|       |-- INewReservationRepository.cs
|       |-- ICheckInRepository.cs
|       `-- IWalkInBookingRepository.cs
`-- AtithiSuite.Infrastructure/
    |-- Persistence/Sql/Booking/
    |   |-- company-standard-booking-tables.sql
    |   |-- sp_CreateBooking.sql
    |   `-- sp_CreateWalkInBooking.sql        # optional only if create proc is not extended
    `-- Repositories/
        |-- NewReservationRepository.cs
        |-- CheckInRepository.cs
        `-- WalkInBookingRepository.cs

tests/
`-- AtithiSuite.API.Tests/NewReservation/
    |-- WalkInBookingValidationTests.cs
    |-- WalkInBookingEndpointsTests.cs
    |-- WalkInBookingTransactionTests.cs
    |-- WalkInBookingRoomStatusTests.cs
    `-- WalkInBookingOpenApiTests.cs

frontend/
`-- src/app/
    |-- app.routes.ts
    |-- core/models/
    |   `-- walk-in-booking.model.ts
    |-- core/services/
    |   `-- walk-in-booking.service.ts
    `-- features/walk-in-booking/
        |-- walk-in-booking-page.component.ts
        `-- walk-in-booking-page.component.spec.ts
```

**Structure Decision**: Use a dedicated Angular feature and typed service for the fast screen, while backend implementation may reuse `NewReservationService`/`CheckInService` internals where that keeps the shared booking model intact. Prefer a dedicated `POST /api/v1/bookings/walk-in` orchestration boundary so the UI has a small practical contract, but persist through the same booking and check-in tables.

## Phase 0: Research

Research completed in [research.md](./research.md).

Key decisions:

- Walk-in is a separate UI/use-case contract, not a separate booking domain model.
- Use `POST /api/v1/bookings/walk-in` for the first version; keep quote and room availability endpoints explicit.
- Reuse/upgrade existing `BookingRoomAssignments` and `RoomStatusHistory` rather than creating a parallel assignment table if the existing table can support required statuses.
- Backend confirms room assignability using physical room status and inventory locks at final submit time.
- Confirm & Check-in runs as one transaction and returns the same booking detail identity as New Reservation.

## Phase 1: Design & Contracts

Design artifacts:

- [data-model.md](./data-model.md)
- [contracts/walk-in-bookings.md](./contracts/walk-in-bookings.md)
- [quickstart.md](./quickstart.md)

### UI Design

The Angular screen is a single compact workspace, not the New Reservation wizard:

```text
Walk-in Booking                                      Status: New
Hotel: [Atithi Grand Pune v]

Guest Search
Stay & Room                  | Booking Summary
Guest & ID Proof             | Hotel / Room / Guest / Dates / Nights
Price Summary + Payment      | Total / Paid / Balance

[Check Availability] [Save as Reservation] [Confirm Booking] [Confirm & Check-in] [Cancel]
```

Required sections:

- Guest Search: mobile number, document number, search existing guest.
- Stay & Room: hotel, check-in date/time, checkout, nights, party counts, room type, rate plan, assignable physical room, extra bed, special request.
- Guest & ID Proof: primary guest/customer fields, nationality/address, document type/number/upload metadata, vehicle number, remarks.
- Price Summary: backend quote totals only.
- Payment: payment option, method, paid amount, deposit, transaction reference, remarks.
- Actions: Check Availability, Save as Reservation, Confirm Booking, Confirm & Check-in, Cancel.

### Backend Transaction Design

Confirm & Check-in must:

1. Validate active hotel, operational settings, booking policy, and billing settings.
2. Validate dates, stayed nights, room type, rate plan, and backend quote.
3. Lock and validate `RoomInventories` for every stayed date, excluding checkout date.
4. Lock and validate selected `Rooms` row: active, vacant, clean/inspected, no maintenance, available for booking.
5. Validate/reuse/create customer and primary adult guest; validate ID proof and blacklist rules.
6. Validate payment option/method/amount/reference and derive payment status.
7. Generate booking number and receipt number if payment succeeds.
8. Insert shared booking header, room line, daily rate rows, booking guest mapping, guest document, payment, and status history.
9. Update inventory booked rooms.
10. Insert/update room assignment with checked-in status.
11. Update `Rooms.OccupancyStatus = Occupied` while preserving allowed housekeeping values.
12. Insert `RoomStatusHistory`.
13. Commit, or rollback everything on any failure.

### API Design

Recommended v1 endpoints:

- `POST /api/v1/bookings/walk-in/quote`
- `POST /api/v1/bookings/walk-in/check-availability`
- `POST /api/v1/bookings/walk-in`
- `GET /api/v1/guests/search?mobileNumber=&documentNumber=`

Successful final action redirects Angular to:

```text
/admin/front-office/bookings/{bookingId}/view
```

### Post-Design Constitution Check

- PASS. The design keeps API-first contracts, Clean Architecture boundaries, backend-owned booking rules, date-wise inventory, transactional room assignment/check-in, audit history, authorization, tests, and operational rollback planning.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|--------------------------------------|
| Dedicated walk-in API boundary | Front desk needs a small fast contract with immediate room assignment and check-in semantics | Reusing the seven-step reservation payload directly would leak wizard complexity into a speed-critical workflow |
| Room assignment table/status upgrade | Confirm & Check-in needs durable physical room assignment lifecycle states (`CheckedIn`, `Released`, etc.) | Storing only `AssignedRoomId` on `Bookings` cannot support history, changes, multiple rooms, or audit-safe check-in operations |
