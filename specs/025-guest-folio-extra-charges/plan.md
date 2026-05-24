# Implementation Plan: Guest Folio + Extra Charges Module

**Branch**: `025-guest-folio-extra-charges` | **Date**: 2026-05-13 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/025-guest-folio-extra-charges/spec.md`

## Summary

Build the Guest Folio + Extra Charges module after Room Assignment/Check-in and before Checkout + Invoice. The module creates one open main folio for each checked-in booking, shows the guest's running account, lets staff post and void extra charges, reads room charges from `BookingDailyRates`, reads payments/refunds from `BookingPayments`, recalculates folio balance on the backend, and prints a provisional folio statement.

MVP deliberately avoids split folios, company folios, night audit room-charge posting, POS auto-posting, accounting ledger integration, and final invoice generation. Checkout + Invoice will later close the folio and generate the official invoice from these prepared totals.

## Technical Context

**Language/Version**: .NET 10/C# backend, Angular 21 frontend, SQL Server with Dapper transaction patterns  
**Primary Dependencies**: ASP.NET Core Web API, Dapper, Microsoft.Data.SqlClient, Angular standalone components/forms/router/HttpClient, existing booking operations, check-in/in-house guest services, payment collection services, tax/currency lookups  
**Storage**: SQL Server tables `ChargeTypes`, `GuestFolios`, `FolioCharges`, plus existing `Bookings`, `BookingDailyRates`, `BookingPayments`, `TaxProfiles`, `Currencies`, `Rooms`, `Guests`, `Users`, `Hotels`, and `HotelNumberSequences` if folio numbers use sequence rows  
**Testing**: xUnit backend unit/integration/transaction/OpenAPI tests; Angular service/component/route/validation/error tests; targeted `dotnet test`; `npm test -- --watch=false`; Angular build  
**Target Platform**: Authenticated admin/front-office/accounting Angular app and public v1 API usable by future mobile/ops clients  
**Project Type**: Modular monolith web application with backend API and Angular frontend  
**Performance Goals**: Folio detail under 500 ms p95 for a single booking; folio list under 800 ms p95 for bounded hotel/date queries; charge post/void mutation under 1s p95 including recalculation  
**Constraints**: Backend-owned financial calculations; one main folio per booking in MVP; no final invoice in this module; no deleting financial charge rows; closed folios are read-only; successful payments remain sourced from `BookingPayments`  
**Scale/Scope**: Charge Type Master, automatic/check-on-demand folio creation, folio detail/list, post charge, void charge, payment summary inside folio, statement print projection, Booking View folio tab/action, In-house Guests actions, tests, operations notes

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C#; frontend remains Angular; API remains reusable by future mobile/ops clients.
- Architecture: PASS. API exposes DTO contracts; Application owns use cases/validation/authorization decisions; Infrastructure owns SQL/Dapper transactions; Angular consumes typed services.
- API-first: PASS. [contracts/guest-folio-extra-charges.md](./contracts/guest-folio-extra-charges.md) defines endpoints, schemas, authorization, validation, conflicts, and error responses before implementation.
- System shape: PASS. Modular monolith is preserved; folio extends the booking/billing module boundary.
- Business rules: PASS. Folio creation, charge posting, tax/net calculation, void rules, payment inclusion, and balance recalculation are backend-owned.
- Booking integrity: PASS. The module does not mutate inventory; it reads booking daily rates and uses transactions/RowVersion for financial folio mutations.
- Identity/security: PASS. Endpoints require authenticated Admin/Manager/Staff plus permissions such as `folio.view`, `folio.post-charge`, `folio.void-charge`, and charge-type permissions.
- Auditability: PASS. Folio creation, charge posting, voiding, recalculation, and statement printing include actor/timestamp fields and audit/status history hooks.
- Quality: PASS. Plan includes backend unit/integration/OpenAPI tests and Angular service/UI/validation/error tests.
- Operations: PASS. Schema/index/seed impact, monitoring signals, rollback notes, and bounded query behavior are documented.

## Project Structure

### Documentation (this feature)

```text
specs/025-guest-folio-extra-charges/
|-- plan.md
|-- spec.md
|-- research.md
|-- data-model.md
|-- quickstart.md
|-- contracts/
|   `-- guest-folio-extra-charges.md
`-- tasks.md              # Created later by /speckit.tasks
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.API/
|   `-- Controllers/
|       |-- FoliosController.cs
|       `-- BookingsV1Controller.cs              # booking-scoped folio shortcut if preferred
|-- AtithiSuite.Application/
|   |-- DTOs/Booking/
|   |   `-- GuestFolioDtos.cs
|   `-- Services/
|       `-- GuestFolioService.cs
|-- AtithiSuite.Core/
|   `-- Interfaces/
|       `-- IGuestFolioRepository.cs
`-- AtithiSuite.Infrastructure/
    |-- Repositories/
    |   `-- GuestFolioRepository.cs
    `-- Persistence/Sql/Booking/
        `-- company-standard-booking-tables.sql

tests/
`-- AtithiSuite.API.Tests/NewReservation/
    |-- GuestFolioDetailTests.cs
    |-- GuestFolioChargeTypeTests.cs
    |-- GuestFolioPostChargeTests.cs
    |-- GuestFolioVoidChargeTests.cs
    |-- GuestFolioStatementTests.cs
    `-- GuestFolioOpenApiTests.cs

frontend/
`-- src/app/
    |-- app.routes.ts
    |-- core/models/
    |   `-- guest-folio.model.ts
    |-- core/services/
    |   `-- guest-folio.service.ts
    |-- features/
    |   |-- billing-payments/
    |   |   |-- guest-folio-list-page.component.ts
    |   |   |-- guest-folio-detail-page.component.ts
    |   |   |-- post-extra-charge-page.component.ts
    |   |   |-- charge-type-master-page.component.ts
    |   |   |-- void-charge-dialog.component.ts
    |   |   `-- folio-statement-dialog.component.ts
    |   |-- booking-operations/
    |   |   `-- booking-detail-page.component.ts
    |   `-- check-in/
    |       `-- in-house-guests-page.component.ts
    `-- shared/navigation/
        `-- masters-setup-menu.config.ts
```

**Structure Decision**: Add a focused `GuestFolio*` service/repository/model set inside the booking/billing boundary. Keep Angular screens under the existing `billing-payments` feature, with Booking View and In-house Guests consuming the same typed service for shortcuts.

## Phase 0: Research

Research completed in [research.md](./research.md).

Key decisions:

- Use one open main `GuestFolios` row per checked-in booking in MVP.
- Use `BookingDailyRates` as the source of room charges.
- Use `FolioCharges` only for extra charges in MVP.
- Use `BookingPayments` as the source of payments and refunds.
- Recalculate stored folio totals after relevant financial mutations.
- Generate final invoice only in the later Checkout + Invoice module.
- Never delete financial charge rows; void with reason and actor metadata.

## Phase 1: Design & Contracts

Design artifacts:

- [data-model.md](./data-model.md)
- [contracts/guest-folio-extra-charges.md](./contracts/guest-folio-extra-charges.md)
- [quickstart.md](./quickstart.md)

### UI Design

Billing & Payments navigation:

```text
Billing & Payments
|-- Guest Folio
|-- Post Extra Charges
|-- Charge Type Master
|-- Folio Statement
`-- Folio Adjustments
```

MVP routes:

- `/admin/billing/folios`
- `/admin/billing/folios/:bookingId`
- `/admin/billing/post-charges`
- `/admin/billing/charge-types`

Guest Folio detail:

```text
Guest Folio: BK-2026-000101
Booking / Guest Summary
Room Charges | Extra Charges | Tax | Discount | Total Charges | Payments | Balance
Tabs: Charges | Payments | Statement | History
[Post Charge] [Collect Payment] [Print Statement]
```

Post Extra Charge:

```text
Booking Number | Guest | Room
Charge Type | Service Date | Description
Quantity | Unit Amount | Gross Amount
Discount | Tax Profile | Tax Percentage | Tax Amount | Net Amount
Charge Source | Source Reference Number | Remarks
[Post Charge] [Cancel]
```

### Backend Transaction Design

Post charge transaction:

1. Load folio with RowVersion and hotel scope using update lock.
2. Load booking and validate `BookingStatus = CheckedIn`.
3. Validate folio status `Open`.
4. Validate active charge type, optional room/guest, and active tax profile.
5. Calculate gross, taxable amount, tax, and net on the backend.
6. Insert `FolioCharges` with status `Posted`.
7. Recalculate folio totals from source rows.
8. Update `GuestFolios` totals and `ModifiedBy/ModifiedOnUtc`.
9. Optionally update booking financial summary if implementation stores combined balance on `Bookings`.
10. Insert audit/history event.
11. Commit or roll back all changes.

Void charge transaction:

1. Load charge and folio with RowVersion/hotel scope using update lock.
2. Validate charge status `Posted`, folio status `Open`, and required permission.
3. Require non-empty void reason.
4. Update `ChargeStatus = Voided`, `VoidedBy`, `VoidedOnUtc`, and `VoidReason`.
5. Recalculate folio totals.
6. Insert audit/history event.
7. Commit or roll back all changes.

### API Design

New endpoints:

- `GET /api/v1/hotels/{hotelId}/charge-types`
- `POST /api/v1/hotels/{hotelId}/charge-types`
- `PUT /api/v1/charge-types/{chargeTypeId}`
- `DELETE /api/v1/charge-types/{chargeTypeId}` or deactivate action
- `GET /api/v1/hotels/{hotelId}/folios`
- `GET /api/v1/bookings/{bookingId}/folio`
- `POST /api/v1/folios/{folioId}/charges`
- `POST /api/v1/folio-charges/{chargeId}/void`
- `GET /api/v1/bookings/{bookingId}/folio/statement`

Existing endpoint/projection changes:

- Check-in success creates or ensures the open main folio.
- Payment Collection recalculates folio totals after successful collection/refund.
- In-house Guests exposes `canViewFolio`, `canPostCharge`, and current balance.
- Booking Detail adds a Folio / Charges tab.

### Post-Design Constitution Check

- PASS. The design keeps API-first contracts, Clean Architecture boundaries, backend-owned financial rules, transaction-protected charge mutations, RowVersion concurrency, authorization/hotel scope, immutable financial rows, audit history, tests, monitoring, and rollback planning.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|--------------------------------------|
| None | N/A | N/A |
