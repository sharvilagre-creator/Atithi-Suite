# UI Contract: Responsive Left Menu

## Scope

This contract defines the user-facing navigation catalog for the "Masters / Setup" left pane menu. It is a frontend UI contract, not a backend API contract.

## Palette Contract

The menu must keep the existing Atithi Suite color combination:

- Page/sidebar surface: existing light gray legacy surface.
- Header and table-like accents: existing navy gradient.
- Divider/accent: existing gold/dark gold.
- Normal navigation text: existing gray.
- Active/hover navigation text: existing teal highlight.
- Existing legacy sidebar icon classes and image assets should remain unless an asset is missing.

No new dominant palette should be introduced for this feature.

## Behavior Contract

- The left pane exposes one parent menu labeled "Masters / Setup".
- Parent and submenu groups are expandable and collapsible.
- The active available item is highlighted when reached through menu navigation or a direct route.
- Desktop uses the existing left pane placement.
- Tablet and mobile use the existing navigation toggle pattern and keep all menu text readable.
- Unavailable future items must not navigate to missing routes.
- Every node exposes a stable `id` for future role based access.
- V1 filtering is a navigation aid only. Backend authorization and audit logging remain required when role permission management is implemented.

## Menu Catalog

| Seq | Menu | Submenu | Item ID | Master / Form Name | Availability | Route Strategy |
| --: | ---- | ------- | ------- | ------------------ | ------------ | -------------- |
| 1 | Masters / Setup | Property Setup | `hotels-properties` | Hotels / Properties | Available | Existing property hotels route |
| 2 | Masters / Setup | Property Setup | `hotel-settings` | Hotel Settings | Available | Existing hotel settings routes |
| 3 | Masters / Setup | Property Setup | `buildings-wings` | Buildings / Wings | Available | Existing buildings route |
| 4 | Masters / Setup | Property Setup | `floors` | Floors | Available | Existing floor setup route |
| 5 | Masters / Setup | Room Setup | `room-types` | Room Types | Available | Existing room types route |
| 6 | Masters / Setup | Room Setup | `bed-types` | Bed Types | Available | Existing bed types route |
| 7 | Masters / Setup | Room Setup | `room-view-types` | Room View Types | Available | Existing room view types route |
| 8 | Masters / Setup | Room Setup | `rooms` | Rooms | Available | Existing rooms route |
| 9 | Masters / Setup | Rate & Inventory | `meal-plans` | Meal Plans | Available | Rate & Inventory setup route |
| 10 | Masters / Setup | Rate & Inventory | `cancellation-no-show-policies` | Cancellation / No-show Policies | Available | Rate & Inventory setup route |
| 11 | Masters / Setup | Rate & Inventory | `rate-plans` | Rate Plans | Available | Rate & Inventory setup route |
| 12 | Masters / Setup | Rate & Inventory | `tax-profiles` | Tax Profiles | Available | Rate & Inventory setup route |
| 13 | Masters / Setup | Rate & Inventory | `room-rate-calendar` | Room Rate Calendar | Available | Rate & Inventory setup route |
| 14 | Masters / Setup | Rate & Inventory | `room-inventory-calendar` | Room Inventory Calendar | Available | Rate & Inventory setup route |
| 15 | Masters / Setup | Guest & Customer | `customer-types` | Customer Types | Available | Guest & Customer setup route |
| 16 | Masters / Setup | Guest & Customer | `guest-types` | Guest Types | Available | Guest & Customer setup route |
| 17 | Masters / Setup | Guest & Customer | `guest-categories` | Guest Categories | Available | Guest & Customer setup route |
| 18 | Masters / Setup | Guest & Customer | `document-types` | Document Types | Available | Guest & Customer setup route |
| 19 | Masters / Setup | Guest & Customer | `corporate-customers` | Corporate Customers | Available | Guest & Customer setup route |
| 20 | Masters / Setup | Source & Channels | `booking-sources` | Booking Sources | Future | No broken navigation |
| 21 | Masters / Setup | Source & Channels | `travel-agents-ota` | Travel Agents / OTA | Future | No broken navigation |
| 22 | Masters / Setup | Billing & Promotions | `payment-methods` | Payment Methods | Future | No broken navigation |
| 23 | Masters / Setup | Billing & Promotions | `promo-codes-discounts` | Promo Codes / Discounts | Future | No broken navigation |
| 24 | Masters / Setup | Communication | `notification-templates` | Notification Templates | Future | No broken navigation |

## Prefix Rules

Admin and Owner use the same catalog with different route prefixes:

- Admin prefix: `/admin`
- Owner prefix: `/owner`

Available route targets map beneath each prefix. Example: the Hotels / Properties item maps to `/admin/property/hotels` for Admin and `/owner/property/hotels` for Owner.

## Acceptance Checks

- Catalog contains exactly 24 revised menu items.
- All item IDs are unique.
- Global sequences 1 through 24 are present exactly once.
- Existing available forms navigate without route errors for Admin and Owner.
- Future items are visible or intentionally hidden according to product readiness, but never route to a missing form.
- Active state works for direct route visits.
