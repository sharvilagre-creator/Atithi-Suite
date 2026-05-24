# Implementation Plan: New Reservation / Booking Module

**Branch**: `014-source-channel-masters` | **Date**: 2026-05-11 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/018-new-reservation-booking/spec.md`, updated by the expanded New Reservation / Booking functional design supplied on 2026-05-11.

> Note: `.specify/scripts/powershell/setup-plan.ps1 -Json` reported branch `014-source-channel-masters` while writing the `018-new-reservation-booking` plan directory. Keep implementation work scoped to the `018` feature artifacts unless the branch is corrected before coding.

## Summary

Modify the existing New Reservation / Booking module into a front-office reservation wizard that supports front desk, phone, corporate, travel agent, OTA manual entry, customer website backend-equivalent, and future walk-in flows while saving into the same company-standard booking tables.

The implementation keeps backend authority for availability, pricing, tax, discount, payment status, booking status, inventory mutation, and booking number generation. Angular provides a seven-step workflow and live summary, but final quote and confirmation are recalculated and validated by the backend. Normal reservations book room type and rate plan only; physical room assignment is deferred until check-in except for walk-in or immediate check-in flows.

## Technical Context

**Language/Version**: .NET 10/C# backend, Angular 21 frontend, SQL Server stored procedures  
**Primary Dependencies**: ASP.NET Core Web API, Dapper, Microsoft.Data.SqlClient, Angular forms/router/HttpClient, existing availability and booking quote modules  
**Storage**: SQL Server. Create path calls existing `dbo.sp_CreateBooking`; confirmation uses Dapper transaction code or a stored procedure. No Entity Framework on create/confirm writes  
**Testing**: xUnit + ASP.NET Core integration tests; Angular service/component tests; `dotnet build`, targeted `dotnet test`, `npm run build`  
**Target Platform**: Web app and API, mobile/customer website ready v1 HTTP contracts  
**Project Type**: Modular monolith web application with backend API and Angular frontend  
**Performance Goals**: Availability/quote/create should remain responsive for typical 1-14 night reservations; booking create/confirm under 1s p95 in seeded integration tests  
**Constraints**: Preserve `dbo.sp_CreateBooking`; use Dapper for create/confirm; transaction must rollback every booking/customer/guest/payment/status/inventory mutation on failure; checkout date excluded from occupied nights; backend must recalculate price before confirmation  
**Scale/Scope**: Seven-step reservation UI, source-specific field behavior, booking/customer/guest/payment/status models, transactional inventory update, booking number sequence, API contracts, tests and operational notes

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C#; frontend remains Angular; mobile/customer website can consume the same v1 contracts.
- Architecture: PASS. API exposes DTOs/contracts, Application orchestrates validation/use cases, Infrastructure owns Dapper/stored procedure calls.
- API-first: PASS. [contracts/bookings.md](./contracts/bookings.md) documents create/quote/confirm shape, auth, errors, status rules, and database expectations.
- System shape: PASS. Modular monolith remains; no microservices introduced.
- Business rules: PASS. Availability, quote, final pricing, payment state, status transition, inventory mutation, OTA duplicate checking, and booking number generation are backend-owned.
- Booking integrity: PASS. Plan requires date-wise `RoomInventories`, SQL transaction, row locks/rowversion, rollback, checkout-date exclusion, and concurrency tests.
- Identity/security: PASS. API requires authenticated Admin/Manager/Staff and hotel/property scope for staff operations.
- Auditability: PASS. `BookingStatusHistories`, payment/status traces, actor ids, correlation ids, and non-sensitive logs are required.
- Quality: PASS. Plan includes backend validation/integration/concurrency/OpenAPI tests and Angular service/UI/validation/error tests.
- Operations: PASS. Migration/procedure impact, monitoring, rollback, and route-disable strategy are documented.

## Project Structure

### Documentation (this feature)

```text
specs/018-new-reservation-booking/
|-- plan.md
|-- spec.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- bookings.md
`-- tasks.md
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   `-- Controllers/
|       `-- BookingsV1Controller.cs
|-- AtithiSuite.Application/
|   |-- DTOs/Booking/
|   |   |-- NewReservationDtos.cs
|   |   `-- BookingQuoteDtos.cs
|   `-- Services/
|       |-- NewReservationService.cs
|       `-- BookingQuoteService.cs
|-- AtithiSuite.Core/
|   `-- Interfaces/
|       `-- INewReservationRepository.cs
`-- AtithiSuite.Infrastructure/
    |-- Persistence/Sql/Booking/
    |   |-- company-standard-booking-tables.sql
    |   |-- tvp_BookingInputs.sql
    |   `-- sp_CreateBooking.sql
    `-- Repositories/
        `-- NewReservationRepository.cs

database/
|-- AtithiSuite_V1 database entire schema_and_data.sql
|-- [sp_CreateBooking].sql
|-- company_standard_booking_tables.sql
`-- new_reservation_booking_notes.md

tests/
`-- AtithiSuite.API.Tests/NewReservation/

frontend/
`-- src/app/
    |-- core/models/new-reservation.model.ts
    |-- core/services/new-reservation.service.ts
    |-- core/services/availability-search.service.ts
    |-- core/services/booking-quote.service.ts
    `-- features/new-reservation/new-reservation-page.component.ts
```

**Structure Decision**: Use the existing Clean Architecture projects. Put SQL DDL/TVP/procedure scripts under `src/AtithiSuite.Infrastructure/Persistence/Sql/Booking/`, keep root `database/` scripts in sync for deployment/reference, and keep the Angular reservation screen as a feature-owned standalone route under `frontend/src/app/features/new-reservation/`.

## Phase 0: Research

Research completed in [research.md](./research.md).

Key decisions:

- Preserve `dbo.sp_CreateBooking` and extend its contract for the company-standard tables.
- Treat booking type, booking source, and customer type as separate fields with separate validation.
- Use physical `dbo.RoomInventories` for availability locking and `BookedRooms` updates.
- Use `dbo.HotelNumberSequences` with a locked sequence row in the same transaction.
- Use TVPs for room lines, daily rates, guest mappings/documents, and payment metadata.
- Keep normal reservations at room-type/rate-plan level; defer physical room assignment until check-in except walk-in/immediate check-in.

## Phase 1: Design & Contracts

Design artifacts:

- [data-model.md](./data-model.md)
- [contracts/bookings.md](./contracts/bookings.md)
- [quickstart.md](./quickstart.md)

### Wizard Design

Angular New Reservation uses seven steps with a right-side summary that updates after each step:

1. Stay Details: hotel, booking type, booking source, source reference, corporate/agent context, dates, party counts, rooms, promo, expected arrival, special request.
2. Room Selection: availability search, room type, rate plan, room count, guest count, extra bed, preference, selected room lines.
3. Customer / Booker Details: customer type, existing customer search, billing/contact/tax fields, VIP/blacklist warning.
4. Guest Details: same-as-customer, one primary adult guest, multiple guests, optional document metadata based on hotel policy.
5. Price Summary: backend quote totals and daily rate breakdown only; Angular does not authoritatively calculate totals.
6. Payment: PayNow, PayAtHotel, Hold, CorporateCredit, TravelAgentCredit, NoPayment with method/reference validation.
7. Review & Confirm: Save Draft, Hold Booking, Confirm Booking, Confirm & Check-in, Cancel.

### Source Behavior

- Website/Mobile App: email and mobile required; promo/online payment visible; staff-only/manual discount hidden.
- Front Desk/Phone: mobile required; email optional; expected arrival/staff remarks and pay-at-hotel allowed if billing settings allow.
- Walk-in: compact flow can be separate; check-in date defaults to current hotel date; physical room and ID proof are required for immediate check-in.
- Corporate: `CorporateCustomerId` required; company billing and credit terms checked; corporate rate plan may apply.
- Travel Agent: `TravelAgentId` required; agent reference/voucher/commission/payment terms captured.
- OTA: OTA partner required; `SourceReferenceNumber` required; duplicate hotel/source/reference is rejected; OTA payment/commission captured where supported.

### Backend Transaction Design

`dbo.sp_CreateBooking` must:

1. Set `XACT_ABORT ON`.
2. Start one SQL Server transaction.
3. Validate active hotel, operational policy, billing policy, source/type/customer-type requirements, dates, guests, room/rate plan, promo, tax, quote, and payment rules.
4. Lock and increment `HotelNumberSequences` for `(HotelId, SequenceType = 'Booking')`.
5. Lock `RoomInventories` rows for every stayed date and selected room type.
6. Reject missing inventory, stop-sell, inactive rows, duplicate OTA references, missing rates, or insufficient availability.
7. Insert or reuse `Customers`.
8. Insert or reuse `Guests` and optional `GuestDocuments`.
9. Insert `Bookings`, `BookingRoomLines`, `BookingDailyRates`, `BookingGuests`, optional `BookingPayments`, and initial `BookingStatusHistories`.
10. Update `RoomInventories.BookedRooms` only for stayed dates; checkout date is excluded.
11. Commit; rollback every mutation on any failure.

### API Design

MVP endpoints:

- `POST /api/v1/bookings/quote`
- `POST /api/v1/bookings`

Full module endpoints:

- `POST /api/v1/availability/search`
- `POST /api/v1/bookings/draft`
- `PUT /api/v1/bookings/{bookingId}/draft`
- `POST /api/v1/bookings/{bookingId}/confirm`
- `GET /api/v1/bookings/{bookingId}`
- `GET /api/v1/hotels/{hotelId}/bookings`
- `GET /api/v1/customers/search?mobile=&email=`
- `POST /api/v1/customers`
- `GET /api/v1/guests/search?mobile=&documentNumber=`
- `POST /api/v1/guests`
- `POST /api/v1/bookings/{bookingId}/payments`

### Post-Design Constitution Check

- PASS. The design preserves API-first modular monolith structure, backend-owned booking rules, Dapper/stored procedure write path, physical date-wise `RoomInventories`, transactional confirmation, OpenAPI contract, tests, monitoring, and rollback.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|--------------------------------------|
| Large schema/procedure expansion | The reservation flow must support direct, phone, staff, corporate, travel agent, OTA, website-equivalent, and walk-in scenarios with audit-safe booking history | Keeping legacy booking fields cannot support customer-vs-guest separation, daily rate snapshots, documents, payment lifecycle, source references, or status history |
| Stored procedure expansion | The existing create path must keep `dbo.sp_CreateBooking`, and booking must be transactional across sequence, inventory, customer, guest, payment, status, and booking tables | App-side row-by-row writes would make rollback/concurrency harder and would violate the required procedure boundary |
