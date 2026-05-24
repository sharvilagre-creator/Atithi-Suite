# Feature Specification: Luxury Public Hotel Booking Website

**Feature Branch**: `030-luxury-public-booking-website`
**Created**: 2026-05-16
**Status**: Draft
**Input**: Build a responsive customer-facing Angular hotel booking website visually inspired by Sun-n-Sand Hotel, using dummy/static data and no backend integration.

## User Scenarios & Testing

### Scenario 1 - Experience Premium Hotel Home Page (Priority: P1)

A customer can open the public site and immediately understand the beachfront luxury hotel brand through a full-screen hero, transparent sticky header, location selector, orange booking CTA, welcome section, accommodation teasers, dining, events, gallery preview, testimonials, and footer.

**Why this priority**: The home page is the primary conversion surface and establishes the premium hotel look and feel.

**Independent Test**: Open `/` on desktop and mobile, verify the hero fills the viewport, navigation is usable, the Book Online CTA works, and all required sections are visible without layout overlap.

**Acceptance Criteria**

1. Given the home page loads, when viewed on desktop, then a dark full-screen hero with hotel branding, location selector, transparent header, and Book Online CTA is visible.
2. Given the user scrolls, when the welcome section enters view, then large uppercase WELCOME and hotel introduction content are displayed.
3. Given the user selects mobile width, when opening navigation, then the hamburger menu exposes all public navigation links.
4. Given the user clicks Book Online, then the app navigates to the booking search page.

### Scenario 2 - Search Rooms and Review Accommodation (Priority: P1)

A customer can search availability using destination, dates, guests, rooms, and promo code, then browse room category listings and room detail pages with images, capacity, amenities, policies, calendar UI, and price summary.

**Why this priority**: Room discovery and selection are the core booking path before checkout.

**Independent Test**: Search Mumbai dates from `/booking-search`, verify rooms appear, open a room detail page, and confirm Book Now carries the selected room into checkout.

**Acceptance Criteria**

1. Given valid search criteria, when the customer searches, then matching dummy rooms appear with image, title, description, size, capacity, amenities, price, View Details, and Book Now.
2. Given unsupported destination or capacity mismatch, when search runs, then an empty state is displayed.
3. Given a room detail page loads, then image gallery, description, amenities, policies, calendar UI, price summary, and Book Now are visible.
4. Given Book Now is selected, then selected room and stay details are stored in booking draft state.

### Scenario 3 - Complete Booking and View Confirmation (Priority: P1)

A customer can review the selected room, fill a reactive guest details form, choose add-ons, apply a promo code, view a price breakdown, select a payment method, confirm, and view a booking confirmation.

**Why this priority**: The booking flow must feel complete even without backend integration.

**Independent Test**: Select a room, submit checkout with valid guest data, add one add-on, apply `SUNSET10`, and confirm that the confirmation page shows booking ID, hotel, room, dates, guest details, and invoice button.

**Acceptance Criteria**

1. Given no room is selected, when checkout opens, then an empty state prompts the customer to choose a room first.
2. Given invalid guest form fields, when Confirm Booking is clicked, then validation messages are displayed.
3. Given valid guest details and payment method, when Confirm Booking succeeds, then a dummy booking ID is generated.
4. Given the confirmation page opens, then success message, booking reference, room details, dates, guest details, total, and Download Invoice button are displayed.

### Scenario 4 - Browse Gallery and Contact Hotel (Priority: P2)

A customer can browse a masonry gallery by category with lightbox preview and can submit a contact/enquiry form with validation.

**Why this priority**: Gallery and contact pages support trust, events, dining, and direct enquiry conversion.

**Independent Test**: Open `/gallery`, filter categories and open a lightbox; open `/contact`, submit invalid then valid enquiry data and verify validation/success states.

**Acceptance Criteria**

1. Given the gallery page loads, then categories Rooms, Dining, Banquets, Gym, Wedding, and Exterior can filter masonry images.
2. Given a gallery item is clicked, then a lightbox-style preview opens and can be closed.
3. Given invalid contact form fields, when submitted, then validation messages appear.
4. Given valid contact form data, when submitted, then a success state appears without backend calls.

### Scenario 5 - Maintain Scalable Angular Structure (Priority: P2)

Developers can maintain the public site using typed models, static services, standalone components, Angular Router, reactive forms, loading skeletons, empty states, and responsive styling.

**Why this priority**: The UI must be easy to connect to backend APIs later without replacing the public flow.

**Independent Test**: Run Angular build and focused component/service tests; verify routes load and no public page depends on backend API calls.

**Acceptance Criteria**

1. Given the app builds, then public routes compile under strict Angular templates.
2. Given static data changes, then components receive typed `Hotel`, `Room`, `Booking`, `Guest`, `GalleryImage`, `Amenity`, and `Review` data from services.
3. Given public pages load, then loading skeletons and empty states are present where data is asynchronous.
4. Given desktop, tablet, and mobile widths, then forms stack cleanly, images remain responsive, and text does not overlap containers.

## Edge Cases

- Unsupported destinations should show an empty state rather than throwing.
- Check-out date must be after check-in date.
- Checkout must handle missing booking draft.
- Promo codes should be case-insensitive and harmless when invalid.
- Gallery with zero images should show an empty state.
- Confirmation page should handle unknown booking IDs.
- Mobile navigation must not hide Book Online access.
- Static data must not include real secrets, payment credentials, or backend URLs.

## Requirements

### Functional Requirements

- **FR-001**: Public home page MUST include full-screen hero, transparent sticky header, centered branding, required nav items, Book Online CTA, Mumbai/Shirdi selector, hero text, and scroll indicator.
- **FR-002**: Home page MUST include WELCOME typography, hotel intro content, featured rooms, dining, wedding/banquet, gallery preview, testimonials, CSR/blog placeholders, and footer.
- **FR-003**: Booking search page MUST include destination, check-in, check-out, guests, rooms, promo code, and Search Availability button.
- **FR-004**: Accommodation page MUST list Deluxe Room, Premier Room, Ocean View Suite, and Presidential Suite with required room metadata and actions.
- **FR-005**: Room details page MUST include gallery, description, amenities, policies, availability calendar UI, price summary, and Book Now.
- **FR-006**: Checkout page MUST include selected room summary, reactive guest details form, stay dates, add-ons, price breakdown, payment method UI, validation, and confirmation action.
- **FR-007**: Confirmation page MUST include success message, booking ID/reference, hotel name, room details, dates, guest details, and Download Invoice button.
- **FR-008**: Gallery page MUST include masonry gallery, required categories, and lightbox preview UI.
- **FR-009**: Contact page MUST include hotel address, phone, email, map placeholder, and reactive contact form with validation.
- **FR-010**: The implementation MUST use Angular standalone components, Angular Router, TypeScript models, services, and responsive styling.
- **FR-011**: The public booking website MUST use dummy/static hotel data and MUST NOT require backend integration.

### Operational Requirements

- **OR-001**: Angular production build must pass.
- **OR-002**: The app must be runnable through `npm run start` or `ng serve`.
- **OR-003**: Public routes must be safe to demo without backend services.

### Key Entities

- **Hotel**: Brand, location, contact, hero, description, and amenity information.
- **Room**: Room category, images, price, size, capacity, amenities, policies, and availability hints.
- **Booking**: Confirmation record built from room, stay dates, guest, add-ons, payment method, and price totals.
- **Guest**: Guest details captured at checkout.
- **GalleryImage**: Categorized media item used in gallery and preview sections.
- **Amenity**: Hotel or room amenity metadata.
- **Review**: Testimonial content and rating.

## Success Criteria

- **SC-001**: A customer can complete the static flow from home to search to room details to checkout to confirmation in under two minutes.
- **SC-002**: Public pages are usable at desktop, tablet, and mobile widths without page-level horizontal overflow.
- **SC-003**: Angular production build passes without public-site compile errors.
- **SC-004**: All public booking data is served from typed dummy services and models.

## Assumptions

- Visual inspiration is allowed, but text, assets, and implementation remain original.
- Unsplash images are acceptable placeholders for the demo.
- Authentication, real payments, and backend booking confirmation are out of scope for this slice.
