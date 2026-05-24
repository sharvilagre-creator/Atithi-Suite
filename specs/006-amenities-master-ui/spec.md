# Feature Specification: Amenities Master UI

**Feature Branch**: `006-amenities-master-ui`  
**Created**: 2026-05-02  
**Status**: Draft  
**Input**: User description: "Develop UI frontend with a new Amenities Master menu and add/edit/list screens for AmenityCategories, Amenities, HotelAmenities, RoomTypeAmenities, and RoomAmenities."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Open Amenities Master Workspace (Priority: P1)

An authorized hotel administrator opens a new "Amenities Master" menu and can reach each amenity setup area from one place.

**Why this priority**: The screens only become usable when users can discover and navigate to them consistently.

**Independent Test**: Sign in as a user with amenity setup access, open the main navigation, select "Amenities Master", and confirm the five setup lists are reachable.

**Acceptance Criteria**:

1. **Given** an authorized user is signed in, **When** the main menu is displayed, **Then** the user sees an "Amenities Master" menu item.
2. **Given** the user opens "Amenities Master", **When** the workspace loads, **Then** the user can navigate to Amenity Categories, Amenities, Hotel Amenities, Room Type Amenities, and Room Amenities lists.
3. **Given** a user without amenity setup access is signed in, **When** the main menu is displayed, **Then** the Amenities Master workspace is not available to that user.

---

### User Story 2 - Maintain Amenity Categories (Priority: P1)

An administrator adds and edits amenity categories so amenities can be grouped in a clear, reusable master list.

**Why this priority**: Amenities depend on categories for organization, filtering, and readable setup.

**Independent Test**: Open the Amenity Categories list, create a new category, edit it, and confirm the list reflects the updated category.

**Acceptance Criteria**:

1. **Given** the Amenity Categories list is open, **When** categories exist, **Then** the list shows category code, category name, description, display order, and status.
2. **Given** the administrator enters valid category details, **When** the category is saved, **Then** the category appears in the list without requiring the user to leave the screen.
3. **Given** an existing category is edited, **When** the changes are saved, **Then** the list shows the latest values and the user receives a clear success confirmation.

---

### User Story 3 - Maintain Amenities (Priority: P1)

An administrator adds and edits amenities with category, availability level, charge defaults, icon, display order, and status so setup screens can use consistent amenity options.

**Why this priority**: Hotel, room type, and room assignments cannot be configured reliably without a complete amenity master.

**Independent Test**: Open the Amenities list, create a hotel-compatible or room-compatible amenity, edit it, and confirm it can be found by category, level, and status.

**Acceptance Criteria**:

1. **Given** the Amenities list is open, **When** amenities exist, **Then** the list shows amenity code, name, category, level, charge default, display order, and status.
2. **Given** the administrator opens the add or edit form, **When** required amenity details are missing or invalid, **Then** the form prevents saving and explains what must be corrected.
3. **Given** the administrator saves a valid amenity, **When** the save completes, **Then** the list refreshes and the amenity is visible with its latest values.

---

### User Story 4 - Configure Hotel and Room Type Amenities (Priority: P2)

A hotel owner or manager assigns amenities to a selected hotel and to selected room types so guests and staff can see what is available at each level.

**Why this priority**: Property-level and room-type-level amenity setup is core hotel configuration after the master lists are available.

**Independent Test**: Select a hotel, assign hotel-compatible amenities, save, reload the list, then select a room type and repeat the same flow for room-compatible amenities.

**Acceptance Criteria**:

1. **Given** the Hotel Amenities list is open, **When** the user selects a hotel, **Then** the screen shows existing assignments and available hotel-compatible amenities for that hotel.
2. **Given** the Room Type Amenities list is open, **When** the user selects a room type, **Then** the screen shows existing assignments and available room-type-compatible amenities for that room type.
3. **Given** the user updates assignments with availability, free or paid status, charge amount, description, display order, and status, **When** the user saves, **Then** the saved list reflects the selected assignments and values.
4. **Given** the user selects an amenity that is not compatible with the target level, **When** the user attempts to save, **Then** the screen prevents or reports the validation error clearly.

---

### User Story 5 - Configure Room Amenities (Priority: P3)

A hotel owner or manager assigns amenities to an individual room when a specific room has amenity availability that differs from the room type default.

**Why this priority**: Room-level amenity setup is useful for exceptions and room-specific facilities, but depends on rooms and amenity master data already existing.

**Independent Test**: Select a room, add or edit room amenity assignments, save, reload the room, and confirm the room amenity list reflects the saved values.

**Acceptance Criteria**:

1. **Given** the Room Amenities list is open, **When** the user selects a room, **Then** the screen shows the room identity and current room amenity assignments.
2. **Given** compatible amenities exist, **When** the user adds or edits room assignments, **Then** the user can set availability, free or paid status, charge amount, description, and status.
3. **Given** room-level assignment saving is not yet available in the system, **When** the user opens Room Amenities, **Then** the screen communicates that saving is unavailable and prevents data loss.

### Edge Cases

- No amenity categories exist when the user opens the Amenities add form.
- No hotels, room types, or rooms are available for assignment.
- A selected hotel, room type, room, category, or amenity becomes inactive while the user is editing.
- The user attempts to save duplicate category codes, duplicate amenity codes, or duplicate amenity assignments.
- The user marks an assignment as paid but leaves the charge amount blank or below zero.
- The user marks an assignment as free after entering a charge amount.
- The user changes screens with unsaved changes.
- Long amenity lists require search or filtering so users can find a specific amenity without scanning every row.
- A save fails because the underlying amenity setup capability is unavailable or rejects the submitted values.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST show an "Amenities Master" menu entry only to users authorized for amenity setup.
- **FR-002**: System MUST provide list, add, and edit experiences for Amenity Categories, Amenities, Hotel Amenities, Room Type Amenities, and Room Amenities.
- **FR-003**: Users MUST be able to search or filter amenity-related lists by the most important fields for each screen, including status and target selection where applicable.
- **FR-004**: System MUST validate required category fields before saving: category code, category name, display order, and status.
- **FR-005**: System MUST validate required amenity fields before saving: amenity code, name, category when selected, level, charge defaults, display order, and status.
- **FR-006**: System MUST prevent duplicate active category codes and duplicate active amenity codes from being saved.
- **FR-007**: System MUST allow hotel amenity assignments only after the user selects a hotel.
- **FR-008**: System MUST allow room type amenity assignments only after the user selects a room type.
- **FR-009**: System MUST allow room amenity assignments only after the user selects a room.
- **FR-010**: System MUST show only compatible amenity choices for hotel, room type, and room assignment screens, or clearly report compatibility errors if an incompatible amenity is selected.
- **FR-011**: System MUST allow assignment rows to capture availability, free or paid status, charge amount, description, and status; display order MUST be captured where supported by that assignment type.
- **FR-012**: System MUST prevent paid assignments from saving without a valid charge amount.
- **FR-013**: System MUST refresh the current list after a successful save and show a clear success confirmation.
- **FR-014**: System MUST show clear, field-level validation messages for user-correctable errors and clear screen-level messages for save failures.
- **FR-015**: System MUST warn users before discarding unsaved changes when they navigate away, change the selected hotel, change the selected room type, or change the selected room.
- **FR-016**: System MUST show empty states that explain what is missing and what action the user can take next.
- **FR-017**: If the Room Amenities save capability is not available, the Room Amenities screen MUST remain discoverable but disable saving and explain the dependency to the user.
- **FR-018**: If service contracts change to support these screens, the user-facing contract documentation MUST be updated with request fields, response fields, authorization behavior, and error behavior.
- **FR-019**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be enforced outside the UI.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: No schema change is expected for the menu and screen work itself; any missing room-level amenity save capability must define its own data impact before implementation.
- **OR-002**: Amenity assignment changes are configuration changes; production rollout SHOULD record actor, target, timestamp, and before/after values where audit logging is available.
- **OR-003**: Rollback MUST be possible by hiding or disabling the Amenities Master menu without affecting existing amenity data.
- **OR-004**: The screens MUST handle unavailable amenity setup services with a recoverable error state rather than a blank or broken page.

### Key Entities *(include if feature involves data)*

- **AmenityCategory**: A grouping for amenities, identified by code and name, with description, display order, and status.
- **Amenity**: A reusable amenity master record with code, name, category, level, optional icon, description, charge defaults, display order, and status.
- **HotelAmenityAssignment**: The relationship between a hotel and an amenity, including availability, charge behavior, description, display order, and status.
- **RoomTypeAmenityAssignment**: The relationship between a room type and an amenity, including availability, charge behavior, description, display order, and status.
- **RoomAmenityAssignment**: The relationship between an individual room and an amenity, including availability, charge behavior, description, and status.
- **Hotel**: The property selected when configuring hotel-level amenity assignments.
- **RoomType**: The room category selected when configuring room-type-level amenity assignments.
- **Room**: The individual room selected when configuring room-level amenity assignments.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Authorized users can reach any Amenities Master list from the main menu in no more than two navigation actions.
- **SC-002**: Administrators can create or update an amenity category or amenity in under 2 minutes during acceptance testing.
- **SC-003**: Hotel, room type, and room amenity assignment changes can be completed with one save action per selected target.
- **SC-004**: 100% of invalid required-field, duplicate, compatibility, and paid-charge submissions are blocked or returned with a clear user-facing message.
- **SC-005**: 90% of acceptance-test users can complete the primary add/edit/list flows without support from a developer or database administrator.
- **SC-006**: After a successful save, users see the updated list state within 2 seconds under normal operating conditions.

## Assumptions

- "Aminities Master" in the request means the user-facing menu label should be spelled "Amenities Master".
- Existing authentication and authorization patterns decide which users can access setup menus.
- Existing amenity setup capabilities cover Amenity Categories, Amenities, Hotel Amenities, and Room Type Amenities.
- Room Amenities UI is in scope, but saving room-level assignments depends on a room-level amenity capability being available before full implementation.
- Room-level amenity assignments apply to individual rooms and do not edit room-type defaults.
- Add and edit can be presented as inline editing, a dedicated form, or a modal as long as the user can complete the stated flows.
