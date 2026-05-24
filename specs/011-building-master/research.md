# Research: Building Master in Hotel Wizard

## Decision: Place Building Master inside the Add/Edit Hotel wizard

**Rationale**: The user explicitly asked for the form under Add Hotel as a new tab after Amenities & Media. Buildings are foundational property setup data and fit the same onboarding flow as address, operations, billing, sequences, amenities, and media.

**Alternatives considered**:

- Separate Hotel Master submenu: rejected for this release because the screenshot and follow-up request place the work inside Add Hotel.
- Room Setup menu only: rejected because floors and rooms consume buildings after hotel setup, but building creation should be available before those downstream steps.

## Decision: Extend the hotel wizard aggregate payload with buildings

**Rationale**: The existing Add/Edit Hotel wizard saves a single aggregate payload for hotel details, address, contacts, settings, tax registrations, number sequences, and amenities. Adding buildings to the same payload keeps draft and edit behavior consistent and avoids a partial-save workflow inside the wizard.

**Alternatives considered**:

- Standalone `/hotels/{hotelId}/buildings` CRUD only: useful later, but less suitable for new hotel drafts that do not yet have a saved hotel ID.
- Frontend-only temporary rows saved after hotel creation: rejected because it creates a multi-step save failure mode and risks partial property setup.

## Decision: Use the existing Buildings table and EF entity

**Rationale**: The database and domain already contain `Buildings`, and floors/rooms already reference building records. No new table is needed.

**Alternatives considered**:

- Create a separate wizard-staging table: rejected because building rows are normal hotel configuration, not transient data after save.
- Store buildings as JSON in hotel configuration: rejected because floors, rooms, and imports need relational building references.

## Decision: Enforce hotel-scoped unique building codes and soft-delete removals

**Rationale**: Building codes are used for floor/room setup and imports, so duplicate active codes within a hotel would be ambiguous. Soft-delete protects dependent room setup records and historical references.

**Alternatives considered**:

- Physical delete: rejected because dependent floors/rooms may already reference the building.
- Global unique building code: rejected because the same code, such as MAIN or TA, is valid across different hotels.

## Decision: Keep backend validation authoritative and mirror it in Angular

**Rationale**: The constitution requires backend-owned rules, while Angular validation improves user feedback. This keeps web and future mobile clients aligned with one API contract.

**Alternatives considered**:

- Angular-only validation: rejected because it can be bypassed and would drift from future clients.
- Backend-only validation: acceptable but less ergonomic; the tab should show immediate feedback for common entry mistakes.
