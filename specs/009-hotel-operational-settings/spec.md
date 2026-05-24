# Feature Specification: Hotel Operational Settings

**Feature Branch**: `009-hotel-operational-settings`  
**Created**: 2026-05-05  
**Status**: Draft  
**Input**: User description: "I want to implement form with add edit delete list Hotel Operational Settings under hotel master menu, refer amenity master for consistency in UI. Usually this is a tab under Hotel Master. Fields: Hotel, Default Check-in Time, Default Checkout Time, Early Check-in Allowed, Late Checkout Allowed, Minimum Booking Nights, Maximum Booking Nights, Advance Booking Days, Same Day Booking Allowed, Auto Room Assignment, Overbooking Allowed, Housekeeping Required Before Check-in, Default Room Status on Checkout, Status. Listing columns: Hotel Name, Check-in Time, Checkout Time, Minimum Nights, Maximum Nights, Same Day Booking, Overbooking Allowed, Auto Room Assignment, Default Checkout Room Status, Status, Actions. Recommended defaults: check-in 14:00, checkout 11:00, minimum nights 1, same day booking yes, auto room assignment yes, overbooking no, housekeeping before check-in yes, default room status Dirty. DB table dbo.HotelOperationalSettings."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Find Operational Settings Under Hotel Master (Priority: P1)

An authorized hotel administrator opens Hotel Master and reaches the Hotel Operational Settings tab using the same navigation and screen conventions as the existing master-data areas.

**Why this priority**: Users must be able to discover the settings before they can maintain hotel operating defaults.

**Independent Test**: Sign in as an authorized hotel administrator, open Hotel Master, select Hotel Operational Settings, and confirm the list loads with familiar master-screen layout, search or refresh affordances, and row actions.

**Acceptance Criteria**:

1. **Given** an authorized user is signed in, **When** the user opens Hotel Master, **Then** Hotel Operational Settings is available as a tab or equivalent sub-section.
2. **Given** a user without hotel setup permission is signed in, **When** the user opens master-data navigation, **Then** Hotel Operational Settings is not available or is blocked with a clear permission message.
3. **Given** the Hotel Operational Settings tab is open, **When** the screen loads, **Then** it follows the same visual and interaction conventions as the existing Amenity Master screens.

---

### User Story 2 - List Existing Operational Settings (Priority: P1)

An administrator reviews operational settings for hotels in a grid so check-in, checkout, booking limits, and automation defaults can be compared quickly.

**Why this priority**: The list is the central workspace for finding, auditing, editing, and deleting settings.

**Independent Test**: Open the Hotel Operational Settings tab with several hotel settings available, search or scan the grid, and verify the listed values and actions.

**Acceptance Criteria**:

1. **Given** operational settings exist, **When** the list is displayed, **Then** each row shows Hotel Name, Check-in Time, Checkout Time, Minimum Nights, Maximum Nights, Same Day Booking, Overbooking Allowed, Auto Room Assignment, Default Checkout Room Status, Status, and Actions.
2. **Given** no operational settings exist, **When** the list is displayed, **Then** the user sees a clear empty state and can start adding a setting if authorized.
3. **Given** many settings exist, **When** the user searches or filters by hotel or status where supported by the master-screen pattern, **Then** the list narrows to matching rows without losing the current context.

---

### User Story 3 - Add Hotel Operational Settings (Priority: P1)

An administrator adds operational settings for a hotel so the system has default check-in, checkout, booking, assignment, overbooking, housekeeping, and room-status behavior for that property.

**Why this priority**: A hotel needs operational defaults before booking and room workflows can rely on consistent rules.

**Independent Test**: Open Add Hotel Operational Settings, choose a hotel, accept or change defaults, save the form, and confirm the new row appears in the list.

**Acceptance Criteria**:

1. **Given** the add form is opened, **When** it first loads, **Then** it defaults Default Check-in Time to 14:00, Default Checkout Time to 11:00, Minimum Booking Nights to 1, Same Day Booking Allowed to Yes, Auto Room Assignment to Yes, Overbooking Allowed to No, Housekeeping Required Before Check-in to Yes, Default Room Status on Checkout to Dirty, and Status to Active.
2. **Given** the administrator enters valid required values, **When** the setting is saved, **Then** the user receives a clear success confirmation and the list shows the new setting.
3. **Given** required fields are missing or invalid, **When** the administrator attempts to save, **Then** the form blocks the save and identifies the fields that need correction.

---

### User Story 4 - Edit Hotel Operational Settings (Priority: P2)

An administrator edits existing settings when hotel operating rules change, without recreating the hotel setup.

**Why this priority**: Hotels commonly adjust check-in policy, booking limits, overbooking, and housekeeping behavior after initial setup.

**Independent Test**: Select an existing operational setting, change one or more fields, save, and confirm the list and later edit view show the updated values.

**Acceptance Criteria**:

1. **Given** an existing setting row is visible, **When** the administrator chooses Edit, **Then** the form opens with all saved values populated.
2. **Given** the administrator changes valid values, **When** the edit is saved, **Then** the list refreshes and shows the latest settings.
3. **Given** the administrator changes hotel selection to a hotel that already has an active setting, **When** the form is saved, **Then** the system prevents duplicate active settings for the same hotel or explains why the change is not allowed.

---

### User Story 5 - Delete Hotel Operational Settings (Priority: P3)

An administrator removes an obsolete operational setting when it should no longer be used.

**Why this priority**: Removal is less frequent than add/edit, but master-data screens need a controlled way to clean up obsolete records.

**Independent Test**: Delete an existing setting from the list, confirm the deletion, and verify the row no longer appears in the active list.

**Acceptance Criteria**:

1. **Given** an existing setting row is visible, **When** the administrator chooses Delete, **Then** the system asks for confirmation before removing it.
2. **Given** the administrator confirms deletion, **When** the delete completes, **Then** the row is removed from the active list and the user receives a clear confirmation.
3. **Given** deletion is not allowed because the setting is in use or the user lacks permission, **When** the user attempts deletion, **Then** the system keeps the record and explains the reason.

### Edge Cases

- The hotel list is empty when the user opens the add form.
- A selected hotel becomes inactive or unavailable while the user is editing.
- A hotel already has an active operational setting and the user attempts to create another one.
- Maximum Booking Nights is entered lower than Minimum Booking Nights.
- Minimum Booking Nights is blank, zero, or negative.
- Advance Booking Days is negative.
- Default Check-in Time or Default Checkout Time is blank or not a valid time.
- Default Check-in Time and Default Checkout Time are equal, or checkout is earlier than check-in because checkout may reasonably occur the next day.
- The user changes values and navigates away before saving.
- A save or delete fails after the user submits the form.
- Long hotel names or many settings must remain readable without breaking the list layout.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST provide Hotel Operational Settings under Hotel Master as a tab or equivalent sub-section.
- **FR-002**: System MUST restrict access to Hotel Operational Settings according to existing hotel setup permissions.
- **FR-003**: System MUST provide list, add, edit, and delete flows for Hotel Operational Settings.
- **FR-004**: System MUST align the Hotel Operational Settings screen layout, controls, confirmations, empty states, and validation behavior with the established Amenity Master experience.
- **FR-005**: System MUST show a listing grid with Hotel Name, Check-in Time, Checkout Time, Minimum Nights, Maximum Nights, Same Day Booking, Overbooking Allowed, Auto Room Assignment, Default Checkout Room Status, Status, and Actions.
- **FR-006**: System MUST allow users to find settings by hotel name and status using the same search or filter conventions used by comparable master screens.
- **FR-007**: System MUST capture Hotel, Default Check-in Time, Default Checkout Time, Early Check-in Allowed, Late Checkout Allowed, Minimum Booking Nights, Maximum Booking Nights, Advance Booking Days, Same Day Booking Allowed, Auto Room Assignment, Overbooking Allowed, Housekeeping Required Before Check-in, Default Room Status on Checkout, and Status.
- **FR-008**: System MUST require Hotel, Default Check-in Time, Default Checkout Time, Minimum Booking Nights, Same Day Booking Allowed, Auto Room Assignment, Overbooking Allowed, Housekeeping Required Before Check-in, Default Room Status on Checkout, and Status before saving.
- **FR-009**: System MUST default Default Check-in Time to 14:00, Default Checkout Time to 11:00, Minimum Booking Nights to 1, Same Day Booking Allowed to Yes, Auto Room Assignment to Yes, Overbooking Allowed to No, Housekeeping Required Before Check-in to Yes, Default Room Status on Checkout to Dirty, and Status to Active on new settings.
- **FR-010**: System MUST validate Default Check-in Time and Default Checkout Time as valid time values.
- **FR-011**: System MUST validate Minimum Booking Nights as 1 or greater.
- **FR-012**: System MUST allow Maximum Booking Nights to be blank, but when provided it MUST be greater than or equal to Minimum Booking Nights.
- **FR-013**: System MUST allow Advance Booking Days to be blank, but when provided it MUST be 0 or greater.
- **FR-014**: System MUST prevent duplicate active operational settings for the same hotel.
- **FR-015**: System MUST show clear field-level messages for user-correctable validation failures and clear screen-level messages for save, delete, or permission failures.
- **FR-016**: System MUST refresh the list after successful add, edit, or delete actions and show a clear success confirmation.
- **FR-017**: System MUST warn users before discarding unsaved changes from the add or edit form.
- **FR-018**: System MUST ask for confirmation before deleting an operational setting.
- **FR-019**: System MUST preserve settings history or prevent hard removal where operational history requires it, according to the existing master-data deletion pattern.
- **FR-020**: If service contracts change to support these screens, user-facing contract documentation MUST be updated with request fields, response fields, authorization behavior, and error behavior.
- **FR-021**: If the feature changes booking, room assignment, overbooking, housekeeping, inventory, or availability behavior, the authoritative rule MUST be enforced outside the user interface.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Planning MUST confirm whether the requested Hotel Operational Settings storage already supports all required fields or whether schema alignment is needed before implementation.
- **OR-002**: The one-active-setting-per-hotel rule MUST be protected at the system-of-record level in addition to user-facing validation.
- **OR-003**: Add, edit, delete, activation, and inactivation of operational settings SHOULD record actor, hotel, timestamp, and before/after values where the existing audit model supports it.
- **OR-004**: Rollback MUST be possible by hiding or disabling the Hotel Operational Settings tab without corrupting existing hotel setup data.
- **OR-005**: The listing MUST handle large hotel counts through paging, search, filtering, or equivalent list controls.

### Key Entities *(include if feature involves data)*

- **Hotel**: The property selected for operational settings, shown by hotel name and used to prevent duplicate active settings.
- **Hotel Operational Settings**: A hotel-specific setup record containing check-in and checkout defaults, early and late policy flags, booking-night limits, advance booking window, same-day booking, room assignment, overbooking, housekeeping requirement, checkout room status, and status.
- **Room Status**: The default status assigned to rooms after checkout, including Dirty as the requested default value.
- **Status**: The lifecycle state of an operational setting, such as Active or Inactive, used for filtering and duplicate prevention.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Authorized users can reach Hotel Operational Settings from Hotel Master in no more than two navigation actions.
- **SC-002**: 100% of acceptance-test sessions show the required listing columns and row actions.
- **SC-003**: An administrator can add a valid operational setting in under 2 minutes when hotel lookup data is available.
- **SC-004**: An administrator can edit an existing operational setting and see the updated list value within 2 seconds under normal operating conditions.
- **SC-005**: 100% of required-field, invalid-time, invalid-night-range, negative-advance-days, and duplicate-active-hotel submissions are blocked or returned with clear user-facing messages.
- **SC-006**: 90% of acceptance-test users can complete add, edit, delete, and list flows without developer or database administrator support.
- **SC-007**: New settings show the recommended defaults in 100% of add-form acceptance tests.

## Assumptions

- "Aminitey master" in the request means the existing Amenities Master UI is the reference for visual and interaction consistency.
- Hotel Operational Settings is a Hotel Master tab in the first release, even if the broader product also exposes hotel operations during Add Hotel or Edit Hotel flows.
- Active and Inactive are the expected status values unless the existing master-data status pattern includes additional lifecycle states.
- Delete follows the existing master-data deletion pattern, with soft deletion preferred where operational history may exist.
- Default Room Status on Checkout uses Dirty as the initial default and uses the existing room-status vocabulary where available.
- Early Check-in Allowed, Late Checkout Allowed, Maximum Booking Nights, and Advance Booking Days are optional unless business rules later make them mandatory.
