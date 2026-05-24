# Feature Specification: Hotel Booking Policy Settings

**Feature Branch**: `010-hotel-booking-policy-settings`  
**Created**: 2026-05-05  
**Status**: Draft  
**Input**: User description: "Implement form with add, edit, delete, and list Hotel Booking Policy Settings under Hotel Master menu, usually as a Hotel Master tab, refer Amenities Master for consistency in UI. Fields: Hotel, ID Proof Required, ID Proof Required At, Minimum Guest Age, Children Allowed, Child Age Limit, Pets Allowed, Smoking Allowed, Unmarried Couples Allowed, Local ID Allowed, Default Cancellation Policy, Default No-show Policy, Terms and Conditions, Privacy Policy Text, Status. Listing columns: Hotel Name, ID Proof Required, ID Proof Required At, Minimum Guest Age, Children Allowed, Pets Allowed, Smoking Allowed, Default Cancellation Policy, Default No-show Policy, Status, Actions. Dropdown ID Proof Required At: Booking, CheckIn, Both. Database table: HotelBookingPolicySettings."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Find Booking Policy Settings Under Hotel Master (Priority: P1)

An authorized hotel administrator opens Hotel Master and reaches Hotel Booking Policy Settings using the same navigation and screen conventions as the existing master-data areas.

**Why this priority**: Users must be able to discover and manage policy settings in the expected Hotel Master area before the form or grid has value.

**Independent Test**: Sign in as an authorized admin, owner, or manager, open Hotel Master, select Hotel Booking Policy Settings, and confirm the list shell loads with familiar search, status filter, add action, pagination, and row actions.

**Acceptance Criteria**:

1. **Given** an authorized user is signed in, **When** the user opens Hotel Master, **Then** Hotel Booking Policy Settings is available as a tab or equivalent sub-section.
2. **Given** the booking policy settings section is open, **When** the list loads, **Then** it follows the same visual and interaction conventions as the existing Amenities Master screens.
3. **Given** the user searches or filters by status, **When** matching policy settings exist, **Then** the grid shows only the matching rows with paging controls.

---

### User Story 2 - Maintain Booking Policy Settings (Priority: P1)

An authorized hotel administrator creates, edits, deletes, and reviews booking policy settings for each hotel.

**Why this priority**: The core business value is keeping hotel-level booking rules accurate for guest eligibility, ID proof timing, policy defaults, and public/legal text.

**Independent Test**: From the Hotel Booking Policy Settings tab, add a policy for a hotel, edit it, delete it, and verify the grid reflects each change.

**Acceptance Criteria**:

1. **Given** a hotel does not yet have booking policy settings, **When** the user submits all required fields, **Then** a new policy setting is created and appears in the list.
2. **Given** a booking policy setting exists, **When** the user edits any policy field and saves, **Then** the updated values appear in the grid and detail form.
3. **Given** a booking policy setting exists, **When** the user deletes it and confirms, **Then** it is no longer active in the default list view.
4. **Given** the user tries to create a second active policy setting for the same hotel, **When** the form is submitted, **Then** the system prevents the duplicate and shows a clear error.

---

### User Story 3 - Validate Policy Data (Priority: P2)

An authorized user receives clear validation feedback when required fields, invalid dropdown values, or inconsistent child-age settings are submitted.

**Why this priority**: Booking policies can affect guest acceptance and compliance, so invalid or ambiguous policy data must be prevented.

**Independent Test**: Submit the add/edit form with missing hotel, invalid ID proof timing, invalid ages, or overlong text and confirm validation prevents save.

**Acceptance Criteria**:

1. **Given** the add/edit form is open, **When** a required field is missing, **Then** the form identifies the missing field and does not save.
2. **Given** an ID Proof Required At value outside Booking, CheckIn, or Both is submitted, **When** the system validates the request, **Then** it rejects the request.
3. **Given** Children Allowed is false, **When** the form is saved, **Then** Child Age Limit is ignored or cleared.
4. **Given** Default Cancellation Policy or Default No-show Policy is selected, **When** the form is saved, **Then** the selected policy must reference an active policy.

### Edge Cases

- If a selected hotel is inactive, deleted, or outside the user's property scope, the system must not allow creation or update.
- If a cancellation/no-show policy becomes inactive after it was selected, new saves must reject that inactive policy while existing rows continue to display safely.
- If terms or privacy text are blank, the system should store them as empty optional policy text.
- If a user deletes a policy setting, the system should retain history by inactivating the setting rather than physically removing it.
- If no policy settings match the current search or status filter, the list shows an empty state consistent with Amenities Master.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST provide Hotel Booking Policy Settings under Hotel Master as a tab or equivalent sub-section.
- **FR-002**: System MUST provide a list view with Hotel Name, ID Proof Required, ID Proof Required At, Minimum Guest Age, Children Allowed, Pets Allowed, Smoking Allowed, Default Cancellation Policy, Default No-show Policy, Status, and Actions.
- **FR-003**: System MUST provide add, edit, delete, search, status filter, and pagination behavior consistent with Amenities Master.
- **FR-004**: System MUST support these form fields: Hotel, ID Proof Required, ID Proof Required At, Minimum Guest Age, Children Allowed, Child Age Limit, Pets Allowed, Smoking Allowed, Unmarried Couples Allowed, Local ID Allowed, Default Cancellation Policy, Default No-show Policy, Terms and Conditions, Privacy Policy Text, and Status.
- **FR-005**: System MUST require Hotel, ID Proof Required, ID Proof Required At, Minimum Guest Age, Children Allowed, Pets Allowed, Smoking Allowed, Unmarried Couples Allowed, Local ID Allowed, and Status.
- **FR-006**: System MUST restrict ID Proof Required At to Booking, CheckIn, or Both.
- **FR-007**: System MUST prevent more than one booking policy settings row per hotel.
- **FR-008**: System MUST restrict users to hotels they are authorized to manage or view.
- **FR-009**: System MUST validate guest ages and child age limits as non-negative values.
- **FR-010**: System MUST clear or ignore Child Age Limit when Children Allowed is false.
- **FR-011**: System MUST validate selected Default Cancellation Policy and Default No-show Policy against active cancellation policy records.
- **FR-012**: System MUST delete booking policy settings by changing the row to inactive rather than physically removing the row.
- **FR-013**: API changes MUST be reflected in OpenAPI with request/response schemas, authorization, validation, and error responses.
- **FR-014**: Booking-policy enforcement remains a backend-owned rule when these settings are consumed by booking flows; Angular validation is only a usability aid.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST use the existing HotelBookingPolicySettings database table and document that no new schema change is required for the requested fields.
- **OR-002**: Feature MUST record actor and timestamp metadata for create, update, and delete/inactivate actions.
- **OR-003**: Feature MUST support rollback by disabling the Hotel Master route/menu entry and API route while preserving existing data.
- **OR-004**: Feature MUST rely on standard structured request/error logging and should be monitored through normal API error-rate and latency dashboards.

### Key Entities *(include if feature involves data)*

- **Hotel Booking Policy Settings**: A hotel-level configuration record that stores ID proof, age, children, pets, smoking, couple, local ID, cancellation/no-show policy defaults, legal text, and status.
- **Hotel**: The property that owns a single booking policy settings record.
- **Cancellation Policy**: An active policy record that can be referenced as the default cancellation or no-show policy.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Authorized users can reach Hotel Booking Policy Settings from Hotel Master in no more than two navigation actions.
- **SC-002**: Users can add or edit a booking policy settings record in under 2 minutes when required data is available.
- **SC-003**: 100% of invalid ID Proof Required At values are rejected before persistence.
- **SC-004**: 100% of duplicate hotel booking policy setting attempts are rejected with a clear user-facing error.
- **SC-005**: The default list view returns or displays an empty state within 2 seconds under normal operating conditions.

## Assumptions

- "Amenities Master" is the UI and interaction reference for list, toolbar, grid, modal, toast, validation, empty state, and pagination behavior.
- Hotel Booking Policy Settings is exposed as a Hotel Master tab/sub-section in this release.
- The existing `HotelBookingPolicySettings` database table already contains the required columns.
- Default Cancellation Policy and Default No-show Policy use the existing cancellation policy master data.
- Delete means inactivate for audit/history safety.
