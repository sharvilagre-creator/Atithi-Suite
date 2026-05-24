# Research: Checkout + Invoice Module

## Decision: Implement as a clean application slice

**Rationale**: Existing operational modules use ASP.NET controllers, Application DTO/service classes, Core repository interfaces, and Infrastructure Dapper repositories. Checkout is transaction-heavy and belongs in a Dapper repository so invoice generation, folio close, booking status, assignment status, and room status changes commit together.

**Alternatives considered**: Reusing `CheckInService` would mix arrival and departure concerns. EF Core-only persistence would make the multi-table transaction and sequence locks less consistent with booking/payment code.

## Decision: Use `HotelNumberSequences` for invoices inside checkout transaction

**Rationale**: Booking, receipt, and folio numbering already use hotel-scoped sequences with `UPDLOCK, HOLDLOCK`. Invoice numbers must be unique per hotel and generated only on final confirm, so the sequence update belongs inside the same transaction as invoice insert.

**Alternatives considered**: GUID-only invoice numbers were rejected because hotel operations need human-readable fiscal documents. Preview-time numbers were rejected because previews must not consume invoice numbers.

## Decision: Generate invoice lines from current backend recalculation

**Rationale**: Room lines come from `BookingDailyRates`; extra lines come from posted `FolioCharges`. Failed/voided records are excluded. The invoice stores a snapshot so future tax/charge edits do not mutate issued invoices.

**Alternatives considered**: Rendering directly from folio on invoice view was rejected because invoice snapshots must be immutable.

## Decision: MVP checks out all active assigned rooms together

**Rationale**: The spec explicitly defers partial checkout, guest-wise checkout, split invoice, and corporate invoice batches. Multi-room bookings update all active/checked-in assignments and room statuses in one transaction.

**Alternatives considered**: Partial room checkout was rejected for MVP because it needs split folio/invoice and inventory release rules.

## Decision: Angular print/download uses browser print for MVP

**Rationale**: The current frontend is standalone Angular screens without a document generation service. Browser print gives immediate printable/downloadable PDF behavior while backend PDF/email can be added later as post-commit work.

**Alternatives considered**: Server PDF generation was deferred because it requires storage, templates, and document logs outside MVP scope.
