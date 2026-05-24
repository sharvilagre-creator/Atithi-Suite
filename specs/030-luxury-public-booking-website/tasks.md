# Tasks: Luxury Public Hotel Booking Website

**Input**: Design documents from `specs/030-luxury-public-booking-website/`
**Prerequisites**: `plan.md`, `spec.md`, `data-model.md`, `contracts/public-booking-ui.md`, `quickstart.md`
**Tests**: Angular service, route, UI, validation, empty-state, responsive behavior, and production build checks are required where applicable. No backend or OpenAPI tasks are required because this slice explicitly has no backend integration.
**Organization**: Tasks are grouped by independently testable user story so home, room discovery, checkout, gallery/contact, and maintainability can be delivered incrementally.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files or independent tests.
- **[Story]**: User story label, required only in user story phases.
- Every task includes concrete file paths.

---

## Phase 1: Setup (Shared Context)

**Purpose**: Confirm scope, inspect current Angular public flow, and preserve admin/owner surfaces.

- [X] T001 Confirm luxury public booking requirements in `specs/030-luxury-public-booking-website/spec.md` and `specs/030-luxury-public-booking-website/plan.md`
- [X] T002 [P] Review UI route contract in `specs/030-luxury-public-booking-website/contracts/public-booking-ui.md`
- [X] T003 [P] Review existing public routes and lazy loading in `frontend/src/app/app.routes.ts`
- [X] T004 [P] Inspect current public layout, header, footer, and shared card components in `frontend/src/app/shared/layouts/public-layout/public-layout.component.ts`, `frontend/src/app/shared/components/header/header.component.ts`, `frontend/src/app/shared/components/footer/footer.component.ts`, and `frontend/src/app/shared/components/room-card/room-card.component.ts`
- [X] T005 [P] Inspect current customer booking draft and price summary helpers in `frontend/src/app/core/services/booking-draft.service.ts`, `frontend/src/app/shared/components/booking-summary/booking-summary.component.ts`, and `frontend/src/app/shared/components/price-breakdown/price-breakdown.component.ts`
- [X] T006 [P] Verify styling setup and public-site global constraints in `frontend/src/styles.css` and `frontend/angular.json`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Establish typed static data, public route shell, reusable components, and style foundation used by all stories.

**CRITICAL**: No user story should be implemented until this phase is complete.

- [X] T007 Define public hotel booking interfaces in `frontend/src/app/core/models/customer-hotel.model.ts`
- [X] T008 Implement static hotel, room, gallery, review, add-on, and booking data in `frontend/src/app/core/services/luxury-hotel.service.ts`
- [X] T009 Update public route tree for `/booking-search`, `/accommodation`, `/accommodation/:roomId`, `/gallery`, and `/contact` in `frontend/src/app/app.routes.ts`
- [X] T010 Update public layout shell to use the customer hotel theme wrapper in `frontend/src/app/shared/layouts/public-layout/public-layout.component.ts`
- [X] T011 Update global public-site typography, scroll behavior, and box sizing in `frontend/src/styles.css`
- [X] T012 [P] Build transparent luxury header and mobile nav in `frontend/src/app/shared/components/header/header.component.ts`
- [X] T013 [P] Build luxury footer with booking/contact links in `frontend/src/app/shared/components/footer/footer.component.ts`
- [X] T014 [P] Build location selector in `frontend/src/app/shared/components/location-selector/location-selector.component.ts`
- [X] T015 [P] Build booking search form component in `frontend/src/app/shared/components/booking-search/booking-search.component.ts`
- [X] T016 [P] Build hero, welcome, dining, gallery, testimonial, and contact form shared components in `frontend/src/app/shared/components/hero-banner/hero-banner.component.ts`, `frontend/src/app/shared/components/welcome-section/welcome-section.component.ts`, `frontend/src/app/shared/components/dining-section/dining-section.component.ts`, `frontend/src/app/shared/components/gallery-grid/gallery-grid.component.ts`, `frontend/src/app/shared/components/testimonial-card/testimonial-card.component.ts`, and `frontend/src/app/shared/components/contact-form/contact-form.component.ts`
- [X] T017 [P] Update room card, booking summary, and price breakdown shared components in `frontend/src/app/shared/components/room-card/room-card.component.ts`, `frontend/src/app/shared/components/booking-summary/booking-summary.component.ts`, and `frontend/src/app/shared/components/price-breakdown/price-breakdown.component.ts`
- [X] T018 [P] Add Angular unit tests for static service pricing/search behavior in `frontend/src/app/core/services/luxury-hotel.service.spec.ts`
- [X] T019 [P] Add Angular unit tests for shared booking search, contact form, gallery grid, and room card validation/actions in `frontend/src/app/shared/components/booking-search/booking-search.component.spec.ts`, `frontend/src/app/shared/components/contact-form/contact-form.component.spec.ts`, `frontend/src/app/shared/components/gallery-grid/gallery-grid.component.spec.ts`, and `frontend/src/app/shared/components/room-card/room-card.component.spec.ts`

**Checkpoint**: Shared public data, routes, components, and style foundation are ready.

---

## Phase 3: User Story 1 - Premium Home Page (Priority: P1)

**Goal**: Customers land on a premium beach-hotel home page with hero, navigation, booking CTA, welcome content, rooms, dining, events, gallery preview, testimonials, CSR/blog placeholders, and footer.

**Independent Test**: Open `/` on desktop and mobile, verify required sections, use mobile nav, and navigate through Book Online.

### Tests for User Story 1

- [X] T020 [P] [US1] Add home page rendering and CTA navigation tests in `frontend/src/app/features/home/home.component.spec.ts`
- [X] T021 [P] [US1] Add header mobile menu and nav link tests in `frontend/src/app/shared/components/header/header.component.spec.ts`
- [X] T022 [P] [US1] Add hero and welcome component input rendering tests in `frontend/src/app/shared/components/hero-banner/hero-banner.component.spec.ts` and `frontend/src/app/shared/components/welcome-section/welcome-section.component.spec.ts`

### Implementation for User Story 1

- [X] T023 [US1] Rebuild home page composition and data loading in `frontend/src/app/features/home/home.component.ts`
- [X] T024 [US1] Implement full-screen dark image hero with centered brand, location selector, Book Online CTA, and scroll indicator in `frontend/src/app/shared/components/hero-banner/hero-banner.component.ts`
- [X] T025 [US1] Implement large WELCOME section and hotel introduction in `frontend/src/app/shared/components/welcome-section/welcome-section.component.ts`
- [X] T026 [US1] Render featured rooms with actions in `frontend/src/app/features/home/home.component.ts` and `frontend/src/app/shared/components/room-card/room-card.component.ts`
- [X] T027 [US1] Render dining, banquet, gym, wedding, promotions, gallery preview, testimonials, CSR, and blog sections in `frontend/src/app/features/home/home.component.ts`
- [X] T028 [US1] Ensure header and footer visual treatment matches luxury public theme in `frontend/src/app/shared/components/header/header.component.ts` and `frontend/src/app/shared/components/footer/footer.component.ts`

**Checkpoint**: Home page works independently and can drive customers to booking search.

---

## Phase 4: User Story 2 - Room Search and Accommodation Review (Priority: P1)

**Goal**: Customers can search availability, browse room categories, open room details, inspect calendar/policies/price, and start booking.

**Independent Test**: Search from `/booking-search`, open `/accommodation/:roomId`, and verify Book Now creates a draft.

### Tests for User Story 2

- [X] T029 [P] [US2] Add booking search page tests for valid search, empty state, and query param hydration in `frontend/src/app/features/booking-search/booking-search-page.component.spec.ts`
- [X] T030 [P] [US2] Add accommodation list tests for room card rendering and actions in `frontend/src/app/features/accommodation/accommodation-page.component.spec.ts`
- [X] T031 [P] [US2] Add room details tests for gallery selection, calendar rendering, price summary, and Book Now in `frontend/src/app/features/room-details/room-details.component.spec.ts`

### Implementation for User Story 2

- [X] T032 [US2] Implement booking search page query handling, loading skeletons, results, and empty state in `frontend/src/app/features/booking-search/booking-search-page.component.ts`
- [X] T033 [US2] Implement accommodation listing page with hero and all room categories in `frontend/src/app/features/accommodation/accommodation-page.component.ts`
- [X] T034 [US2] Implement room details page with gallery, description, amenities, policies, availability calendar UI, sticky price summary, and Book Now in `frontend/src/app/features/room-details/room-details.component.ts`
- [X] T035 [US2] Implement room search and room lookup methods in `frontend/src/app/core/services/luxury-hotel.service.ts`
- [X] T036 [US2] Wire View Details and Book Now actions to Angular Router and `BookingDraftService` in `frontend/src/app/features/booking-search/booking-search-page.component.ts`, `frontend/src/app/features/accommodation/accommodation-page.component.ts`, and `frontend/src/app/features/room-details/room-details.component.ts`

**Checkpoint**: Customers can independently discover and select a room.

---

## Phase 5: User Story 3 - Checkout and Confirmation (Priority: P1)

**Goal**: Customers can complete a static checkout with guest form validation, add-ons, promo code, payment method, price breakdown, confirmation, and invoice action.

**Independent Test**: Select a room, complete `/bookings/new`, and verify `/bookings/confirmation/:bookingId` details.

### Tests for User Story 3

- [X] T037 [P] [US3] Add checkout tests for missing draft empty state, required validators, add-on toggles, promo code, and submit success in `frontend/src/app/features/booking/booking.component.spec.ts`
- [X] T038 [P] [US3] Add price breakdown and booking summary tests in `frontend/src/app/shared/components/price-breakdown/price-breakdown.component.spec.ts` and `frontend/src/app/shared/components/booking-summary/booking-summary.component.spec.ts`
- [X] T039 [P] [US3] Add confirmation tests for known booking, unknown booking, and Download Invoice action in `frontend/src/app/features/booking/booking-confirmation.component.spec.ts`

### Implementation for User Story 3

- [X] T040 [US3] Rebuild checkout page around reactive guest details, add-ons, promo, payment, validation, and submit flow in `frontend/src/app/features/booking/booking.component.ts`
- [X] T041 [US3] Implement static booking creation and price calculation in `frontend/src/app/core/services/luxury-hotel.service.ts`
- [X] T042 [US3] Update selected stay summary and price breakdown display in `frontend/src/app/shared/components/booking-summary/booking-summary.component.ts` and `frontend/src/app/shared/components/price-breakdown/price-breakdown.component.ts`
- [X] T043 [US3] Implement confirmation page with success message, booking ID, hotel/room/date/guest/total details, and invoice print action in `frontend/src/app/features/booking/booking-confirmation.component.ts`
- [X] T044 [US3] Ensure checkout and confirmation routes remain public and lazy-loaded in `frontend/src/app/app.routes.ts`

**Checkpoint**: Static booking flow is complete from room selection to confirmation.

---

## Phase 6: User Story 4 - Gallery and Contact (Priority: P2)

**Goal**: Customers can browse categorized hotel imagery with lightbox preview and submit a validated contact enquiry.

**Independent Test**: Filter `/gallery`, open/close lightbox, and submit invalid/valid `/contact` form.

### Tests for User Story 4

- [X] T045 [P] [US4] Add gallery page and gallery grid tests for category filters, empty state, and lightbox close in `frontend/src/app/features/gallery/gallery-page.component.spec.ts` and `frontend/src/app/shared/components/gallery-grid/gallery-grid.component.spec.ts`
- [X] T046 [P] [US4] Add contact page and contact form validation/success tests in `frontend/src/app/features/contact/contact-page.component.spec.ts` and `frontend/src/app/shared/components/contact-form/contact-form.component.spec.ts`

### Implementation for User Story 4

- [X] T047 [US4] Implement gallery page hero, loading skeletons, masonry grid, category filters, and lightbox in `frontend/src/app/features/gallery/gallery-page.component.ts` and `frontend/src/app/shared/components/gallery-grid/gallery-grid.component.ts`
- [X] T048 [US4] Implement contact page hotel details, map placeholder, and contact form composition in `frontend/src/app/features/contact/contact-page.component.ts`
- [X] T049 [US4] Implement reactive contact form validation and success state in `frontend/src/app/shared/components/contact-form/contact-form.component.ts`
- [X] T050 [US4] Populate gallery and hotel contact static data in `frontend/src/app/core/services/luxury-hotel.service.ts`

**Checkpoint**: Gallery and contact pages work independently without backend calls.

---

## Phase 7: User Story 5 - Maintainable Responsive Angular Structure (Priority: P2)

**Goal**: Developers can maintain the public site through typed models, services, route contracts, tests, skeletons, empty states, and responsive styling.

**Independent Test**: Run Angular tests/build and manually verify desktop, tablet, and mobile routes from quickstart.

### Tests for User Story 5

- [X] T051 [P] [US5] Add route configuration tests for public route redirects and lazy route presence in `frontend/src/app/app.routes.spec.ts`
- [X] T052 [P] [US5] Add responsive smoke tests or component layout assertions for key public pages in `frontend/src/app/features/home/home.component.spec.ts`, `frontend/src/app/features/booking-search/booking-search-page.component.spec.ts`, and `frontend/src/app/features/room-details/room-details.component.spec.ts`

### Implementation for User Story 5

- [X] T053 [US5] Confirm all public data is typed through `frontend/src/app/core/models/customer-hotel.model.ts` and served by `frontend/src/app/core/services/luxury-hotel.service.ts`
- [X] T054 [US5] Add or verify loading skeletons and empty states in `frontend/src/app/features/home/home.component.ts`, `frontend/src/app/features/booking-search/booking-search-page.component.ts`, `frontend/src/app/features/gallery/gallery-page.component.ts`, and `frontend/src/app/features/booking/booking-confirmation.component.ts`
- [X] T055 [US5] Verify responsive mobile stacking and hamburger behavior across public components in `frontend/src/app/shared/components/header/header.component.ts`, `frontend/src/app/shared/components/booking-search/booking-search.component.ts`, and `frontend/src/app/shared/components/room-card/room-card.component.ts`
- [X] T056 [US5] Document route behavior and manual validation steps in `specs/030-luxury-public-booking-website/quickstart.md` and `specs/030-luxury-public-booking-website/contracts/public-booking-ui.md`

**Checkpoint**: Public site is maintainable, testable, and demo-ready across viewports.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Final quality checks, accessibility, build validation, and demo readiness.

- [X] T057 [P] Review public images, alt text, buttons, labels, and form accessibility in `frontend/src/app/features/home/home.component.ts`, `frontend/src/app/features/room-details/room-details.component.ts`, `frontend/src/app/features/gallery/gallery-page.component.ts`, and `frontend/src/app/features/contact/contact-page.component.ts`
- [X] T058 [P] Verify no secrets, backend URLs, or real payment data are introduced in `frontend/src/app/core/services/luxury-hotel.service.ts`
- [X] T059 [P] Run Angular unit tests for public site specs from `frontend/`
- [X] T060 Run `npm run build` from `frontend/` and record any unrelated existing warnings in `specs/030-luxury-public-booking-website/quickstart.md`
- [X] T061 Manually validate the quickstart demo path in `specs/030-luxury-public-booking-website/quickstart.md`
- [X] T062 [P] Review text fitting and no-overlap behavior on 1440px, 768px, and 390px widths for `/`, `/booking-search`, `/accommodation`, `/accommodation/deluxe-room`, `/gallery`, and `/contact`
- [X] T063 [P] Update screenshots or review notes for the public demo in `specs/030-luxury-public-booking-website/quickstart.md` if visual validation reveals changes

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks all user stories.
- **User Stories (Phase 3+)**: Depend on Foundational completion.
- **Polish (Phase 8)**: Depends on desired user stories being complete.

### User Story Dependencies

- **US1 Premium Home Page (P1)**: Can start after Foundation.
- **US2 Room Search and Accommodation Review (P1)**: Can start after Foundation; can run alongside US1 except shared room card changes must be coordinated.
- **US3 Checkout and Confirmation (P1)**: Depends on room selection/draft behavior from US2.
- **US4 Gallery and Contact (P2)**: Can start after Foundation and run parallel with US2/US3.
- **US5 Maintainable Responsive Angular Structure (P2)**: Starts after Foundation and continues through all stories.

### Parallel Opportunities

- Setup inspection tasks T002-T006 can run in parallel.
- Foundation component tasks T012-T019 can run in parallel after models/service contracts are agreed.
- US1 tests T020-T022 can run in parallel.
- US2 tests T029-T031 can run in parallel.
- US3 tests T037-T039 can run in parallel.
- US4 tests T045-T046 can run in parallel.
- Polish checks T057-T059 and T062-T063 can run in parallel.

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2.
2. Complete US1 for a premium landing page.
3. Complete US2 for room discovery and draft selection.
4. Complete US3 for checkout and confirmation.
5. Validate quickstart end-to-end before adding lower-priority pages.

### Incremental Delivery

1. Home page and shared brand components.
2. Search, accommodation listing, and details.
3. Checkout and confirmation.
4. Gallery and contact.
5. Responsive polish, tests, and build validation.

---

## Notes

- All tasks use static/dummy data only.
- Future backend integration must add OpenAPI contracts and backend-owned booking/pricing rules before replacing static booking confirmation.
- Preserve owner/admin routes and unrelated modules while editing public-site files.
