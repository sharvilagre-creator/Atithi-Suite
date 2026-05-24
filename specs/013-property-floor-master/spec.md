# Feature Specification: Property Floor Master

**Feature Branch**: `013-property-floor-master`  
**Created**: 2026-05-08  
**Status**: Draft  
**Input**: User description: "Implement form with add edit delete list Floor Master under Property setup menu. Refer Buildings / wings master for consistency in UI. Usually this is a tab under Property Setup - menu Floors - tab 3.Floor Master. Partial form implementation exists. Fields: Hotel, Building / Wing, Floor Code, Floor Name, Floor Number, Description, Display Order, Status. Listing grid columns: Hotel Name, Building Name, Floor Code, Floor Name, Floor Number, Display Order, Status, Actions. SQL table Floors."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - List Floors From Property Setup (Priority: P1)

An authorized property setup user can open the Floors item under Property Setup and review all floor records using the same visual pattern as Buildings / Wings.

**Why this priority**: Floor setup belongs to the hotel property structure and depends on hotel/building context before rooms can be maintained.

**Independent Test**: Sign in as an Admin or Owner, open Masters / Setup -> Property Setup -> Floors, and verify the grid lists floors with hotel and building names plus search, hotel, building, and status filters.

**Acceptance Criteria**:

1. **Given** an authorized user is in Masters / Setup, **When** they select Property Setup -> Floors, **Then** the app opens the Floor Master screen under the Property Management shell.
2. **Given** floor records exist, **When** the grid loads, **Then** it shows Hotel Name, Building Name, Floor Code, Floor Name, Floor Number, Display Order, Status, and Actions.
3. **Given** the user applies search, hotel, building, or status filters, **When** the list refreshes or filters locally, **Then** only matching floor rows remain visible.

---

### User Story 2 - Add and Edit Floor Rows (Priority: P1)

An authorized property setup user can add or edit floor records for a selected hotel and building.

**Why this priority**: Rooms must be linked to a hotel floor, and floor data needs to be maintained before room creation is reliable.

**Independent Test**: Add `G - Ground Floor`, edit it to update display order or description, then reload the screen and verify the row persists.

**Acceptance Criteria**:

1. **Given** the Floor Master dialog is open, **When** the user selects Hotel and Building / Wing and enters Floor Code, Floor Name, optional Floor Number, Description, Display Order, and Status, **Then** the floor can be saved.
2. **Given** a floor row exists, **When** the user clicks Edit, changes one or more fields, and saves, **Then** the grid reflects the updated values.
3. **Given** required fields are missing, **When** the user attempts to save, **Then** the save is blocked with a clear validation message.

---

### User Story 3 - Delete Floors Safely and Surface Errors (Priority: P2)

An authorized property setup user can remove an incorrect floor from active use and receives clear feedback for duplicate or invalid floor setup.

**Why this priority**: Mistakes in setup must be correctable, but floor records may be referenced by rooms and should use existing backend soft-delete behavior.

**Independent Test**: Delete an unused floor and verify it no longer appears in the active grid; try duplicate floor code and cross-hotel building values and verify the backend error is shown.

**Acceptance Criteria**:

1. **Given** a floor row exists, **When** the user confirms Delete, **Then** the row is removed from active listings through the existing soft-delete endpoint.
2. **Given** a floor code already exists for the same hotel, **When** the user saves another floor with the same code, **Then** the save is rejected with a visible message.
3. **Given** a selected building does not belong to the selected hotel, **When** the user saves, **Then** backend validation rejects the request and the UI keeps the user on the form.

### Edge Cases

- A hotel has no buildings when the user tries to add a floor.
- Floor codes entered in lowercase are normalized to uppercase before persistence.
- Existing Room Setup floor deep links should continue to work until removed by a later cleanup.
- A backend save/delete fails because of validation, authorization, or server error.
- The Angular production build output folder is locked by a previous dev server or Visual Studio process.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Masters / Setup menu MUST route Property Setup -> Floors to the Property Management floor screen.
- **FR-002**: The Property Management route tree MUST expose a `floors` child route.
- **FR-003**: The Floor Master list MUST use hotel data from the property hotel service and floor/building data from existing room setup APIs.
- **FR-004**: The grid MUST show Hotel Name, Building Name, Floor Code, Floor Name, Floor Number, Display Order, Status, and Actions.
- **FR-005**: Users MUST be able to search by hotel, building, floor code, and floor name.
- **FR-006**: Users MUST be able to filter by Hotel, Building / Wing, and Status.
- **FR-007**: Users MUST be able to add floor rows with Hotel, Building / Wing, Floor Code, Floor Name, Floor Number, Description, Display Order, and Status.
- **FR-008**: Users MUST be able to edit existing floor rows using the same fields.
- **FR-009**: Users MUST be able to delete floor rows using the existing soft-delete API behavior.
- **FR-010**: Hotel, Building / Wing, Floor Code, Floor Name, and Status MUST be required.
- **FR-011**: Floor Code MUST be normalized to uppercase and remain unique per hotel among non-deleted floors.
- **FR-012**: The UI MUST use modal, grid, empty state, toast, button, spacing, and responsive patterns consistent with Buildings / Wings Master.
- **FR-013**: The UI MUST show user-correctable validation and backend error messages without losing entered values.
- **FR-014**: Existing backend Floor APIs and the `Floors` table SHOULD be reused unless a later schema gap is discovered.

### Operational Requirements

- **OR-001**: No database migration is required because `dbo.Floors` already contains the requested fields.
- **OR-002**: Floor deletion MUST preserve historical/dependent data by using the existing soft-delete path.
- **OR-003**: The change MUST be compatible with Admin and Owner route prefixes.
- **OR-004**: Rollback is limited to reverting Angular route/menu/component changes because existing backend endpoints remain unchanged.

### Key Entities

- **Hotel**: The property containing buildings and floors.
- **Building**: A hotel-specific building or wing that owns floors.
- **Floor**: A hotel-specific floor linked to a building and used by room setup.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Users can reach Floor Master from Masters / Setup -> Property Setup -> Floors in one menu click after opening the menu.
- **SC-002**: Users can add `G`, `F01`, `F02`, or `PENT` floor examples with valid hotel/building selections.
- **SC-003**: 100% of saved floor rows show the required listing columns after reload.
- **SC-004**: Duplicate floor codes for a hotel are rejected with a visible message.
- **SC-005**: Angular tests cover route/menu wiring and add/edit/delete behavior for the Property Floor Master screen.

## Assumptions

- Existing `RoomSetupController` floor endpoints are authoritative for Floor CRUD.
- Existing `RoomApiService` can continue serving floor/building API calls.
- Existing `HotelPropertyService` can provide the hotel list used by filters and form selection.
- Floor Master should now be surfaced under Property Setup even if the older Room Setup floor route remains available for compatibility.
