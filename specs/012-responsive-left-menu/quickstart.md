# Quickstart: Responsive Left Menu

## Prerequisites

- Node/npm matching `frontend/package-lock.json`
- Angular CLI through the project npm scripts

## Build Frontend

```powershell
Set-Location frontend
npm run build
```

Expected result:

```text
Application bundle generation complete.
```

## Run Targeted Frontend Tests

```powershell
Set-Location frontend
npm test -- --include src/app/shared/navigation/masters-setup-menu.config.spec.ts --include src/app/shared/layouts/admin-layout/admin-layout.component.spec.ts --include src/app/shared/layouts/owner-layout/owner-layout.component.spec.ts --watch=false
```

Expected result:

```text
Tests pass for revised 24-item menu catalog sequence, active state, responsive toggle behavior, unavailable-item behavior, and Admin/Owner route prefix behavior.
```

## Manual Smoke Test

1. Start the Angular app.
2. Sign in as an Admin user.
3. Open the Admin management layout.
4. Open the left pane menu and expand "Masters / Setup".
5. Confirm submenu groups appear in this order:
   - Property Setup
   - Room Setup
   - Rate & Inventory
   - Guest & Customer
   - Source & Channels
   - Billing & Promotions
   - Communication
6. Confirm the 24 revised menu items appear in this sequence:
   - Hotels / Properties
   - Hotel Settings
   - Buildings / Wings
   - Floors
   - Room Types
   - Bed Types
   - Room View Types
   - Rooms
   - Meal Plans
   - Cancellation / No-show Policies
   - Rate Plans
   - Tax Profiles
   - Room Rate Calendar
   - Room Inventory Calendar
   - Customer Types
   - Guest Types
   - Guest Categories
   - Document Types
   - Corporate Customers
   - Booking Sources
   - Travel Agents / OTA
   - Payment Methods
   - Promo Codes / Discounts
   - Notification Templates
7. Select available items such as Hotels / Properties, Hotel Settings, Buildings / Wings, Floors, Room Types, Bed Types, Room View Types, Rooms, Rate & Inventory items, and Guest & Customer items.
8. Confirm active highlighting follows menu navigation and direct URL visits.
9. Confirm implemented Rate & Inventory and Guest & Customer items navigate to their setup tabs and remaining future items do not navigate to broken pages.
10. Repeat the same smoke test as an Owner user.
11. Resize to desktop, tablet, and mobile widths and confirm text remains readable with no overlap or horizontal scrolling.
12. Confirm the colors match the existing layout: gray sidebar, navy header/accents, gold divider/accent, gray text, teal active/hover state.

## Implementation Notes

- The v1 menu catalog is application-managed Angular configuration.
- Future/unavailable setup items are displayed as disabled entries so they do not navigate to missing forms. Rate & Inventory and Guest & Customer setup items are now available because their forms have been implemented.
- Role access metadata is present for future filtering, but backend authorization remains the security boundary.
- Implementation validation on 2026-05-06 passed the targeted Angular catalog/layout tests and the frontend production build.
- This responsive menu implementation preserves backend authorization boundaries and only exposes routes for setup forms that are implemented; unavailable setup areas remain disabled in the menu.
- Manual browser smoke testing can follow the checklist above for Admin and Owner users when authenticated test accounts are available.

## Rollback

Revert the Angular menu catalog, layout consumption, and related CSS changes. Existing Admin and Owner routes remain compatible because menu visibility is not the backend authorization boundary.
