# Research: Source Channel Masters

## Decision: Build a dedicated Source & Channels API surface under `/api/v1`

**Rationale**: The requested screens are setup masters with shared list, form, validation, soft-delete, and value-set behavior. A dedicated controller keeps the API mobile-ready and avoids mixing source/channel setup into unrelated room, guest, or booking controllers.

**Alternatives considered**:

- Add endpoints to booking controllers: rejected because these are master setup workflows, not booking transaction workflows.
- Frontend-only static setup: rejected because duplicate checks, value sets, soft delete, and property scope must be authoritative on the backend.

## Decision: Use backend-owned validation through an application service

**Rationale**: The current Room Setup implementation already centralizes duplicate checks, normalization, and soft delete in application services. Source/channel masters should follow the same pattern: trim and normalize codes, reject duplicate active records, enforce allowed values, validate commissions and payment terms, and return field-level validation errors.

**Alternatives considered**:

- Validate only in Angular: rejected because future mobile/API clients would bypass or drift from the rules.
- Database-only validation: rejected because users need field-level messages and consistent error responses before constraints fail.

## Decision: Add an idempotent database support script for requested values and missing fields

**Rationale**: `BookingSources` exists with default commission fields, external source code, status, soft delete, and a unique active code index. `TravelAgents` exists with contact, commission, payment terms, external code, status, soft delete, row version, and property-scoped unique active code index. However, current checks appear narrower than the specification: `BookingSources.SourceType` does not include `Mobile` or `Website`, `TravelAgents.AgentType` does not include `CorporateAgent`, `LocalAgent`, or `ChannelManager`, and `TravelAgents` does not show a `Remarks` field. A support script can safely add/adjust the requested schema without treating historical schema files as the rollout mechanism.

**Alternatives considered**:

- Modify only historical schema: rejected because existing environments need an idempotent upgrade path.
- Ignore new values in the UI: rejected because the specification requires those values.

## Decision: Keep Booking Source global and Travel Agent / OTA property-scoped

**Rationale**: Existing `BookingSources` is not hotel-scoped and has a unique code index across active records. Existing `TravelAgents` is hotel-scoped through `HotelId` and has a unique active code index per hotel. The plan preserves those existing semantics.

**Alternatives considered**:

- Make booking sources hotel-scoped: rejected for this feature because it would change existing data semantics beyond the requested master forms.
- Make travel agents global: rejected because the existing schema and settlement/contact details are property-specific.

## Decision: Soft delete by setting deletion state and inactive status

**Rationale**: The spec requires delete from active lists without corrupting historical booking, reporting, commission, or settlement references. The existing tables include `IsDeleted`, and `TravelAgents` also has modified metadata. Soft delete preserves references and lets support recover data if needed.

**Alternatives considered**:

- Hard delete: rejected because historical references and auditability matter.
- Status-only delete: rejected because list behavior and uniqueness rules already use active not-deleted records.

## Decision: Reuse Room Setup/Amenities Master UI conventions

**Rationale**: Room Setup already provides the requested tabbed shell, setup list styling, filters, modals, pager, empty state, and row action pattern. Reusing those conventions keeps Source & Channels consistent and reduces UI surface area.

**Alternatives considered**:

- Build a custom page style: rejected because the user explicitly requested Room Setup consistency.
- Add separate menu pages without tabs: rejected because the requested workspace is tab based.
