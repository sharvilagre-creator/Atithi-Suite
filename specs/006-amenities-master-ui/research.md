# Research: Amenities Master UI

## Decision: Use Angular Material `MatTable` For List Screens

**Rationale**: The user explicitly requested Angular with `MatTable`. Material table, paginator, sort, form fields, dialogs, icons, buttons, checkboxes, toggles, and snackbars provide a consistent operational UI for list/add/edit workflows without inventing new table controls.

**Alternatives considered**:

- Existing plain HTML tables: rejected because the request specifically calls for `MatTable` and the screens need integrated paging/sorting behavior.
- Third-party data-grid package: rejected because it would add more dependency weight than needed for master-data CRUD screens.

## Decision: Keep List State In URL Query Params

**Rationale**: `page`, `size`, `sort`, and `search` in route query params make table state shareable, refresh-safe, and easy to restore after add/edit dialogs close. `MatPaginator` is zero-based, but URLs should use one-based `page` values for readability.

**Alternatives considered**:

- Component-only state: rejected because refreshes and deep links would lose the user's current table view.
- Browser storage: rejected because list state is transient and should be visible in the URL.

## Decision: Use Server-Side List Queries For Tables

**Rationale**: Amenities, hotels, room types, and rooms can grow beyond small demo data. Passing `page`, `size`, `sort`, and `search` to the service keeps table behavior scalable and consistent across all five screens.

**Alternatives considered**:

- Fetch all rows and use client-side `MatTableDataSource`: rejected because it does not scale and can drift from backend filtering rules.
- Hybrid client/server filtering: rejected for v1 because it increases edge cases without clear user value.

## Decision: Shared Amenity Master Service And Typed Models

**Rationale**: The five screens use related contracts and validation rules. A shared service keeps HTTP behavior, query param mapping, and error handling consistent, while typed models prevent components from depending on backend domain/entity shapes.

**Alternatives considered**:

- One service per screen: rejected because it would duplicate query, error, and assignment mapping behavior.
- Ad hoc HTTP calls inside components: rejected because the constitution requires Angular API traffic through services.

## Decision: Add/Edit Forms Open From Lists

**Rationale**: List-first screens match the requested add/edit/list workflow and preserve the current `MatTable` query state. Forms can be dialogs or inline edit panels as implementation detail, provided the user can complete add/edit without losing the current list.

**Alternatives considered**:

- Separate full-page forms only: acceptable later, but less efficient for repeated setup work.
- Inline editing every table cell: rejected for v1 because assignment rows have multiple validation states and need clear save/cancel behavior.

## Decision: Room Amenities Screen Handles Missing Save Capability

**Rationale**: The backend already includes room amenity domain data, but the previously implemented amenity endpoints cover category, amenity, hotel assignment, and room-type assignment only. The UI should include Room Amenities in navigation as requested and block saving with a clear dependency message until the room-level save contract exists.

**Alternatives considered**:

- Omit Room Amenities: rejected because the user explicitly requested it.
- Build a fake local-only save: rejected because it would mislead users and violate backend-owned persistence.
