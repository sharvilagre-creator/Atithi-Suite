# Feature Specification: Source Channel Masters

**Feature Branch**: `014-source-channel-masters`  
**Created**: 2026-05-08  
**Status**: Draft  
**Input**: User description: "Implement Source & Channels master forms for Booking Source Master and Travel Agent / OTA Master with add, edit, delete, and list behavior. Use a tab based workspace and refer Room Setup for consistency in UI and functionality. Booking Source Master uses Booking Source Code, Booking Source Name, Source Type, Commission Applicable, Display Order, Status, Default Commission Type, Default Commission Value, and External Source Code. Travel Agent / OTA Master uses Agent Code, Agent Name, Agent Type, Contact Person Name, Contact Email, Contact Phone, Commission Type, Commission Value, Payment Terms Days, External Agent Code, Status, and Remarks."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Open Source & Channels Workspace (Priority: P1)

As a hotel administrator or setup user, I want Source & Channels to appear as a tab based master workspace so booking source and channel partner setup can be managed from one consistent area.

**Why this priority**: The two masters are only useful when users can discover them from the main setup navigation and move between them without learning a different interaction pattern.

**Independent Test**: Sign in as an authorized setup user, open Source & Channels, and confirm the Booking Source Master and Travel Agent / OTA Master tabs are visible, ordered, and consistent with Room Setup behavior.

**Acceptance Criteria**:

1. **Given** an authorized setup user is signed in, **When** the user opens the main menu, **Then** Source & Channels is available as a setup area.
2. **Given** the Source & Channels workspace is open, **When** the tabs are shown, **Then** they appear in this sequence: Booking Source Master, Travel Agent / OTA Master.
3. **Given** the user switches between tabs, **When** each tab loads, **Then** the tab behavior, list layout, filter behavior, validation messages, empty states, action placement, paging, and save feedback are consistent with Room Setup.
4. **Given** a user without source and channel setup access is signed in, **When** the main menu is displayed, **Then** Source & Channels is not available to that user.

---

### User Story 2 - Maintain Booking Sources (Priority: P1)

As a setup user, I want to add, edit, delete, and list booking sources so reservations can identify where business came from and apply default commission handling where relevant.

**Why this priority**: Booking source classification is required for reporting, channel tracking, and consistent commission defaults across direct, OTA, agent, corporate, internal, mobile, and website bookings.

**Independent Test**: Create a booking source, edit its commission defaults and display order, verify it appears in the list grid, attempt duplicate and invalid saves, then delete it from active use.

**Acceptance Criteria**:

1. **Given** Booking Source Master is open, **When** records exist, **Then** the grid shows Booking Source Code, Booking Source Name, Source Type, Commission Applicable, Display Order, Status, and row actions.
2. **Given** the user adds or edits a booking source, **When** the form is displayed, **Then** Booking Source Code, Booking Source Name, Source Type, Commission Applicable, and Status are required.
3. **Given** the user adds or edits a booking source, **When** optional details are needed, **Then** the user can capture Display Order, Default Commission Type, Default Commission Value, and External Source Code.
4. **Given** the user selects Source Type, **When** choices are displayed, **Then** the available values are Direct, OTA, Agent, Corporate, Internal, Mobile, and Website.
5. **Given** Commission Applicable is disabled, **When** the user saves, **Then** the record can be saved without a positive commission value.
6. **Given** Commission Applicable is enabled, **When** the user saves a commission type that requires an amount, **Then** Default Commission Value must be present and non-negative.
7. **Given** a booking source code already exists in active records, **When** the user saves another record with the same code, **Then** the save is blocked with a field-level duplicate message.
8. **Given** a booking source is no longer needed, **When** the user deletes it, **Then** it is removed from active list results without corrupting historical booking references.

---

### User Story 3 - Maintain Travel Agents and OTAs (Priority: P1)

As a setup user, I want to manage travel agents, OTAs, corporate agents, local agents, and channel managers in one master so partner contact, commission, payment, and external mapping details remain current.

**Why this priority**: Agent and OTA records are essential for partner bookings, commission settlement, external channel references, and contact follow-up.

**Independent Test**: Create an OTA partner, create a travel agent partner, edit contact and commission details, verify the grid columns, attempt duplicate and invalid saves, and delete a partner from active use.

**Acceptance Criteria**:

1. **Given** Travel Agent / OTA Master is open, **When** records exist, **Then** the grid shows Agent Code, Agent Name, Agent Type, Contact Person, Contact Phone, Commission Type, Commission Value, Payment Terms, Status, and row actions.
2. **Given** the user adds or edits an agent record, **When** the form is displayed, **Then** Agent Code, Agent Name, Agent Type, and Status are required.
3. **Given** the user adds or edits an agent record, **When** optional details are needed, **Then** the user can capture Contact Person Name, Contact Email, Contact Phone, Commission Type, Commission Value, Payment Terms Days, External Agent Code, and Remarks.
4. **Given** the user selects Agent Type, **When** choices are displayed, **Then** the available values are TravelAgent, OTA, CorporateAgent, LocalAgent, and ChannelManager.
5. **Given** the user selects Commission Type, **When** choices are displayed, **Then** the available values are None, Percentage, FixedAmount, PerBooking, and PerNight.
6. **Given** Commission Type is None, **When** the user saves, **Then** the record can be saved without a commission value.
7. **Given** Commission Type is Percentage, FixedAmount, PerBooking, or PerNight, **When** the user saves, **Then** Commission Value must be present and non-negative.
8. **Given** Payment Terms Days is entered, **When** the user saves, **Then** the value must be zero or greater.
9. **Given** Contact Email is entered, **When** the user saves, **Then** it must be in a valid email format.
10. **Given** an agent code already exists for the same property in active records, **When** the user saves another record with the same code, **Then** the save is blocked with a field-level duplicate message.
11. **Given** an agent or OTA is no longer needed, **When** the user deletes it, **Then** it is removed from active list results without corrupting historical booking or settlement references.

---

### User Story 4 - Search, Filter, and Recover From Errors (Priority: P2)

As a setup user, I want clear list controls and recoverable save behavior so I can find records quickly and correct data issues without losing work.

**Why this priority**: The masters can grow over time, and user confidence depends on predictable list navigation, validation, and retry behavior.

**Independent Test**: Search each list by code or name, filter by type and status, trigger validation errors, retry a failed save, and confirm the form preserves user-entered values.

**Acceptance Criteria**:

1. **Given** either master list is open, **When** the user searches by code or name, **Then** matching records are shown without changing the selected tab.
2. **Given** either master list is open, **When** the user filters by type or status, **Then** the grid shows only records matching the selected filter.
3. **Given** either master list has more records than one page, **When** the user changes page or page size, **Then** list state is preserved while the user remains in the same tab.
4. **Given** a save fails for user-correctable validation, **When** the form is returned to the user, **Then** entered values remain visible and clear field-level messages identify what must be fixed.
5. **Given** the user has unsaved changes in either form, **When** the user closes the form or changes tabs, **Then** the system warns before discarding those changes.

### Edge Cases

- No booking sources or no agents exist when a tab is opened for the first time.
- Source Type, Agent Type, Commission Type, or Status values become unavailable while a form is open.
- A duplicate code differs only by casing or surrounding whitespace.
- Commission Applicable is changed after a commission type and value were entered.
- Commission Type is changed to None after a value was entered.
- Commission value is negative, blank when required, or too large to be handled consistently.
- Percentage commission exceeds the accepted percentage range.
- Payment Terms Days is blank, zero, negative, or unusually high.
- Contact email, phone, external code, or remarks contains leading/trailing whitespace.
- A delete is attempted for a record already used by historical bookings, channel mappings, or commission records.
- A user navigates away during a slow save, delete, or list refresh.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST provide a Source & Channels workspace in the main setup menu for authorized users.
- **FR-002**: System MUST show the Source & Channels tabs in this exact sequence: Booking Source Master, Travel Agent / OTA Master.
- **FR-003**: System MUST keep Source & Channels visual patterns, tab behavior, filter behavior, validation presentation, empty states, paging, action placement, and save feedback consistent with Room Setup.
- **FR-004**: System MUST support list, add, edit, delete, and active-status management for Booking Source Master records.
- **FR-005**: System MUST support list, add, edit, delete, and active-status management for Travel Agent / OTA Master records.
- **FR-006**: System MUST remove deleted master records from active list results while preserving historical booking, reporting, and settlement references.
- **FR-007**: System MUST show row actions for edit and delete wherever the user has permission to perform those actions.
- **FR-008**: System MUST require Booking Source Code, Booking Source Name, Source Type, Commission Applicable, and Status for booking source saves.
- **FR-009**: System MUST allow Display Order, Default Commission Type, Default Commission Value, and External Source Code to be captured for booking sources.
- **FR-010**: System MUST list booking source grid columns as Booking Source Code, Booking Source Name, Source Type, Commission Applicable, Display Order, Status, and Actions.
- **FR-011**: System MUST support these booking source type values: Direct, OTA, Agent, Corporate, Internal, Mobile, and Website.
- **FR-012**: System MUST support booking source examples including WEBSITE - Website, MOBILE_APP - Mobile App, FRONT_DESK - Front Desk, PHONE - Phone Booking, WALK_IN - Walk-in, OTA - OTA, TRAVEL_AGENT - Travel Agent, and CORPORATE - Corporate.
- **FR-013**: System MUST prevent duplicate active booking source codes.
- **FR-014**: System MUST require Agent Code, Agent Name, Agent Type, and Status for travel agent and OTA saves.
- **FR-015**: System MUST allow Contact Person Name, Contact Email, Contact Phone, Commission Type, Commission Value, Payment Terms Days, External Agent Code, and Remarks to be captured for travel agents and OTAs.
- **FR-016**: System MUST list travel agent and OTA grid columns as Agent Code, Agent Name, Agent Type, Contact Person, Contact Phone, Commission Type, Commission Value, Payment Terms, Status, and Actions.
- **FR-017**: System MUST support these agent type values: TravelAgent, OTA, CorporateAgent, LocalAgent, and ChannelManager.
- **FR-018**: System MUST support these commission type values: None, Percentage, FixedAmount, PerBooking, and PerNight.
- **FR-019**: System MUST prevent duplicate active agent codes within the same property.
- **FR-020**: System MUST validate email format when Contact Email is provided.
- **FR-021**: System MUST validate that Payment Terms Days is zero or greater when provided.
- **FR-022**: System MUST validate that commission values are non-negative when provided.
- **FR-023**: System MUST require a commission value when a selected commission type requires an amount.
- **FR-024**: System MUST allow commission value to be blank or zero when commission is not applicable or Commission Type is None.
- **FR-025**: System MUST allow users to search each list by code and name.
- **FR-026**: System MUST allow users to filter each list by type and status.
- **FR-027**: System MUST preserve selected tab and list state after add, edit, delete, search, filter, and paging actions.
- **FR-028**: System MUST show clear field-level messages for user-correctable validation failures and clear screen-level messages for save, delete, permission, or loading failures.
- **FR-029**: System MUST warn users before discarding unsaved add or edit form changes.
- **FR-030**: If service contracts change to support these screens, user-facing contract documentation MUST be updated with request fields, response fields, authorization behavior, and error behavior.
- **FR-031**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be enforced outside the user interface.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST define database migration impact or state that no schema change is needed during planning.
- **OR-002**: Existing data rules MUST be checked during planning to confirm they support all requested Source Type, Agent Type, Commission Type, Status, optional field, remarks, and delete behavior.
- **OR-003**: The source and channel masters MUST protect code uniqueness at the system-of-record level in addition to user-facing validation.
- **OR-004**: Delete behavior MUST be recoverable or reversible enough to protect historical booking, reporting, commission, and settlement records.
- **OR-005**: Add, edit, and delete operations MUST leave each master in a consistent state if a save, validation, permission, or connectivity failure occurs.
- **OR-006**: Changes to source and channel records that can affect booking classification, commission defaults, external mappings, or settlement handling MUST be auditable.
- **OR-007**: List views MUST handle growing master data through search, filters, and paging so users do not receive an unusable page.

### Key Entities *(include if feature involves data)*

- **BookingSource**: A booking origin identified by code and name, classified by source type, commission applicability, optional default commission details, optional external source code, display order, status, and deletion state.
- **TravelAgentOrOTA**: A channel partner identified by agent code and name, classified by agent type, contact details, commission details, payment terms, optional external agent code, remarks, status, property scope, and deletion state.
- **SourceType**: The booking source classification used for direct, OTA, agent, corporate, internal, mobile, and website bookings.
- **AgentType**: The partner classification used for travel agents, OTAs, corporate agents, local agents, and channel managers.
- **CommissionType**: The commission calculation category used to indicate none, percentage, fixed amount, per booking, or per night commission handling.
- **Status**: The operational state that determines whether a source or agent remains available for new setup and booking use.
- **ExternalMappingCode**: A code used to align a booking source or partner with an external channel, OTA, or channel manager reference.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Authorized users can reach Source & Channels from the main setup menu in no more than two navigation actions.
- **SC-002**: The two Source & Channels tabs appear in the requested sequence for 100% of acceptance-test sessions.
- **SC-003**: 100% of requested Booking Source Master form fields and grid columns are present during acceptance testing.
- **SC-004**: 100% of requested Travel Agent / OTA Master form fields and grid columns are present during acceptance testing.
- **SC-005**: 100% of requested Source Type, Agent Type, and Commission Type values are available for selection.
- **SC-006**: 100% of duplicate active booking source codes and duplicate active agent codes are blocked before or during save with a clear user-facing message.
- **SC-007**: Administrators can create or update a booking source or agent record in under 2 minutes during acceptance testing.
- **SC-008**: Delete actions remove records from active list results in 100% of tested allowed-delete scenarios.
- **SC-009**: Validation failures preserve entered form values and identify the affected field in 100% of tested user-correctable scenarios.
- **SC-010**: At least 90% of acceptance-test users can complete add, edit, delete, search, and filter flows for both tabs without developer or database administrator support.

## Assumptions

- The user-facing menu label is "Source & Channels".
- The workspace is part of the authenticated hotel setup experience and follows the same authorization model used by other setup masters.
- Booking Source Master records are treated as shared booking-source definitions unless planning identifies an existing property-specific rule.
- Travel Agent / OTA Master records are treated as property-specific partner records.
- Status values include at least Active and Inactive; any additional supported status such as Blocked may be planned only if it does not conflict with the requested master forms.
- Delete means removing a record from active operational use while preserving historical references.
- Default Commission Type for booking sources uses the same commission type value set as Travel Agent / OTA Master unless planning identifies an approved narrower rule.
