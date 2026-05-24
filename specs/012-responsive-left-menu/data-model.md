# Data Model: Responsive Left Menu

## Entity: Menu Node

Represents any node in the navigation tree: parent menu, submenu group, or setup item.

Fields:

- `id`: Stable identity used for active state, tests, analytics, and future role based access.
- `label`: User-facing menu text from the revised catalog.
- `sequence`: Numeric ordering within the parent.
- `level`: Parent, group, or item.
- `iconClass`: Existing legacy icon class for top-level display where applicable.
- `children`: Ordered child menu nodes.
- `route`: Optional route for available navigable items.
- `availability`: Available or future/unavailable.
- `purpose`: Short business purpose for the setup item.
- `accessScope`: Future permission identity or scope name.

Relationships:

- One parent menu has seven submenu group nodes.
- One submenu group has one or more setup item nodes.
- A setup item may map to a route when the form is available.

Validation:

- `id` is required and unique across the menu catalog.
- `label` is required and matches the revised catalog.
- `sequence` is required and unique within a parent.
- Parent and group nodes must have at least one child unless filtered out by future access rules.
- Navigable items must have an available route.
- Future/unavailable items must not trigger navigation to a missing form.

## Entity: Menu Group

Represents a named submenu under "Masters / Setup".

Fields:

- `id`: Stable group identity.
- `label`: Property Setup, Room Setup, Rate & Inventory, Guest & Customer, Source & Channels, Billing & Promotions, or Communication.
- `sequence`: Group order under "Masters / Setup".
- `children`: Ordered setup items.
- `expanded`: Runtime UI state.

Validation:

- Groups appear in the exact sequence defined by the revised specification.
- Empty groups are hidden only after future access filtering removes all children.

## Entity: Setup Menu Item

Represents one of the 24 revised setup menu entries.

Fields:

- `id`: Stable item identity, such as `hotels-properties`, `hotel-settings`, or `room-types`.
- `label`: Display name from the revised catalog.
- `sequence`: Global sequence from 1 to 24.
- `groupId`: Parent menu group identity.
- `route`: Existing route when available.
- `availability`: Available or future/unavailable.
- `purpose`: Business purpose from the approved catalog.
- `activeMatch`: Route matching rule for highlighting the active item.
- `accessScope`: Future role access target.

Validation:

- All 24 revised items are represented.
- Global sequences 1 through 24 are present exactly once.
- Labels match the revised menu catalog unless a later product copy decision changes them.
- Available items activate correctly on direct route visits.
- Future/unavailable items are readable but do not produce broken navigation.

## Entity: Role Access Target

Represents the future permission handle for a menu node.

Fields:

- `targetId`: Stable menu node identity.
- `targetType`: Menu, group, or item.
- `defaultVisibility`: Visible for the current v1 management users.
- `futureRoles`: Role names expected to use the target later, such as Admin, Owner, Manager, or Staff.

Validation:

- Each menu node has exactly one role access target.
- Future access filtering can remove item nodes and then remove empty parent groups.

## Revised Item Catalog

| Seq | Group | Item |
| --: | ----- | ---- |
| 1 | Property Setup | Hotels / Properties |
| 2 | Property Setup | Hotel Settings |
| 3 | Property Setup | Buildings / Wings |
| 4 | Property Setup | Floors |
| 5 | Room Setup | Room Types |
| 6 | Room Setup | Bed Types |
| 7 | Room Setup | Room View Types |
| 8 | Room Setup | Rooms |
| 9 | Rate & Inventory | Meal Plans |
| 10 | Rate & Inventory | Cancellation / No-show Policies |
| 11 | Rate & Inventory | Rate Plans |
| 12 | Rate & Inventory | Tax Profiles |
| 13 | Rate & Inventory | Room Rate Calendar |
| 14 | Rate & Inventory | Room Inventory Calendar |
| 15 | Guest & Customer | Customer Types |
| 16 | Guest & Customer | Guest Types |
| 17 | Guest & Customer | Guest Categories |
| 18 | Guest & Customer | Document Types |
| 19 | Guest & Customer | Corporate Customers |
| 20 | Source & Channels | Booking Sources |
| 21 | Source & Channels | Travel Agents / OTA |
| 22 | Billing & Promotions | Payment Methods |
| 23 | Billing & Promotions | Promo Codes / Discounts |
| 24 | Communication | Notification Templates |

## State Transitions

- Collapsed menu -> Expanded menu when a user activates the parent toggle.
- Expanded menu -> Collapsed menu when a user activates the parent toggle again.
- No active item -> Active item when current route matches an available item.
- Available item -> Navigated item when selected.
- Future/unavailable item -> No navigation, with a clear unavailable state.
- Full catalog -> Filtered catalog when future role rules are applied.
