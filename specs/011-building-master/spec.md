# Feature Specification: Building Master in Hotel Wizard

**Feature Branch**: `011-building-master`  
**Created**: 2026-05-06  
**Status**: Draft  
**Input**: User description: "Add a Building Master form under the Add Hotel wizard as a new tab after Amenities & Media. Fields: Hotel, Building Code, Building / Wing Name, Description, Display Order, Status. Grid columns: Hotel Name, Building Code, Building Name, Display Order, Status, Actions. Persist to dbo.Buildings."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Add Building While Creating Hotel (Priority: P1)

A hotel administrator can define one or more buildings/wings as part of the Add Hotel flow so the property structure is ready before floors and rooms are configured.

**Why this priority**: Buildings are foundational hotel inventory data. Floors and rooms depend on buildings, so setup must be available in the hotel creation journey.

**Independent Test**: Start Add Hotel, complete required hotel details, open the Building Master tab, add a building, save the hotel as draft, reopen the hotel, and verify the building is listed.

**Acceptance Criteria**:

1. **Given** a user is on Add Hotel, **When** they open the Building Master tab and enter Hotel, Building Code, Building / Wing Name, Display Order, and Status, **Then** the building is added to the grid before final save.
2. **Given** a hotel draft contains building rows, **When** the user saves as draft or activates the hotel, **Then** building rows are persisted with that hotel.

---

### User Story 2 - Edit or Delete Building Rows (Priority: P2)

A hotel administrator can correct building details or remove an incorrect building before or during hotel edit.

**Why this priority**: Operational setup often changes while onboarding a property, and users need safe correction without leaving the wizard.

**Independent Test**: Open an existing hotel with buildings, edit a building name and status, delete another building, save, reopen, and verify only the retained rows appear with updated values.

**Acceptance Criteria**:

1. **Given** a building appears in the grid, **When** the user clicks Edit, updates fields, and saves the row, **Then** the grid reflects the updated values.
2. **Given** a building appears in the grid, **When** the user deletes the row and saves the hotel, **Then** the building no longer appears in active building lists.

---

### User Story 3 - Prevent Invalid Building Setup (Priority: P3)

A hotel administrator receives clear validation feedback when required or duplicate building values are entered.

**Why this priority**: Building codes are used by downstream floor, room, and import workflows, so incorrect setup would create operational errors.

**Independent Test**: Try saving a blank building, duplicate building codes, invalid code characters, and invalid status values; verify each is rejected without losing valid rows.

**Acceptance Criteria**:

1. **Given** the Building Code or Building / Wing Name is blank, **When** the user tries to add the building, **Then** the row is rejected with a visible validation message.
2. **Given** a building code already exists for the same hotel, **When** the user tries to add or save another row with the same code, **Then** the duplicate is rejected.

### Edge Cases

- Building codes entered in lowercase are normalized to uppercase before persistence.
- Deleting a building in the hotel wizard marks it inactive/deleted rather than physically removing data needed by historical or dependent room setup records.
- The Building Master tab remains usable for both new hotel draft creation and existing hotel edit.
- If a save fails, the user remains in the wizard and receives a clear error message.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Users MUST be able to access a Building Master tab in the Add/Edit Hotel wizard after Amenities & Media.
- **FR-002**: Users MUST be able to add building rows with Hotel, Building Code, Building / Wing Name, Description, Display Order, and Status.
- **FR-003**: The listing grid MUST show Hotel Name, Building Code, Building Name, Display Order, Status, and Actions.
- **FR-004**: Users MUST be able to edit and delete building rows from the grid.
- **FR-005**: The system MUST require Hotel, Building Code, Building / Wing Name, and Status.
- **FR-006**: Building Code MUST be unique within the selected hotel among non-deleted buildings.
- **FR-007**: Building Code MUST be normalized to uppercase and limited to letters, numbers, hyphen, and underscore.
- **FR-008**: Building rows MUST be persisted in the Buildings data store for the hotel.
- **FR-009**: Deleted building rows MUST be soft-deleted or inactivated so dependent records are not orphaned.
- **FR-010**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-011**: Angular client-side validation MAY mirror backend constraints for usability, but backend validation remains authoritative.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: No new table is required because dbo.Buildings already exists; mapping and contract updates are required.
- **OR-002**: Building create, update, and delete operations affect room inventory setup and should be considered auditable property configuration changes.
- **OR-003**: Rollback is limited to reverting the wizard/API payload changes; existing Buildings data remains compatible with floor and room setup.

### Key Entities *(include if feature involves data)*

- **Hotel**: The property being created or edited; owns building rows.
- **Building**: A hotel building, wing, tower, or block with code, name, description, display order, status, and soft-delete state.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Users can add a building row in the hotel wizard in under 30 seconds after entering required values.
- **SC-002**: 100% of saved hotel building rows reappear when the hotel edit wizard is reopened.
- **SC-003**: Duplicate building codes for a hotel are rejected before or during save.
- **SC-004**: Existing floor and room setup selectors can continue using persisted building records without manual data repair.

## Assumptions

- Building Master belongs inside the existing Add/Edit Hotel wizard, not as a separate top-level Hotel Master menu item for this release.
- Existing authenticated Admin, Owner, and Manager property-management authorization applies.
- The UI should follow the existing Amenities Master and Hotel Wizard visual language.
- The current Buildings table remains the source of truth.
