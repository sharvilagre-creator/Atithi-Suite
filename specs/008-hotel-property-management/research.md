# Research: Hotel Property Management

## Decision: Use a versioned property-management API beside existing hotel endpoints

**Rationale**: Existing `/api/hotels` endpoints are customer/owner oriented and currently expose legacy field names such as `name`, `checkInTime`, `checkOutTime`, and `isActive`. The new module needs a setup-oriented contract that hides duplicates, supports the add wizard, and remains mobile-compatible. A `/api/v1/property/hotels` surface can evolve without breaking public hotel search/detail behavior.

**Alternatives considered**:

- Extend only `/api/hotels`: rejected because it would mix public booking/search shapes with admin setup shapes.
- Replace existing endpoints immediately: rejected because existing frontend flows may depend on the current contracts.

## Decision: Keep Add Hotel as a single transactional wizard save

**Rationale**: The add wizard spans the hotel record and many child tables. Users should not see misleading partial success when a child section fails. A single application service operation can validate the full request, save supported child rows together, and return section-level errors.

**Alternatives considered**:

- Tab-wise save during Add Hotel: rejected because it creates partial hotels before required business setup is known.
- Save only the core hotel and defer all children: rejected because operations, address, contacts, billing, and number sequences are part of the MVP activation path.

## Decision: Use tab-wise saves after hotel creation

**Rationale**: Edit workflows are naturally sectional and advanced setup areas have different owners, risk, and validation. Saving one section independently avoids forcing users to revalidate unrelated sections.

**Alternatives considered**:

- Always save the full hotel aggregate: rejected because advanced edit payloads would be too large and brittle.
- Separate page per child table only: rejected for MVP because users need a cohesive edit surface.

## Decision: Treat duplicate schema fields as compatibility-only

**Rationale**: `Hotels` has duplicate concepts: `Name`/`HotelName`, `CheckInTime`/operational check-in, `IsActive`/`Status`, and `CreatedAt`/`CreatedOnUtc`. The UI must use `HotelName`, `Status`, and `CreatedOnUtc`, with check-in/out displayed from `HotelOperationalSettings`.

**Alternatives considered**:

- Show both fields with explanations: rejected because it confuses business users.
- Remove legacy columns now: rejected because existing code may still depend on them and cleanup should be a separate migration/refactor.

## Decision: Use `PostalCode` as the canonical address field

**Rationale**: The schema includes both `Pincode` and `PostalCode`. The UI label will be "Postal Code / PIN Code", and the application should write `PostalCode`; legacy compatibility can mirror values internally if needed.

**Alternatives considered**:

- Keep `Pincode` in contracts: rejected because it preserves legacy naming in new UI/API contracts.
- Show both `Pincode` and `PostalCode`: rejected as duplicate UI.

## Decision: Upload hotel media after hotel creation by default

**Rationale**: The media table requires a hotel identity and should store metadata/references, not binary. The Add Hotel wizard can show media placeholders and allow selection only if temporary upload support already exists; otherwise upload starts after the hotel is saved.

**Alternatives considered**:

- Store base64 image data in the add request: rejected because the spec explicitly forbids storing image binary in the database and it bloats contracts.
- Make media mandatory before activation: rejected for MVP because logos and galleries are not required first-release fields.

## Decision: Backend owns conditional and cross-section validation

**Rationale**: Angular should disable/hide conditional fields for usability, but backend validation must enforce Tax Applicable/Default Tax Profile, Advance Payment Required/Percentage, Children Allowed/Child Age Limit, ID Proof Required/At, amenity paid charge, and number sequence uniqueness.

**Alternatives considered**:

- Rely on Angular form validation: rejected by the constitution and by mobile/API compatibility needs.
- Validate only on activation: rejected because draft saves still need consistent persisted data.

## Decision: Default-hotel changes are explicit actions

**Rationale**: Setting a hotel as default affects user workflows and may require clearing a prior default. It should be an auditable action from list/edit, not an accidental side effect hidden inside generic update.

**Alternatives considered**:

- Set default directly when the checkbox is saved: acceptable only if the backend returns a clear confirmation and records audit; explicit action remains safer for list workflows.
- Allow multiple defaults: rejected because the list and filters assume a single default hotel where scope requires it.

## Decision: Validate schema support with a support script instead of editing historical SQL

**Rationale**: `HotelTables.sql` is the current schema reference. Implementation planning should add an idempotent `12_HotelPropertyManagement_Constraints_And_SeedData.sql` for missing indexes, constraints, and seed data while preserving historical schema files.

**Alternatives considered**:

- Directly mutate `HotelTables.sql`: rejected as a poor migration path.
- Skip database support checks: rejected because uniqueness and lookup defaults must be protected at the system-of-record level.
