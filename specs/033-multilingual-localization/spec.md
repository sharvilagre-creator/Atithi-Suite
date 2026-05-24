# Feature Specification: Multilingual Localization

**Feature Branch**: `033-multilingual-localization`  
**Created**: 2026-05-18  
**Status**: Draft  
**Input**: Hybrid localization for English and Marathi. Static UI labels and backend system messages use resource files; hotel content and master-data names use database translation tables. Default and fallback language is English India.

## User Scenarios & Testing

### User Story 1 - Select Language Across UI and API (Priority: P1)

Admin, staff, managers, and customers can choose English or Marathi and see UI labels, API messages, validation messages, menus, and status labels in the selected language without changing transaction data.

**Why this priority**: Language selection is the foundation for every localized screen and API response.

**Independent Test**: Select Marathi in the Angular admin portal and customer website, then verify the browser sends `Accept-Language: mr-IN`, the API returns `Content-Language: mr-IN`, menus and labels render in Marathi, and missing translations fall back to English.

**Acceptance Criteria**

1. Given no language preference exists, when a user opens the app, then `en-IN` is used.
2. Given a user selects Marathi, when API requests are sent, then `Accept-Language: mr-IN` is included.
3. Given a backend message or validation error is returned, when Marathi resources exist, then the response contains Marathi `message` text plus stable `messageCode`.
4. Given a translation key is missing, when the screen or API response is built, then English fallback is shown and the app does not break.

### User Story 2 - Localize Master Data and Public Hotel Content (Priority: P1)

Hotel staff can maintain translations for public and business-facing names/descriptions such as room types, amenities, meal plans, rate plans, cancellation policies, charge types, menus, and hotel website content.

**Why this priority**: Booking, public search, quotes, invoices, and reports need localized business data, not only translated labels.

**Independent Test**: Add Marathi translations for a room type, amenity, meal plan, rate plan, and hotel description, then request public hotel room data with `Accept-Language: mr-IN` and verify localized display values are returned with English fallback for missing fields.

**Acceptance Criteria**

1. Given a translated room type exists, when public room APIs are requested in Marathi, then `roomTypeName` and `description` are Marathi.
2. Given no Marathi translation exists for an amenity, when the amenity is returned, then the English value is returned with fallback metadata where exposed.
3. Given a staff user edits translations, when the translation is saved, then unique entity/language constraints prevent duplicate translations.
4. Given internal codes or status values exist, when data is stored, then codes remain stable and only display labels are translated.

### User Story 3 - Localize Transactions, Documents, Reports, and Notifications (Priority: P1)

Booking, payment, check-in, checkout, folio, housekeeping, maintenance, reports, invoices, receipts, booking vouchers, and notifications display localized labels and messages while preserving original business snapshots and internal status values.

**Why this priority**: Guest-facing and operational workflows must be usable in Marathi without corrupting transactional records.

**Independent Test**: Create a booking in Marathi, generate a receipt/invoice, send a notification, and export a booking report. Verify labels/messages/templates are localized, amounts and booking statuses remain internally stable, and the chosen document language is stored.

**Acceptance Criteria**

1. Given a Marathi customer preference, when a booking confirmation notification is queued, then the Marathi template is selected when available.
2. Given an invoice is generated, when the language is chosen, then the invoice stores `LanguageCode` and uses localized labels.
3. Given a report is exported in Marathi, when status values are displayed, then labels are Marathi while stored status codes remain English/internal.
4. Given financial amounts are displayed, when Marathi is selected, then formatting follows the configured culture/digit policy.

### User Story 4 - Manage Translation Quality and Missing Translations (Priority: P2)

Administrators can review supported languages, find missing Marathi translations, update translations, and clear cached localized values.

**Why this priority**: Translation quality needs operational tooling before production rollout.

**Independent Test**: Remove a Marathi translation, request the affected resource, verify fallback to English and a missing translation log entry, then add the translation and confirm cache invalidation.

**Acceptance Criteria**

1. Given a missing dynamic translation is requested, when fallback is used, then a missing translation log entry can be reviewed.
2. Given a translation is updated, when the same resource is requested again, then stale cached values are not returned.
3. Given a language is inactive, when language options are requested, then inactive languages are not selectable.

### User Story 5 - Prepare SEO and Mobile-Friendly Localization (Priority: P3)

The customer website and future mobile app use the same language-aware API contracts, with public routes able to evolve toward `/en/...` and `/mr/...` SEO paths without API redesign.

**Why this priority**: Public website localization needs route and metadata planning, but localized content can ship before localized slugs.

**Independent Test**: Request public hotel content in English and Marathi and verify SEO title/description fields are language-specific while stable English slugs continue to work.

**Acceptance Criteria**

1. Given public hotel content has Marathi SEO metadata, when the website requests Marathi content, then Marathi SEO title and description are returned.
2. Given mobile APIs request `mr-IN`, when display values are returned, then they match the same fallback behavior as Angular.
3. Given localized slugs are not yet implemented, when Marathi pages render, then English slugs remain valid.

## Edge Cases

- Unsupported culture codes fall back to `en-IN`.
- Neutral or partial language headers such as `mr` are normalized to `mr-IN` when supported.
- Missing frontend JSON keys, backend `.resx` entries, and database translations never break screens.
- Statuses such as `Confirmed`, `Cancelled`, `Paid`, `Dirty`, and `Clean` are not stored in Marathi.
- Guest names, company names, GST/PAN numbers, booking numbers, invoice numbers, room numbers, transaction references, and audit fields are not translated.
- Marathi labels can be longer than English; Angular screens and PDF layouts must avoid fixed-width text clipping.
- Notification template lookup falls back from recipient preference to hotel default to `en-IN`.
- Legal tax names such as GST, CGST, SGST, and IGST may remain English when required.
- Invoice and report amount digit style is configurable because some hotels prefer English digits for financial clarity.

## Requirements

### Functional Requirements

- **FR-001**: System MUST support `en-IN` and `mr-IN`, with `en-IN` as default and fallback language.
- **FR-002**: System MUST resolve language using this priority: user/customer profile preference, explicit UI selection, language cookie/local storage, `Accept-Language`, hotel default language, then system default `en-IN`.
- **FR-003**: Angular admin portal MUST use runtime translation files for static UI labels, validation messages, buttons, menus, filters, grid headers, and status labels.
- **FR-004**: Angular API calls MUST send `Accept-Language` and support a language selector in admin, customer website, and future mobile settings/profile flows.
- **FR-005**: ASP.NET Core API MUST use request localization and resource-based localization for success messages, error messages, and validation messages.
- **FR-006**: API responses with human-readable messages MUST include stable message/error codes plus localized display messages.
- **FR-007**: Database MUST store supported languages and user/customer language preferences.
- **FR-008**: System MUST use entity-specific translation tables for high-value/public data: menus, room types, amenities, meal plans, rate plans, cancellation/no-show policies, charge types, and hotel public content.
- **FR-009**: System MUST use a generic `EntityTranslations` table only for lower-priority lookup masters such as customer types, guest types, document types, payment methods, booking sources, maintenance issue types, housekeeping task types, bed types, room view types, buildings, and floors.
- **FR-010**: Public/customer APIs MUST return localized room type, amenity, meal plan, rate plan, policy, hotel content, and SEO display values based on requested language.
- **FR-011**: Transaction tables MUST keep internal status/code values stable and MUST NOT store translated statuses as business values.
- **FR-012**: Reports, dashboards, invoice, receipt, voucher, folio statement, registration card, and document generation MUST localize labels while preserving stored business snapshots.
- **FR-013**: Invoice and receipt records generated in a selected language MUST store `LanguageCode`.
- **FR-014**: Notification templates MUST be language-aware and selected by `TemplateCode + Channel + LanguageCode + HotelId`, with fallback to hotel default and `en-IN`.
- **FR-015**: System MUST support missing translation logging for resource type, key, language, and module.
- **FR-016**: Localized master data and menu translations MUST use cache keys that include language and scope.
- **FR-017**: Translation updates MUST invalidate relevant cached localized values.
- **FR-018**: Translation storage MUST use Unicode-capable SQL types.
- **FR-019**: Customer website SEO metadata MUST support localized title/description, while MVP slugs may stay English.
- **FR-020**: If APIs change, OpenAPI contracts MUST be updated with schemas, authorization, language headers, fallback behavior, and error responses.
- **FR-021**: If the feature changes booking, pricing, cancellation, payment, inventory, or availability behavior, the authoritative rule MUST be implemented in the backend.

### Operational Requirements

- **OR-001**: Feature MUST define additive SQL migration impact for localization tables, indexes, constraints, and seed data.
- **OR-002**: Feature MUST define audit log events for translation management changes affecting public content, menus, notifications, documents, and master data.
- **OR-003**: Feature MUST define monitoring for missing translation volume, fallback rate, cache invalidations, notification template misses, and localized document rendering failures.
- **OR-004**: Feature MUST define rollback that disables Marathi selection while keeping English behavior and existing transaction data intact.
- **OR-005**: Backend and Angular tests MUST cover English, Marathi, fallback, unsupported language, and missing translation cases.

### Key Entities

- **Language**: Supported culture with English/native names, active/default flags, and display order.
- **UserLanguagePreference**: Staff/admin preferred language.
- **CustomerLanguagePreference**: Customer account preferred language.
- **MenuTranslation**: Localized admin/customer menu label.
- **RoomTypeTranslation**: Localized room category name, description, and SEO metadata.
- **AmenityTranslation**: Localized amenity name and description.
- **MealPlanTranslation**: Localized meal plan name and description.
- **RatePlanTranslation**: Localized rate plan name, description, and terms.
- **CancellationPolicyTranslation**: Localized cancellation/no-show policy name, description, and terms.
- **ChargeTypeTranslation**: Localized extra charge type display name.
- **HotelContentTranslation**: Localized public hotel content, policy text, and SEO metadata.
- **EntityTranslation**: Generic translation row for lower-priority lookup fields.
- **MissingTranslationLog**: Operational record of missing resource/database translations.
- **LocalizedNotificationTemplate**: Existing notification template scoped by hotel, code, channel, and language.
- **LocalizedDocument**: Invoice/receipt/voucher output with stored generation language.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Users can switch between English and Marathi in admin and customer UI without page reload failures or untranslated critical navigation.
- **SC-002**: Public room search, quote, booking, payment, cancellation, invoice, and notification flows show Marathi labels/messages when `mr-IN` is requested.
- **SC-003**: Missing Marathi translations fall back to English in 100% of tested API/UI/document cases.
- **SC-004**: Internal status/code fields remain unchanged after localized bookings, payments, cancellations, check-ins, checkouts, housekeeping tasks, and reports.
- **SC-005**: Translation tables enforce one translation per entity/language and support adding future languages without schema redesign.
- **SC-006**: Backend, Angular, and OpenAPI verification cover supported languages, fallback, headers, and localized master data.

## Assumptions

- Existing admin, customer website, and API modules remain in the current modular monolith.
- SQL Server remains the system database; schema changes are additive.
- The current notification module already has `LanguageCode` and will be tightened to the required unique key.
- The public website can start with English slugs for Marathi pages.
- Marathi copy will be supplied by the business or translator; implementation seed data only covers baseline labels/examples.
- Mobile app is future-facing and consumes the same language-aware API behavior.
