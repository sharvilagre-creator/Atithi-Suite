# Implementation Plan: Booking List and Booking View/Edit

**Branch**: `019-walk-in-booking` | **Date**: 2026-05-13 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/020-booking-list-view-edit/spec.md`

## Summary

Build the Front Office Booking List, Booking View, and low-risk Booking Edit module for Admin/Manager/Staff users. The module adds `/admin/front-office/bookings`, `/admin/front-office/bookings/{bookingId}/view`, and `/admin/front-office/bookings/{bookingId}/edit` as operational screens backed by v1 APIs for hotel-scoped search, filtered summaries, full detail load, quick view, and safe status-aware edits.

The MVP is intentionally read-heavy and low-risk: list/search/filter/paginate/sort, summary cards, quick drawer, full booking detail tabs, readonly payments, status history, customer edit, guest edit, notes/request/source-reference edits. High-risk date, room, rate, and amount changes are designed behind modification quote/apply contracts but apply-modification remains a later transactional slice.

## Technical Context

**Language/Version**: .NET 10/C# backend, Angular 21 frontend, SQL Server with Dapper/EF Core patterns already present  
**Primary Dependencies**: ASP.NET Core Web API, Dapper, Microsoft.Data.SqlClient, Angular standalone components/forms/router/HttpClient, existing booking/quote/walk-in/check-in DTO and service patterns  
**Storage**: SQL Server shared booking tables: `Bookings`, `Customers`, `Guests`, `BookingGuests`, `BookingRoomLines`, `BookingDailyRates`, `BookingPayments`, `BookingSources`, `RoomTypes`, `RatePlans`, `GuestDocuments`, `BookingStatusHistories`  
**Testing**: xUnit backend unit/integration/OpenAPI tests; Angular service/component/route/validation/error tests; targeted `dotnet test`; `npm test -- --watch=false`; Angular build  
**Target Platform**: Authenticated admin/front-office Angular app and public v1 API usable by future mobile/ops clients  
**Project Type**: Modular monolith web application with backend API and Angular frontend  
**Performance Goals**: 25-row booking list page with summary under 800 ms p95 in seeded integration tests; detail page loads all MVP tabs from one initial API response; bounded date ranges prevent unbounded scans  
**Constraints**: Backend-owned permissions, hotel scope, date-type logic, payment totals, RowVersion concurrency, status-based edit rules, source reference uniqueness, primary guest validation; Angular performs usability validation only  
**Scale/Scope**: One operational list page, quick-view drawer, view page, edit page, list/detail/edit API contracts, read-side index verification, MVP tests, operational notes

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C#; frontend remains Angular; API remains reusable by future mobile/ops clients.
- Architecture: PASS. API exposes DTO contracts; Application owns use cases/validation/authorization decisions; Infrastructure owns SQL/Dapper/EF persistence; Angular consumes typed services.
- API-first: PASS. [contracts/booking-list-view-edit.md](./contracts/booking-list-view-edit.md) defines endpoints, schemas, authorization, validation, conflicts, and future modification contracts before implementation.
- System shape: PASS. Modular monolith is preserved; no microservice or separate booking data model is introduced.
- Business rules: PASS. Date-type search logic, payment totals, status-based edit permissions, RowVersion checks, primary guest rules, duplicate source reference checks, and future modification rules are backend-owned.
- Booking integrity: PASS. MVP avoids direct inventory-changing edits. Future apply-modification is explicitly transaction-bound with availability, inventory, daily-rate, totals, payment-status, and history updates.
- Identity/security: PASS. Endpoints require authenticated Admin/Manager/Staff and permission/hotel-scope checks such as `booking.list`, `booking.view`, `booking.edit`, `booking.modify-guest`, and `booking.modify-customer`.
- Auditability: PASS. Basic edits require actor/timestamp audit or history entries where applicable; major modification design requires history/audit entries before enablement.
- Quality: PASS. Plan includes backend unit/integration/OpenAPI tests and Angular service/UI/validation/error tests.
- Operations: PASS. Index verification, monitoring signals, rollback notes, and date range limits are documented.

## Project Structure

### Documentation (this feature)

```text
specs/020-booking-list-view-edit/
|-- plan.md
|-- spec.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- booking-list-view-edit.md
`-- tasks.md              # Created later by /speckit.tasks
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   `-- Controllers/
|       `-- BookingsV1Controller.cs
|-- AtithiSuite.Application/
|   |-- DTOs/Booking/
|   |   `-- BookingOperationsDtos.cs
|   `-- Services/
|       `-- BookingOperationsService.cs
|-- AtithiSuite.Core/
|   `-- Interfaces/
|       `-- IBookingOperationsRepository.cs
`-- AtithiSuite.Infrastructure/
    |-- Repositories/
    |   `-- BookingOperationsRepository.cs
    `-- Persistence/Sql/Booking/
        `-- company-standard-booking-tables.sql

tests/
`-- AtithiSuite.API.Tests/NewReservation/
    |-- BookingListEndpointsTests.cs
    |-- BookingDetailEndpointsTests.cs
    |-- BookingEditEndpointsTests.cs
    |-- BookingOperationsOpenApiTests.cs
    `-- BookingModificationQuoteTests.cs

frontend/
`-- src/app/
    |-- app.routes.ts
    |-- core/models/
    |   `-- booking-operations.model.ts
    |-- core/services/
    |   |-- booking-operations.service.ts
    |   `-- booking-operations.service.spec.ts
    `-- features/booking-operations/
        |-- booking-list-page.component.ts
        |-- booking-list-page.component.spec.ts
        |-- booking-detail-page.component.ts
        |-- booking-detail-page.component.spec.ts
        |-- booking-edit-page.component.ts
        `-- booking-edit-page.component.spec.ts
```

**Structure Decision**: Use a dedicated booking-operations feature/service/model set rather than expanding the customer-facing `frontend/src/app/core/services/booking.service.ts` shape. Backend can add `BookingOperations*` DTO/service/repository types and attach routes to `BookingsV1Controller` to preserve the v1 booking API boundary. SQL uses the shared company-standard booking tables and adds/verifies indexes only; no new booking table is required for MVP.

## Phase 0: Research

Research completed in [research.md](./research.md).

Key decisions:

- Use a dedicated operational booking read/edit module.
- Use `/api/v1/hotels/{hotelId}/bookings` for hotel-scoped list search.
- Use `GET /api/v1/bookings/{bookingId}` as one full initial detail endpoint.
- MVP allows only low-risk edits and blocks direct date/room/rate/amount mutation.
- Future major modifications use quote then transactional apply.
- Summary cards are computed from the active filtered dataset.
- SQL indexes are verified or added before implementation.

## Phase 1: Design & Contracts

Design artifacts:

- [data-model.md](./data-model.md)
- [contracts/booking-list-view-edit.md](./contracts/booking-list-view-edit.md)
- [quickstart.md](./quickstart.md)

### UI Design

Booking List is the first screen at `/admin/front-office/bookings`:

```text
Booking List
[New Reservation] [Walk-in Booking] [Export] [Refresh]

Filters:
Hotel | Date Type | From Date | To Date | Booking Status | Payment Status
Booking Source | Room Type | Customer Type | Booking Type | Search
[Search] [Reset] [Today] [This Week] [This Month] ...

Summary:
Total | Confirmed | Checked-in | Cancelled | No-show | Unpaid | Partially Paid | Revenue | Paid | Balance

Grid:
Booking No | Guest | Mobile | Hotel | Check-in | Checkout | Nights | Room Type | Rooms
Adults/Children | Grand Total | Paid | Balance | Source | Type | Status | Payment | Created | Actions
```

Quick filter buttons:

- Today
- Tomorrow
- This Week
- This Month
- Arrivals Today
- Departures Today
- In-house Today
- Unpaid
- Hold Bookings
- Pending Payment
- Cancelled
- No-show

Booking View at `/admin/front-office/bookings/{bookingId}/view`:

- Header: booking number, booking status, payment status, guest, mobile, hotel, dates, nights, grand total, paid, balance.
- Actions: Edit, Back to List; future print/send/payment/cancel/check-in/checkout actions disabled or hidden unless available.
- Tabs: Summary, Stay & Rooms, Customer, Guests, Price Breakdown, Payments, Documents, Notes & Requests, Status History.

Booking Edit at `/admin/front-office/bookings/{bookingId}/edit`:

- Tab-based edit: Stay & Rooms (readonly for MVP high-risk fields), Customer, Guests, Price & Policy (readonly), Payment Option (readonly or limited), Notes.
- Save low-risk edits only. Major edits show or prepare quote/preview but do not directly mutate.

### Backend Read Design

List query must:

1. Validate hotel scope, date range, date type, pagination, and sort allowlist.
2. Apply date-type predicates:
   - CheckIn: `b.CheckInDate >= @FromDate AND b.CheckInDate <= @ToDate`
   - Checkout: `b.CheckoutDate >= @FromDate AND b.CheckoutDate <= @ToDate`
   - Stay: `b.CheckInDate <= @ToDate AND b.CheckoutDate > @FromDate`
   - Created/Cancelled/NoShow: use corresponding timestamp/date columns if present; otherwise return validation error or implement only when schema supports it.
3. Apply optional status/source/type/customer/room filters.
4. Apply search over booking number, guest name, mobile, customer mobile, and email.
5. Compute page rows and summary from same filtered CTE/query.

Detail query must load a booking by id with hotel access check and return the full tab model in one response.

### Backend Edit Design

Basic edits must:

1. Load booking with RowVersion and hotel scope.
2. Validate permission and booking status.
3. Reject direct changes to financial totals, dates, room type/count, and rate plan.
4. Validate duplicate source reference, customer/guest blacklist, primary adult guest, and one primary guest rules.
5. Save allowed fields with actor/timestamp.
6. Add history/audit entries where applicable.
7. Return updated detail.

Major modification apply remains future and must be transaction-bound.

### API Design

MVP endpoints:

- `GET /api/v1/hotels/{hotelId}/bookings`
- `GET /api/v1/bookings/{bookingId}`
- `PUT /api/v1/bookings/{bookingId}/basic`
- `PUT /api/v1/bookings/{bookingId}/customer`
- `PUT /api/v1/bookings/{bookingId}/guests`

Future/designed endpoints:

- `POST /api/v1/bookings/{bookingId}/modification-quote`
- `POST /api/v1/bookings/{bookingId}/apply-modification`

### Post-Design Constitution Check

- PASS. The design keeps API-first contracts, Clean Architecture boundaries, backend-owned booking rules, bounded queries, status/permission-based edits, RowVersion concurrency, authorization, audit/history planning, tests, and operational rollback planning.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|--------------------------------------|
| None | N/A | N/A |
