# Feature Specification: Responsive Left Menu

**Feature Branch**: `012-responsive-left-menu`  
**Created**: 2026-05-06  
**Status**: Draft  
**Input**: User description: "Develop responsive menu in the left pane for an online/walk-in hotel and room booking system so role based access can be provided in future. Include the revised Masters / Setup menu hierarchy and exact sequence for property, room, rate and inventory, guest and customer, source and channels, billing and promotions, and communication setup."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Browse Masters Setup Navigation (Priority: P1)

As a hotel administrator or property owner, I want a left pane menu that groups all hotel master setup forms under "Masters / Setup" so I can quickly find the correct setup area while configuring the booking system.

**Why this priority**: This is the core value of the feature; the setup forms become discoverable only when the hierarchy is visible, ordered, and easy to scan.

**Independent Test**: Can be tested by opening the booking management area and verifying that the full Masters / Setup hierarchy appears in the required order with all 24 revised menu item names.

**Acceptance Criteria**:

1. **Given** an authorized staff user is in the booking management area, **When** the left pane menu is displayed, **Then** the user sees "Masters / Setup" as the parent menu with the required submenu groups.
2. **Given** the user expands "Masters / Setup", **When** the submenu groups are shown, **Then** the groups appear in this order: Property Setup, Room Setup, Rate & Inventory, Guest & Customer, Source & Channels, Billing & Promotions, Communication.
3. **Given** the user expands any submenu group, **When** its master/form items are shown, **Then** the items appear in the sequence defined in the Menu Catalog.

---

### User Story 2 - Use the Menu Across Screen Sizes (Priority: P2)

As a front desk or back-office user, I want the left pane menu to work on desktop, tablet, and mobile screens so I can use the same setup navigation from different devices.

**Why this priority**: Hotel operations may happen at reception desks, laptops, tablets, and smaller devices; the navigation must remain usable without hiding required setup options.

**Independent Test**: Can be tested by viewing the menu at desktop, tablet, and mobile widths and confirming that the hierarchy remains reachable without overlapping page content.

**Acceptance Criteria**:

1. **Given** the user is on a desktop-sized screen, **When** the menu is open, **Then** it appears as a left pane and the main page content remains readable.
2. **Given** the user is on a tablet or mobile-sized screen, **When** the menu is opened, **Then** the user can navigate the full hierarchy without menu text being clipped or overlapping content.
3. **Given** the menu contains expanded groups, **When** the screen size changes, **Then** the menu remains in a usable state and the active item remains identifiable.

---

### User Story 3 - Prepare Navigation for Future Role Access (Priority: P3)

As a system administrator, I want each menu and form item to have a stable access identity so future role based access can show or hide items without redesigning the menu.

**Why this priority**: Role based access is not the first user-visible behavior, but the menu must be structured now so permission rules can be applied later consistently.

**Independent Test**: Can be tested by reviewing each menu, submenu, and master/form item and confirming it has a stable identity, display name, sequence, and intended access scope.

**Acceptance Criteria**:

1. **Given** the menu catalog is reviewed, **When** each item is inspected, **Then** every parent menu, submenu, and master/form item has a stable identity suitable for future permissions.
2. **Given** role based access is introduced later, **When** a role is allowed or denied a specific master/form item, **Then** the rule can target that item without depending on its display text alone.
3. **Given** a user does not have access to any item within a submenu in the future, **When** permission filtering is applied, **Then** the empty submenu can be hidden from that user.

### Edge Cases

- If a submenu has many items, the menu must remain scrollable and keyboard reachable without pushing critical page content off screen.
- If a user lands directly on a setup form route, the matching menu item must be highlighted when it exists in the catalog.
- If a master/form is not yet available, the menu must avoid sending users to a broken destination; it should either hide the unavailable item or show a clear unavailable state based on product readiness.
- If the user collapses and reopens the menu, the system should preserve enough context for the user to continue navigation without starting from the top every time.
- If role based access later hides all children of "Masters / Setup", the parent menu must not appear as an empty navigation section.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST provide a left pane navigation menu containing a parent menu named "Masters / Setup".
- **FR-002**: System MUST organize "Masters / Setup" into the submenu groups listed in the Menu Catalog.
- **FR-003**: System MUST display submenu groups and master/form items in the exact sequence defined in the Menu Catalog.
- **FR-004**: Users MUST be able to expand and collapse "Masters / Setup" and each submenu group independently.
- **FR-005**: Users MUST be able to identify the currently selected master/form item from the left pane.
- **FR-006**: System MUST support responsive behavior so the same menu hierarchy is usable on desktop, tablet, and mobile screen sizes.
- **FR-007**: System MUST keep menu text readable without clipping, overlapping, or requiring horizontal scrolling for normal item names.
- **FR-008**: System MUST keep the existing application color combination for the left pane menu and avoid introducing a new visual palette.
- **FR-009**: System MUST provide a stable menu identity for every parent menu, submenu, and master/form item so future role based access can target items consistently.
- **FR-010**: System MUST allow future role based access to hide inaccessible master/form items and hide parent groups that have no accessible child items.
- **FR-011**: System MUST avoid navigating users to unavailable or broken master/form destinations.
- **FR-012**: System MUST support direct navigation to an available master/form item from the menu.
- **FR-013**: System MUST preserve the active navigation context when users move between setup forms in the same menu hierarchy.
- **FR-014**: System MUST make the menu reachable with keyboard navigation and understandable to assistive technologies.
- **FR-015**: System MUST not include booking transaction workflows, guest reservation creation, payment collection, or master/form data entry implementation in this feature scope.
- **FR-016**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, and error responses.
- **FR-017**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be implemented in the backend.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST define whether the menu catalog introduces persistent configuration or remains application-managed configuration.
- **OR-002**: Feature MUST define audit log events for future user permission changes if role based access rules are later added.
- **OR-003**: Feature MUST define a rollback behavior that restores the previous navigation without blocking users from existing setup screens.

### Menu Catalog

| Seq | Menu | Submenu | Master / Form Name | Purpose |
| --: | ---- | ------- | ------------------ | ------- |
| 1 | Masters / Setup | Property Setup | Hotels / Properties | Main hotel/property setup |
| 2 | Masters / Setup | Property Setup | Hotel Settings | Operational, booking, billing, and numbering settings |
| 3 | Masters / Setup | Property Setup | Buildings / Wings | Main building, tower, wing, block |
| 4 | Masters / Setup | Property Setup | Floors | Ground floor, first floor, second floor |
| 5 | Masters / Setup | Room Setup | Room Types | Standard, Deluxe, Suite, Family Room |
| 6 | Masters / Setup | Room Setup | Bed Types | Single, Double, Queen, King, Twin |
| 7 | Masters / Setup | Room Setup | Room View Types | City View, Sea View, Garden View |
| 8 | Masters / Setup | Room Setup | Rooms | Actual rooms: 101, 102, 201 |
| 9 | Masters / Setup | Rate & Inventory | Meal Plans | Room Only, Breakfast, Half Board, Full Board |
| 10 | Masters / Setup | Rate & Inventory | Cancellation / No-show Policies | Cancellation and no-show rules |
| 11 | Masters / Setup | Rate & Inventory | Rate Plans | Room Only, Breakfast Rate, Non-refundable |
| 12 | Masters / Setup | Rate & Inventory | Tax Profiles | GST, VAT, city tax, tourism tax |
| 13 | Masters / Setup | Rate & Inventory | Room Rate Calendar | Date-wise room price |
| 14 | Masters / Setup | Rate & Inventory | Room Inventory Calendar | Date-wise room availability |
| 15 | Masters / Setup | Guest & Customer | Customer Types | Individual, Corporate, OTA, Walk-in |
| 16 | Masters / Setup | Guest & Customer | Guest Types | Primary Adult, Adult, Child, Infant |
| 17 | Masters / Setup | Guest & Customer | Guest Categories | Regular, VIP, Corporate, Repeat Guest |
| 18 | Masters / Setup | Guest & Customer | Document Types | Aadhaar, Passport, Driving License |
| 19 | Masters / Setup | Guest & Customer | Corporate Customers | Company customers and credit billing |
| 20 | Masters / Setup | Source & Channels | Booking Sources | Website, Front Desk, OTA, Phone, Agent |
| 21 | Masters / Setup | Source & Channels | Travel Agents / OTA | Booking.com, Agoda, local agents |
| 22 | Masters / Setup | Billing & Promotions | Payment Methods | Cash, Card, UPI, Bank Transfer |
| 23 | Masters / Setup | Billing & Promotions | Promo Codes / Discounts | Offers, coupon codes, discounts |
| 24 | Masters / Setup | Communication | Notification Templates | Email, SMS, WhatsApp templates |

### Key Entities *(include if feature involves data)*

- **Menu**: A top-level navigation section, including display name, stable identity, sequence, and visible state.
- **Submenu**: A grouped navigation section under a menu, including display name, stable identity, parent menu, sequence, expanded state, and child items.
- **Menu Item**: A navigable master/form entry, including display name, stable identity, parent submenu, sequence, purpose, destination availability, active state, and future access scope.
- **Role Access Rule**: A future permission rule that can allow or deny a role access to a menu, submenu, or menu item.
- **User Role**: A named access group that will eventually determine which setup menu items a user can view or use.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of the 24 revised menu items are visible in the required sequence for a user with full setup access.
- **SC-002**: Users can reach any available master/form item under "Masters / Setup" within 3 menu interactions after opening the left pane.
- **SC-003**: The menu remains usable without horizontal scrolling or overlapping page content at common desktop, tablet, and mobile screen widths.
- **SC-004**: At least 90% of test users can find a named setup form from the menu on their first attempt during usability validation.
- **SC-005**: Every parent menu, submenu, and master/form item has a stable identity available for future role based access configuration.
- **SC-006**: Direct page visits to available setup forms highlight the matching menu item in 100% of tested menu destinations.
- **SC-007**: Visual review confirms the left pane uses the existing application color combination across desktop, tablet, and mobile layouts.

## Assumptions

- The initial release shows the full Masters / Setup menu to users who already have access to the management area.
- Future role based access will use the menu identities defined by this feature, but detailed role administration screens are outside this feature scope.
- This feature defines navigation and access readiness only; it does not create the underlying master forms that are not already available.
- The menu should use the displayed labels exactly as provided unless later product copy updates are approved.
- The existing Atithi Suite left pane color combination remains the approved visual direction for this feature.
- Responsive behavior includes desktop, tablet, and mobile layouts for authenticated hotel management users.
- Existing authentication and high-level authorization continue to decide who can enter the management area.
