# Research: Hotel Booking Policy Settings

## Decision: Use a dedicated booking-policy settings API under Property Hotels

**Rationale**: The requested feature is a master-data CRUD screen with list/add/edit/delete actions. Dedicated endpoints avoid over-fetching the full hotel wizard payload, provide a clean OpenAPI/mobile contract, and keep validation and authorization scoped to the specific settings workflow.

**Alternatives considered**:

- Extend the Hotel Wizard update endpoint only. Rejected because users need a list and row actions similar to Amenities Master, and the wizard payload is too broad for routine policy maintenance.
- Add endpoints under a separate booking module. Rejected because the setting is hotel master data and is requested under Hotel Master.

## Decision: Reuse existing `HotelBookingPolicySettings` and `CancellationPolicy` tables

**Rationale**: The database schema already contains the requested fields, one-row-per-hotel relationship, status, audit metadata, and cancellation/no-show policy foreign keys. Reusing it avoids unnecessary migration risk.

**Alternatives considered**:

- Create a new table for UI-specific policy settings. Rejected because it would duplicate the existing schema and create data drift.
- Store cancellation/no-show policy names directly on the settings row. Rejected because policy master data already exists and foreign keys preserve consistency.

## Decision: Delete means inactivate

**Rationale**: Booking policy settings affect guest eligibility and policy defaults, so retaining history is safer than physical deletion. The list can default to active records and the row retains modified actor/time metadata.

**Alternatives considered**:

- Physical delete. Rejected because it removes operational history and complicates auditability.
- Soft delete with a separate `IsDeleted` flag. Rejected for this feature because the existing table exposes status but not an `IsDeleted` column.

## Decision: Backend validates all authoritative policy rules

**Rationale**: ID proof timing, active policy references, hotel scope, duplicate-per-hotel rules, and future booking-policy enforcement must be consistent across Angular and future mobile clients.

**Alternatives considered**:

- Client-only validation. Rejected because clients can be bypassed and future mobile clients may drift.
- Database-only validation. Rejected because users need clear field-level API errors and scope/active-reference checks require application context.

## Decision: Mirror Amenities Master UI conventions

**Rationale**: The user explicitly requested consistency with Amenities Master. Reusing the same toolbar, table, modal, toast, empty-state, and pager patterns reduces cognitive load and implementation risk.

**Alternatives considered**:

- Embed the form only inside the hotel wizard. Rejected because the request asks for add/edit/delete/list under Hotel Master.
- Create a bespoke policy dashboard. Rejected because it would be inconsistent with the master-data experience.
