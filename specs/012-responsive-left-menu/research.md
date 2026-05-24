# Research: Responsive Left Menu

## Decision: Update the existing feature rather than create a new feature

**Rationale**: The revised menu is a direct replacement for the previously specified Masters / Setup hierarchy in `012-responsive-left-menu`. Updating the active feature keeps planning, tasks, and implementation aligned around one navigation feature.

**Alternatives considered**:

- Create a new spec directory: rejected because it would fork the same menu work into two competing specs.
- Leave previous plan/tasks unchanged: rejected because implementation would continue targeting the obsolete catalog.

## Decision: Implement the revised hierarchy as a shared typed Angular menu catalog

**Rationale**: Admin and Owner layouts share the same 7-group, 24-item Masters / Setup structure with different route prefixes. A shared catalog keeps labels, sequence, IDs, availability, and future access scopes consistent.

**Alternatives considered**:

- Duplicate markup in each layout: rejected because revised labels and future access identities would drift.
- Store menu configuration in the backend now: rejected for v1 because role administration and permission persistence are future-facing, while the current need is navigation.

## Decision: Use the revised user-facing labels exactly

**Rationale**: The user provided explicit revised group and item labels. The plan should treat these as approved copy: "Rate & Inventory", "Guest & Customer", "Source & Channels", "Billing & Promotions", "Communication", and the 24 child labels.

**Alternatives considered**:

- Keep older "Master" suffix labels: rejected because the user intentionally simplified the menu.
- Preserve the obsolete structure: rejected because Hotel Settings consolidates earlier hotel settings entries and several labels were renamed.

## Decision: Preserve the existing color combination and legacy HotelERP visual language

**Rationale**: The user explicitly asked to keep the existing color combination. The current layout already defines the Atithi navy, gray, gold, teal active state, and legacy icon treatment in `frontend/src/styles.css`. The revised menu should continue extending those selectors and variables rather than introducing a new palette.

**Alternatives considered**:

- Modern redesign of the sidebar: rejected because it would change the visual identity and exceed the requested navigation change.
- New feature-specific color tokens: rejected because the existing `hotel-erp-page` variables already provide the required palette.

## Decision: Link available forms and safely handle unavailable forms

**Rationale**: Some revised items map to existing screens, while others are future setup forms. The menu must not send users to broken destinations. Available forms should navigate normally; unavailable forms should be readable but non-navigable until their forms exist.

**Alternatives considered**:

- Hide every unavailable form: acceptable for production, but weaker for validating the complete 24-item revised menu sequence.
- Route unavailable forms to a generic placeholder page: rejected unless product explicitly approves placeholders, because it can look like a broken or unfinished form.

## Decision: Treat menu visibility as UX only until backend role access exists

**Rationale**: The constitution requires backend authorization to be the real security boundary. This feature prepares stable menu identities for future filtering but does not claim that hiding a menu item secures the underlying route or data.

**Alternatives considered**:

- Implement frontend-only role based access now: rejected because it would be security theater without backend enforcement.
- Build full role administration now: rejected because the current feature asks only for future readiness.
