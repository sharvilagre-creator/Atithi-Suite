# Research: Hotel Operational Settings

## Decision: Reuse Existing Storage

Use the existing `dbo.HotelOperationalSettings` table, `HotelOperationalSettings` Core entity, and `AppDbContext` mapping.

**Rationale**: The table already includes every requested field: hotel, check-in/checkout times, early/late flags, booking-night limits, advance booking days, same-day booking, auto room assignment, overbooking, housekeeping requirement, checkout room status, status, audit fields, and row version. It also already defines the requested defaults and protects minimum/maximum nights plus status values.

**Alternatives considered**: Add a new table or duplicate fields on `Hotels`. Rejected because the existing normalized table is already the intended system of record and the previous hotel-property-management spec explicitly treats operational settings as separate from duplicate legacy hotel fields.

## Decision: Add Dedicated Operational Settings Contracts

Expose dedicated CRUD endpoints for operational settings rather than continuing the current frontend pattern of listing hotels and fetching each full hotel wizard payload.

**Rationale**: The requested feature is a master-data CRUD screen with list/add/edit/delete actions. Dedicated endpoints avoid over-fetching full hotel setup data, make validation/errors clearer, provide an OpenAPI surface for web and future mobile clients, and keep the UI aligned with Amenity Master list screens.

**Alternatives considered**: Use the existing `GET/PUT /api/v1/property/hotels/{hotelId}` wizard contract for editing operational settings. Rejected because it couples a small settings edit to a large hotel wizard payload and increases the risk of overwriting unrelated hotel sections.

## Decision: Keep One Setting Per Hotel

Keep the existing unique hotel relationship and enforce one operational setting per hotel in the backend and storage.

**Rationale**: The database already has `UX_HotelOperationalSettings_HotelId`, and the product semantics are one current operating-default record per hotel. The UI can show duplicate attempts as a conflict with a field-level hotel error.

**Alternatives considered**: Allow multiple settings records per hotel by status or effective date. Rejected because the feature does not request historical/effective-dated policy management and that would expand booking-rule behavior beyond the current scope.

## Decision: Delete Means Inactivate Unless Existing Pattern Requires Hard Removal

Plan delete as a controlled master-data action that should inactivate or otherwise preserve history where operational usage exists.

**Rationale**: The table has no `IsDeleted` column, but operational settings can affect booking and room workflows. Preserving the record by setting `Status = Inactive` is safer and aligns with the spec assumption that soft deletion is preferred where operational history may exist.

**Alternatives considered**: Physically delete the row. Rejected as the default because it can remove configuration history and make audit/recovery harder. It remains acceptable only if implementation confirms no history/audit dependency and tests cover the behavior.

## Decision: Reuse Amenity Master UI Conventions

Use the existing `amenity-panel`, toolbar, grid, empty state, toast, confirmation, and dialog patterns for the Angular screen.

**Rationale**: The feature explicitly asks for consistency with Amenity Master, and the property-management screens already use those classes. Reusing the pattern reduces visual drift and keeps master-data behavior predictable.

**Alternatives considered**: Build a new page layout or keep the current read-only operational-settings component. Rejected because the requested scope includes add/edit/delete and UI consistency with existing master data.

## Decision: Backend Validation Is Authoritative

Use FluentValidation and service-level conflict checks for required fields, valid status, time values, minimum/maximum nights, non-negative advance booking days, hotel scope, and duplicates.

**Rationale**: The constitution requires backend-owned business rules for settings that may influence booking, inventory, room assignment, overbooking, and housekeeping. Angular validation should improve usability but cannot be authoritative.

**Alternatives considered**: Rely on Angular validators plus database constraints. Rejected because API and mobile clients must receive consistent validation and user-friendly errors before database exceptions.
