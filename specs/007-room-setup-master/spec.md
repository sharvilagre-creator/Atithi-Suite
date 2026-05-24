# Feature Specification: Room Setup Master

**Feature Branch**: `007-room-setup-master`  
**Created**: 2026-05-03  
**Status**: Draft  
**Input**: User description: "Develop Property submenu Room Setup master forms for Bed Type Master, Room View Type Master, Floor Master, Room Type Master, Room Master, Bulk Room Creation, Room Status Update, and Room Photo Upload. Follow the existing Amenities Master design, tab sequence, and validation style. Use existing room setup tables from the AtithiSuite schema. Enforce room validation, assignment, soft delete, inventory, status, bulk create, import, and reporting rules."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Open Room Setup Workspace (Priority: P1)

An authorized property administrator opens Property Setup and reaches all Room Setup master areas in the required numbered sequence.

**Why this priority**: Room setup work cannot be discovered or completed consistently unless the workspace and tab order are correct.

**Independent Test**: Sign in as a setup user, open Property Setup, choose Room Setup, and confirm the eight numbered tabs are visible and usable in sequence.

**Acceptance Criteria**:

1. **Given** an authorized setup user is signed in, **When** the user opens Property Setup, **Then** Room Setup is available under the Property menu.
2. **Given** the Room Setup workspace is open, **When** the tabs are shown, **Then** they appear in this sequence: Bed Type Master, Room View Type Master, Floor Master, Room Type Master, Room Master, Bulk Room Creation, Room Status Update, and Room Photo Upload.
3. **Given** a user without room setup access is signed in, **When** the Property menu is displayed, **Then** Room Setup is not available to that user.
4. **Given** the workspace is opened on a desktop or tablet viewport, **When** the user navigates between tabs, **Then** the layout, spacing, tab behavior, filtering pattern, empty states, and feedback style match the existing Amenities Master experience.

---

### User Story 2 - Maintain Room Setup Masters (Priority: P1)

An administrator maintains bed types, room view types, floors, and room types so the hotel has reusable setup data for physical rooms and online inventory.

**Why this priority**: Room records depend on these masters, and room types drive pricing and online availability.

**Independent Test**: Create or update one record in each setup master, verify required-field and duplicate validation, and confirm active records become selectable where needed.

**Acceptance Criteria**:

1. **Given** the Bed Type Master is open, **When** the administrator adds or edits a bed type, **Then** the user can capture code, name, description, display order, and status.
2. **Given** the Room View Type Master is open, **When** the administrator adds or edits a view type, **Then** the user can capture code, name, description, display order, and status.
3. **Given** the Floor Master is open, **When** the administrator adds or edits a floor, **Then** the user must select a hotel and building and can capture floor code, floor name, floor number, description, display order, and status.
4. **Given** the Room Type Master is open, **When** the administrator adds or edits a room type, **Then** the user must select a hotel and can capture room type code, room type name, occupancy, pricing, display order, online availability status, and active status.
5. **Given** a setup code or name would duplicate an active record where uniqueness is required, **When** the administrator saves, **Then** the save is blocked with a clear validation message.

---

### User Story 3 - Maintain Individual Rooms (Priority: P1)

An administrator creates, edits, views, filters, and deactivates physical rooms while preserving booking history and enforcing hotel-specific room rules.

**Why this priority**: Physical rooms are required before guests can be assigned to actual room numbers.

**Independent Test**: Add a room with valid required fields, attempt duplicate and cross-hotel selections, edit allowed details, deactivate a room without booking history, and confirm protected rooms cannot be deleted.

**Acceptance Criteria**:

1. **Given** the Room Master list is open, **When** rooms exist, **Then** the grid shows room number, room name, hotel, building, floor, room type, bed type, view type, occupancy status, housekeeping status, maintenance status, operational status, and booking availability.
2. **Given** the administrator opens the room form, **When** required details are missing, **Then** the form blocks saving and marks hotel, floor, room type, room number, occupancy status, housekeeping status, maintenance status, operational status, and booking availability as required.
3. **Given** a room number already exists for the same hotel, **When** the administrator saves another room with that number, **Then** the save is blocked.
4. **Given** the selected room type, floor, or building does not belong to the selected hotel, **When** the administrator saves, **Then** the save is blocked and the invalid field is identified.
5. **Given** the administrator saves a new active room, **When** the save succeeds, **Then** future sellable inventory for the room type reflects the added physical room.
6. **Given** a room has booking history, **When** the administrator attempts to remove it, **Then** the system prevents deletion and offers deactivation instead.
7. **Given** a room has future room assignments, **When** the administrator attempts to change its room type, **Then** the change is blocked with a clear explanation.

---

### User Story 4 - Bulk Create and Import Rooms (Priority: P2)

An administrator generates or imports many rooms, validates them before saving, and receives clear success and failed-row results.

**Why this priority**: Hotels often need to onboard many rooms at once, and bulk creation reduces setup time while still protecting data quality.

**Independent Test**: Generate rooms from a prefix and number range, preview the generated rows, save valid rows in one operation, then import a file with both valid and invalid rooms and verify the preview and result summary.

**Acceptance Criteria**:

1. **Given** Bulk Room Creation is open, **When** the administrator enters hotel, floor, room type, optional building, optional room number prefix, start number, end number, bed type, view type, and default status, **Then** the system previews every generated room number before saving.
2. **Given** generated rows include duplicate room numbers for the selected hotel, **When** the preview is produced or saved, **Then** the duplicate rows are skipped or shown as validation failures according to the chosen save mode.
3. **Given** the administrator confirms valid preview rows, **When** the bulk save runs, **Then** all valid rooms are created together and the user sees success and failed-row counts with row-level messages.
4. **Given** the administrator downloads the room import template, **When** the template is opened, **Then** it includes the room master fields required for validation and preview.
5. **Given** the administrator uploads a room import file, **When** validation completes, **Then** the user can review valid and invalid rows before importing.

---

### User Story 5 - Update Room Status and Assignment Eligibility (Priority: P2)

A manager updates room statuses and the system consistently determines whether a room can be assigned to a guest.

**Why this priority**: Housekeeping, maintenance, and operations depend on status updates rather than deleting rooms, and assignment rules protect guests from unsuitable rooms.

**Independent Test**: Change a room through active, dirty, occupied, out of service, out of order, inactive, and available states, then verify assignment eligibility and history reflect the rules.

**Acceptance Criteria**:

1. **Given** a room is Active, Vacant, Clean, and has no maintenance issue, **When** assignment eligibility is checked, **Then** the room can be assigned.
2. **Given** a room is Active, Vacant, and Dirty, **When** assignment eligibility is checked, **Then** the room cannot be assigned unless a manager override is explicitly allowed and recorded.
3. **Given** a room is Active and Occupied, **When** assignment eligibility is checked, **Then** the room cannot be assigned.
4. **Given** a room is Active and Out of Service, **When** assignment eligibility is checked, **Then** the room cannot be assigned.
5. **Given** a room is Active and Out of Order, **When** assignment eligibility is checked, **Then** the room cannot be assigned.
6. **Given** a room is Inactive, **When** assignment eligibility is checked, **Then** the room cannot be assigned.
7. **Given** a room is marked out of order for a date range, **When** the status save succeeds, **Then** blocked inventory for those dates reflects the outage.
8. **Given** a room is deactivated and has no future booking assignment, **When** the status save succeeds, **Then** future sellable inventory for the room type reflects the deactivation.

---

### User Story 6 - Upload Room Photos and Map Amenities (Priority: P3)

An administrator manages room photos and maps room-specific amenities so operations and guest-facing workflows can show accurate room details.

**Why this priority**: Photos and room amenity exceptions improve room quality information, but they depend on room records already existing.

**Independent Test**: Select a room, upload one or more valid photos, mark one as primary, remove an unused photo, map amenities, and confirm the room view reflects the saved media and amenities.

**Acceptance Criteria**:

1. **Given** Room Photo Upload is open, **When** the administrator selects a room, **Then** existing room photos are listed with status, display order, and primary-photo indication where available.
2. **Given** the administrator uploads valid room photos, **When** the save completes, **Then** the room shows the uploaded photos without requiring the user to leave the screen.
3. **Given** a room has multiple photos, **When** the administrator marks one photo as primary, **Then** only that photo is treated as primary for the room.
4. **Given** room amenity mapping is opened for a room, **When** the administrator saves compatible room-level amenity assignments, **Then** the room shows the saved amenity exceptions without changing room type defaults.

---

### User Story 7 - View Room Reports and History (Priority: P3)

A manager reviews room reports, status history, assignment history, maintenance history, and audit history for operational control.

**Why this priority**: Reports and history help verify setup quality and support day-to-day operations after the masters are in use.

**Independent Test**: Open each room report and history view, apply hotel and status filters, and verify the output matches room setup and status activity.

**Acceptance Criteria**:

1. **Given** report access is available, **When** the user opens Room List Report, Room Status Report, Floor Wise Room Report, Room Type Wise Room Report, Housekeeping Status Report, Out of Order Room Report, Out of Service Room Report, Room Maintenance History Report, or Room Assignment History Report, **Then** the report can be filtered by hotel and relevant room attributes.
2. **Given** a room has status or setup changes, **When** the user opens its history or audit view, **Then** the user can see the relevant previous and current values, actor, timestamp, and reason where recorded.

### Edge Cases

- A hotel has no buildings, floors, room types, bed types, or room view types when a user opens Room Master.
- A floor has no building selected or the selected building becomes inactive while editing.
- A selected room type, floor, building, bed type, or view type becomes inactive while a room form is open.
- Start number is greater than end number during bulk room creation.
- The bulk room number range creates more rows than the workspace can reasonably preview at once.
- Generated or imported room numbers have leading zeros, whitespace, mixed case, or special characters.
- A duplicate room number exists in the import file and in the selected hotel.
- A room has booking history but no future assignments.
- A room has future assignments and the administrator attempts to deactivate it or change its room type.
- A dirty-room assignment override is attempted by a user without manager override permission.
- A room is marked unavailable for booking while still active for internal operations.
- Photo upload includes unsupported file type, oversized file, duplicate file, or missing selected room.
- The user navigates away with unsaved room setup, bulk preview, status update, photo upload, or amenity mapping changes.
- Inventory adjustment cannot be completed after a room create, deactivate, or out-of-order update.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST provide a Room Setup workspace under Property Setup for authorized users.
- **FR-002**: System MUST show the Room Setup tabs in this exact sequence: Bed Type Master, Room View Type Master, Floor Master, Room Type Master, Room Master, Bulk Room Creation, Room Status Update, and Room Photo Upload.
- **FR-003**: System MUST keep Room Setup visual patterns, tab behavior, filter behavior, validation presentation, empty states, paging, and save feedback consistent with the existing Amenities Master workspace.
- **FR-004**: System MUST support list, add, edit, view, deactivate, and reactivate behavior for bed type, room view type, floor, room type, and room masters where those actions are allowed.
- **FR-005**: System MUST use soft delete or inactive status for room setup records that are removed from active use.
- **FR-006**: System MUST prevent hard deletion of rooms that have booking history.
- **FR-007**: System MUST let users search the Room Master list by room number.
- **FR-008**: System MUST let users filter the Room Master list by hotel, building, floor, room type, occupancy status, housekeeping status, maintenance status, operational status, and booking availability.
- **FR-009**: System MUST provide Room Master actions for viewing, editing, changing status, uploading photos, mapping amenities, deactivating, and viewing audit history.
- **FR-010**: System MUST require hotel, floor, room type, room number, occupancy status, housekeeping status, maintenance status, operational status, and booking availability when saving a room.
- **FR-011**: System MUST allow room name, bed type, room view type, phone extension, smoking allowed, extra bed allowed, and remarks to be captured as optional room details.
- **FR-012**: System MUST default new rooms to Vacant occupancy, Clean housekeeping, no maintenance issue, Active operational status, and available for booking unless the user chooses otherwise.
- **FR-013**: System MUST prevent duplicate room numbers within the same hotel.
- **FR-014**: System MUST validate that room type, floor, and building selections belong to the selected hotel before saving a room.
- **FR-015**: System MUST prevent inactive rooms from being assigned to guests.
- **FR-016**: System MUST prevent out-of-order rooms from being assigned to guests.
- **FR-017**: System MUST prevent dirty rooms from being assigned to guests unless an authorized manager override is explicitly allowed and recorded.
- **FR-018**: System MUST prevent occupied rooms from being assigned to another guest.
- **FR-019**: System MUST prevent out-of-service rooms from being assigned to guests.
- **FR-020**: System MUST restrict room type changes when the room has future assignments.
- **FR-021**: System MUST increase future inventory for the room type when a new active room is added.
- **FR-022**: System MUST reduce future inventory for the room type when a room is deactivated and has no future booking assignment.
- **FR-023**: System MUST increase blocked inventory for the affected dates when a room is marked out of order for a date range.
- **FR-024**: System MUST treat room type as the source for pricing and online availability, and treat room master as the source for physical rooms.
- **FR-025**: System MUST treat room inventory as date-wise room count and room assignment as the link between a booking and an actual room number.
- **FR-026**: System MUST ensure housekeeping and maintenance workflows update room status rather than deleting rooms.
- **FR-027**: System MUST generate a bulk room preview before saving generated rooms.
- **FR-028**: System MUST skip duplicate bulk room numbers or show them as validation failures before save.
- **FR-029**: System MUST create accepted bulk room rows as one all-or-nothing operation for the valid save set.
- **FR-030**: System MUST show success and failed-row details after bulk room save and room import.
- **FR-031**: System MUST support room import through template download, file upload, validation, preview, and import confirmation.
- **FR-032**: System MUST support room photo upload, primary-photo selection, display order, active or inactive status, and removal only where removal does not break room history requirements.
- **FR-033**: System MUST support room-level amenity mapping for room-specific exceptions without changing room type amenity defaults.
- **FR-034**: System MUST preserve audit or history details for room setup, status, photo, amenity, and assignment changes where the feature changes operational state.
- **FR-035**: System MUST provide Room List, Room Status, Floor Wise Room, Room Type Wise Room, Housekeeping Status, Out of Order Room, Out of Service Room, Room Maintenance History, and Room Assignment History reports.
- **FR-036**: System MUST show clear field-level messages for user-correctable validation failures and clear screen-level messages for save, import, inventory, or upload failures.
- **FR-037**: System MUST warn users before discarding unsaved changes in room setup forms, bulk previews, imports, status updates, photo upload, or room amenity mapping.
- **FR-038**: System MUST enforce the same room validation and assignment rules wherever room data is created, updated, imported, bulk-created, or assigned.
- **FR-039**: If service contracts change to support these screens, user-facing contract documentation MUST be updated with request fields, response fields, authorization behavior, and error behavior.
- **FR-040**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be enforced outside the user interface.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Required room setup master tables are expected to already exist; any missing support for uniqueness, status history, media, import tracking, or audit history MUST be identified during planning before implementation starts.
- **OR-002**: Room number uniqueness within a hotel MUST be protected at the system-of-record level in addition to user-facing validation.
- **OR-003**: Room setup and status changes that affect inventory, availability, assignment eligibility, or audit history MUST be recoverable through a rollback plan that does not delete booking history.
- **OR-004**: Room create, deactivate, out-of-order, bulk create, and import operations MUST leave inventory and room records in a consistent state if any part of the operation fails.
- **OR-005**: Photo upload failure MUST not corrupt room setup data or previously saved photos.
- **OR-006**: Reports and history views MUST handle hotels with large room counts through filtering or paging so the user does not receive an unusable page.

### Key Entities *(include if feature involves data)*

- **BedType**: A reusable bed configuration identified by code and name, with description, display order, and active status.
- **RoomViewType**: A reusable room view classification identified by code and name, with description, display order, and active status.
- **Building**: A hotel-specific physical building used to organize floors and rooms.
- **Floor**: A hotel-specific floor linked to a building, used to organize rooms.
- **RoomType**: A hotel-specific room category that controls pricing, occupancy, and online availability.
- **Room**: A physical room identified by hotel and room number, linked to floor, room type, optional bed type, optional view type, status fields, booking availability, and operational notes.
- **RoomInventory**: Date-wise room count used to track sellable and blocked room availability.
- **RoomAssignment**: The relationship between a booking and the actual room number assigned to the guest.
- **RoomStatusHistory**: A record of room status changes including prior state, new state, actor, timestamp, and reason where recorded.
- **RoomPhoto**: Media associated with an individual room, including display order, primary-photo indication, and active status where available.
- **RoomAmenityMapping**: Room-level amenity assignments that represent exceptions or details for an individual room.
- **RoomImportBatch**: A batch of uploaded or generated room rows with validation, preview, success, and failure results.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Authorized users can reach any Room Setup tab from Property Setup in no more than two navigation actions.
- **SC-002**: The eight Room Setup tabs appear in the requested sequence for 100% of acceptance-test sessions.
- **SC-003**: Administrators can create or update a single room master record in under 2 minutes during acceptance testing.
- **SC-004**: 100% of duplicate room numbers within the same hotel are blocked before or during save with a clear user-facing message.
- **SC-005**: 100% of invalid cross-hotel room type, floor, and building selections are blocked before or during save.
- **SC-006**: 100% of inactive, occupied, out-of-service, and out-of-order room assignment attempts are blocked.
- **SC-007**: Dirty-room assignment attempts are blocked unless an authorized manager override is recorded.
- **SC-008**: Bulk room creation previews generated room numbers before save in 100% of attempts.
- **SC-009**: Bulk create and import results show success and failed-row counts with row-level messages in 100% of completed operations.
- **SC-010**: Room create, deactivate, and out-of-order status changes update future sellable or blocked inventory consistently in 100% of tested scenarios.
- **SC-011**: 90% of acceptance-test users can complete the primary room setup, bulk create, status update, photo upload, and report flows without developer or database administrator support.
- **SC-012**: Room list filtering and search return visible results or a clear empty state within 2 seconds under normal operating conditions.

## Assumptions

- The user-facing menu label is "Room Setup" under Property Setup or the Property submenu.
- The existing Amenities Master workspace is the visual and interaction reference for tabbed master-data setup screens.
- Required room setup data tables already exist in the current AtithiSuite data model.
- Building selection is optional on the room form only when the selected floor or hotel setup can still unambiguously validate the room's hotel ownership.
- Room type controls pricing and online availability; individual rooms do not directly change pricing rules.
- Room inventory and booking assignment behavior already exists or will be extended in the planning phase to satisfy the inventory and assignment rules.
- Room photo storage, room status history, audit history, and import processing may require implementation planning if the existing system does not already provide complete support.
- Manager override permission uses the existing authorization model.
- Reports may be delivered as on-screen filtered reports first; export behavior is outside this specification unless added in a later planning step.
