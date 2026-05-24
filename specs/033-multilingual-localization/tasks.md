# Tasks: Multilingual Localization

**Input**: Design documents from `specs/033-multilingual-localization/`  
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/multilingual-localization-api.md`, `quickstart.md`

**Tests**: Required. The feature changes backend API behavior, SQL schema, Angular UI behavior, documents/reports/notifications, and public/customer API contracts, so backend unit/integration tests, OpenAPI tests, and Angular service/UI/validation/error-handling tests are included.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after the shared foundation is complete.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and does not depend on incomplete same-story work.
- **[Story]**: Maps to user stories in `specs/033-multilingual-localization/spec.md`.
- All task descriptions include exact file paths.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish the localization workspace, documentation context, and test locations.

- [X] T001 Review multilingual design inputs in `specs/033-multilingual-localization/spec.md`, `specs/033-multilingual-localization/plan.md`, and `specs/033-multilingual-localization/research.md`
- [X] T002 Verify active Speckit context points to `specs/033-multilingual-localization/plan.md` in `.github/copilot-instructions.md`
- [X] T003 [P] Create API localization folders in `src/AtithiSuite.API/Resources/` and `src/AtithiSuite.API/Localization/`
- [X] T004 [P] Create application localization folders in `src/AtithiSuite.Application/DTOs/Localization/` and `src/AtithiSuite.Application/Services/Localization/`
- [X] T005 [P] Create infrastructure localization folders in `src/AtithiSuite.Infrastructure/Persistence/Sql/Localization/` and `src/AtithiSuite.Infrastructure/Repositories/Localization/`
- [X] T006 [P] Create Angular localization folders in `frontend/src/assets/i18n/`, `frontend/src/app/features/localization/`, and `frontend/src/app/shared/components/language-selector/`
- [X] T007 [P] Create backend localization test folder in `tests/AtithiSuite.API.Tests/Localization/`
- [X] T008 [P] Create Angular localization test placeholders next to `frontend/src/app/core/services/language.service.ts` and `frontend/src/app/shared/pipes/translate.pipe.ts`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core schema, resource, middleware, DTO, repository, service, and Angular primitives required by every user story.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T009 Define additive localization schema, indexes, constraints, seed data, and invoice language columns in `src/AtithiSuite.Infrastructure/Persistence/Sql/Localization/localization-tables.sql`
- [X] T010 Add SQL deployment checks for languages, translation uniqueness, notification template language uniqueness, and invoice `LanguageCode` in `tests/AtithiSuite.API.Tests/Localization/LocalizationSqlScriptTests.cs`
- [X] T011 [P] Define localization repository contracts and records in `src/AtithiSuite.Core/Interfaces/ILocalizationRepository.cs`
- [X] T012 [P] Define localization DTOs, response envelopes, and translation admin request models in `src/AtithiSuite.Application/DTOs/Localization/LocalizationDtos.cs`
- [X] T013 Implement Dapper localization repository skeleton in `src/AtithiSuite.Infrastructure/Repositories/Localization/LocalizationRepository.cs`
- [X] T014 Register localization repository and application services in `src/AtithiSuite.Infrastructure/DependencyInjection.cs` and `src/AtithiSuite.API/Program.cs`
- [X] T015 Add ASP.NET Core request localization, supported cultures, provider order, and `Content-Language` response behavior in `src/AtithiSuite.API/Program.cs`
- [X] T016 [P] Add backend resource files for shared, validation, booking, payment, and report messages in `src/AtithiSuite.API/Resources/SharedResource.en-IN.resx` and `src/AtithiSuite.API/Resources/SharedResource.mr-IN.resx`
- [X] T017 [P] Add validation resource files in `src/AtithiSuite.API/Resources/ValidationMessages.en-IN.resx` and `src/AtithiSuite.API/Resources/ValidationMessages.mr-IN.resx`
- [X] T018 [P] Add booking, payment, and report resource files in `src/AtithiSuite.API/Resources/BookingMessages.en-IN.resx`, `src/AtithiSuite.API/Resources/PaymentMessages.en-IN.resx`, and `src/AtithiSuite.API/Resources/ReportMessages.en-IN.resx`
- [X] T019 [P] Add Angular baseline translation JSON files in `frontend/src/assets/i18n/en-IN.json` and `frontend/src/assets/i18n/mr-IN.json`
- [X] T020 [P] Add Angular localization primitives in `frontend/src/app/core/services/language.service.ts`, `frontend/src/app/core/services/translation.service.ts`, `frontend/src/app/core/http/language.interceptor.ts`, and `frontend/src/app/shared/pipes/translate.pipe.ts`
- [X] T021 Add language interceptor registration and translation providers in `frontend/src/app/app.config.ts`
- [X] T022 Add OpenAPI language header and localized error response conventions in `src/AtithiSuite.API/Filters/LocalizationOpenApiOperationFilter.cs` and `src/AtithiSuite.API/Program.cs`

**Checkpoint**: Foundation ready. User stories can now proceed in priority order or in parallel where staffed.

---

## Phase 3: User Story 1 - Select Language Across UI and API (Priority: P1)

**Goal**: Users can choose English or Marathi and see localized UI labels, API messages, validation messages, menu labels, status labels, and fallback behavior.

**Independent Test**: Select Marathi in Angular, verify `Accept-Language: mr-IN`, verify API `Content-Language: mr-IN`, verify localized messages and validation errors, and verify missing keys fall back to English.

### Tests and Contracts for User Story 1

- [X] T023 [P] [US1] Add supported language and preference API contract assertions in `tests/AtithiSuite.API.Tests/Localization/LocalizationOpenApiTests.cs`
- [X] T024 [P] [US1] Add language resolution tests for default, header, unsupported culture, neutral `mr`, and profile preference in `tests/AtithiSuite.API.Tests/Localization/LanguageResolutionTests.cs`
- [ ] T025 [P] [US1] Add localized API message and validation error tests in `tests/AtithiSuite.API.Tests/Localization/LocalizedMessageTests.cs`
- [X] T026 [P] [US1] Add user and customer language preference endpoint tests in `tests/AtithiSuite.API.Tests/Localization/LanguagePreferenceEndpointsTests.cs`
- [ ] T027 [P] [US1] Add Angular language service, translation service, interceptor, and fallback tests in `frontend/src/app/core/services/language.service.spec.ts` and `frontend/src/app/core/services/translation.service.spec.ts`
- [ ] T028 [P] [US1] Add Angular translate pipe and language selector UI tests in `frontend/src/app/shared/pipes/translate.pipe.spec.ts` and `frontend/src/app/shared/components/language-selector/language-selector.component.spec.ts`

### Implementation for User Story 1

- [X] T029 [P] [US1] Implement language and preference DTOs in `src/AtithiSuite.Application/DTOs/Localization/LocalizationDtos.cs`
- [X] T030 [US1] Implement language resolution and preference operations in `src/AtithiSuite.Application/Services/Localization/LocalizationService.cs`
- [X] T031 [US1] Implement language preference persistence in `src/AtithiSuite.Infrastructure/Repositories/Localization/LocalizationRepository.cs`
- [X] T032 [US1] Implement supported language and preference endpoints in `src/AtithiSuite.API/Controllers/LocalizationController.cs`
- [ ] T033 [US1] Implement staff language endpoint in `src/AtithiSuite.API/Controllers/UsersController.cs`
- [ ] T034 [US1] Implement customer language endpoint in `src/AtithiSuite.API/Controllers/CustomerProfileController.cs`
- [ ] T035 [US1] Localize validation filter and response envelope messages in `src/AtithiSuite.API/Filters/ValidationFilter.cs`
- [ ] T036 [US1] Add stable message code mapping helpers in `src/AtithiSuite.Application/Services/Localization/LocalizedMessageService.cs`
- [ ] T037 [US1] Implement Angular language selector component in `frontend/src/app/shared/components/language-selector/language-selector.component.ts`
- [ ] T038 [US1] Add language selector to admin, owner, and public layouts in `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts`, `frontend/src/app/shared/layouts/owner-layout/owner-layout.component.ts`, and `frontend/src/app/shared/layouts/public-layout/public-layout.component.ts`
- [ ] T039 [US1] Replace common hardcoded status/button/navigation labels with translation keys in `frontend/src/app/shared/navigation/masters-setup-menu.config.ts` and `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts`

**Checkpoint**: User Story 1 is fully functional and independently testable.

---

## Phase 4: User Story 2 - Localize Master Data and Public Hotel Content (Priority: P1)

**Goal**: Staff can maintain translations for high-value master data and public hotel content, and public/customer APIs return localized display values with English fallback.

**Independent Test**: Add Marathi translations for room type, amenity, meal plan, rate plan, cancellation policy, charge type, menu, and hotel content, then request public room data with `Accept-Language: mr-IN` and verify localized values and fallback metadata.

### Tests and Contracts for User Story 2

- [ ] T040 [P] [US2] Add translation table uniqueness and Unicode data tests in `tests/AtithiSuite.API.Tests/Localization/MasterTranslationSqlTests.cs`
- [ ] T041 [P] [US2] Add repository fallback tests for room types, amenities, meal plans, rate plans, policies, charge types, menus, hotel content, and generic entity translations in `tests/AtithiSuite.API.Tests/Localization/LocalizationRepositoryTests.cs`
- [ ] T042 [P] [US2] Add master translation endpoint tests in `tests/AtithiSuite.API.Tests/Localization/MasterTranslationEndpointsTests.cs`
- [ ] T043 [P] [US2] Add public API localized projection tests in `tests/AtithiSuite.API.Tests/Localization/PublicLocalizedContentTests.cs`
- [ ] T044 [P] [US2] Add Angular translation management service and UI tests in `frontend/src/app/core/services/localization-admin.service.spec.ts` and `frontend/src/app/features/localization/translation-management-page.component.spec.ts`
- [ ] T045 [P] [US2] Add OpenAPI coverage for master translation endpoints in `tests/AtithiSuite.API.Tests/Localization/LocalizationOpenApiTests.cs`

### Implementation for User Story 2

- [ ] T046 [P] [US2] Add master translation DTOs in `src/AtithiSuite.Application/DTOs/Localization/LocalizationDtos.cs`
- [ ] T047 [US2] Add stored procedures or SQL queries for menu, high-value entity, hotel content, and generic entity translations in `src/AtithiSuite.Infrastructure/Persistence/Sql/Localization/localization-tables.sql`
- [ ] T048 [US2] Implement master translation repository methods in `src/AtithiSuite.Infrastructure/Repositories/Localization/LocalizationRepository.cs`
- [ ] T049 [US2] Implement master translation service validation, fallback, and audit hooks in `src/AtithiSuite.Application/Services/Localization/LocalizationService.cs`
- [ ] T050 [US2] Implement menu and generic entity translation endpoints in `src/AtithiSuite.API/Controllers/LocalizationController.cs`
- [ ] T051 [US2] Implement room type translation endpoints in `src/AtithiSuite.API/Controllers/RoomSetupController.cs`
- [ ] T052 [US2] Implement amenity translation endpoints in `src/AtithiSuite.API/Controllers/AmenityMasterController.cs`
- [ ] T053 [US2] Implement rate, meal plan, policy, and charge type translation endpoints in `src/AtithiSuite.API/Controllers/RateInventoryController.cs` and `src/AtithiSuite.API/Controllers/BillingPromotionsController.cs`
- [ ] T054 [US2] Implement hotel content translation endpoints in `src/AtithiSuite.API/Controllers/PropertyHotelsController.cs`
- [ ] T055 [US2] Update public hotel and room projections to use localized hotel content, room types, amenities, meal plans, rate plans, and policies in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [ ] T056 [US2] Update customer/public SQL queries for localized public content in `src/AtithiSuite.Infrastructure/Persistence/Sql/Customer/customer-booking-api.sql`
- [ ] T057 [US2] Add language-aware cache keys and invalidation for master translations in `src/AtithiSuite.Application/Services/Localization/LocalizationCacheService.cs`
- [ ] T058 [US2] Implement Angular localization admin service in `frontend/src/app/core/services/localization-admin.service.ts`
- [ ] T059 [US2] Implement translation management page and route in `frontend/src/app/features/localization/translation-management-page.component.ts` and `frontend/src/app/app.routes.ts`

**Checkpoint**: User Story 2 is fully functional and independently testable.

---

## Phase 5: User Story 3 - Localize Transactions, Documents, Reports, and Notifications (Priority: P1)

**Goal**: Booking, payment, check-in, checkout, folio, housekeeping, maintenance, reports, invoices, receipts, vouchers, and notifications display localized labels/messages while transaction codes remain stable.

**Independent Test**: Create a booking in Marathi, generate receipt/invoice, send notification, and export report; verify localized labels/messages/templates, stored `LanguageCode`, and unchanged internal status/code values.

### Tests and Contracts for User Story 3

- [ ] T060 [P] [US3] Add notification template language selection tests in `tests/AtithiSuite.API.Tests/Localization/LocalizedNotificationTests.cs`
- [ ] T061 [P] [US3] Add invoice and receipt language persistence tests in `tests/AtithiSuite.API.Tests/Localization/LocalizedDocumentTests.cs`
- [ ] T062 [P] [US3] Add report label and status display localization tests in `tests/AtithiSuite.API.Tests/Localization/LocalizedReportTests.cs`
- [ ] T063 [P] [US3] Add transaction status stability tests for booking, payment, checkout, housekeeping, and maintenance in `tests/AtithiSuite.API.Tests/Localization/LocalizedTransactionStatusTests.cs`
- [ ] T064 [P] [US3] Add Angular document/report/notification label tests in `frontend/src/app/features/reports-dashboard/report-workbench-page.component.spec.ts`, `frontend/src/app/features/billing-payments/invoice-view-page.component.spec.ts`, and `frontend/src/app/features/communication/notification-template-page.component.spec.ts`

### Implementation for User Story 3

- [ ] T065 [US3] Tighten notification template language uniqueness and seed fallback template data in `src/AtithiSuite.Infrastructure/Persistence/Sql/Localization/localization-tables.sql`
- [ ] T066 [US3] Implement notification template language lookup and fallback in `src/AtithiSuite.Application/Services/NotificationService.cs`
- [ ] T067 [US3] Implement notification rendering language support in `src/AtithiSuite.Application/Services/NotificationRenderingService.cs`
- [ ] T068 [US3] Persist notification language/template usage in `src/AtithiSuite.Infrastructure/Repositories/NotificationRepository.cs`
- [ ] T069 [US3] Add invoice and receipt `LanguageCode` mapping in `src/AtithiSuite.Application/DTOs/Booking/CheckoutInvoiceDtos.cs` and `src/AtithiSuite.Infrastructure/Repositories/CheckoutRepository.cs`
- [ ] T070 [US3] Localize checkout invoice and receipt label generation in `src/AtithiSuite.Application/Services/CheckoutService.cs`
- [ ] T071 [US3] Localize payment collection messages and receipt labels in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [ ] T072 [US3] Localize booking, cancellation, check-in, folio, housekeeping, and maintenance API messages in `src/AtithiSuite.Application/Services/BookingLifecycleService.cs`, `src/AtithiSuite.Application/Services/CheckInService.cs`, `src/AtithiSuite.Application/Services/GuestFolioService.cs`, `src/AtithiSuite.Application/Services/HousekeepingService.cs`, and `src/AtithiSuite.Application/Services/MaintenanceService.cs`
- [ ] T073 [US3] Implement report label and status translation service in `src/AtithiSuite.Application/Services/Localization/ReportLabelLocalizationService.cs`
- [ ] T074 [US3] Apply localized report labels and exported headers in `src/AtithiSuite.Application/Services/ReportsDashboardService.cs`
- [ ] T075 [US3] Add transaction status translation keys to `frontend/src/assets/i18n/en-IN.json` and `frontend/src/assets/i18n/mr-IN.json`
- [ ] T076 [US3] Apply localized document/report/notification labels in `frontend/src/app/features/reports-dashboard/report-workbench-page.component.ts`, `frontend/src/app/features/check-in/checkout-page.component.ts`, `frontend/src/app/features/billing-payments/invoice-view-page.component.ts`, and `frontend/src/app/features/communication/notification-template-page.component.ts`

**Checkpoint**: User Story 3 is fully functional and independently testable.

---

## Phase 6: User Story 4 - Manage Translation Quality and Missing Translations (Priority: P2)

**Goal**: Administrators can review languages, detect missing translations, update translations, and clear language-aware caches.

**Independent Test**: Remove a Marathi translation, request the resource, verify fallback and missing translation log entry, add the translation, and verify cache invalidation returns the new value.

### Tests and Contracts for User Story 4

- [ ] T077 [P] [US4] Add missing translation log repository and deduplication tests in `tests/AtithiSuite.API.Tests/Localization/MissingTranslationLogTests.cs`
- [ ] T078 [P] [US4] Add cache invalidation tests for menu, master data, notification template, and hotel content translations in `tests/AtithiSuite.API.Tests/Localization/LocalizationCacheTests.cs`
- [ ] T079 [P] [US4] Add missing translation admin endpoint tests in `tests/AtithiSuite.API.Tests/Localization/MissingTranslationEndpointTests.cs`
- [ ] T080 [P] [US4] Add Angular missing translation dashboard tests in `frontend/src/app/features/localization/missing-translation-dashboard.component.spec.ts`

### Implementation for User Story 4

- [ ] T081 [US4] Implement missing translation log insert and query methods in `src/AtithiSuite.Infrastructure/Repositories/Localization/LocalizationRepository.cs`
- [ ] T082 [US4] Implement missing translation deduplication and rate limiting behavior in `src/AtithiSuite.Application/Services/Localization/MissingTranslationService.cs`
- [ ] T083 [US4] Log missing database/resource translations from `src/AtithiSuite.Application/Services/Localization/LocalizationService.cs`
- [ ] T084 [US4] Log missing API resource keys from `src/AtithiSuite.Application/Services/Localization/LocalizedMessageService.cs`
- [ ] T085 [US4] Implement missing translation log endpoint in `src/AtithiSuite.API/Controllers/LocalizationController.cs`
- [ ] T086 [US4] Implement translation cache invalidation endpoint in `src/AtithiSuite.API/Controllers/LocalizationController.cs`
- [ ] T087 [US4] Add localization audit event records for translation writes and cache invalidation in `src/AtithiSuite.Application/Services/Localization/LocalizationService.cs`
- [ ] T088 [US4] Implement missing translation dashboard in `frontend/src/app/features/localization/missing-translation-dashboard.component.ts`
- [ ] T089 [US4] Add missing translation dashboard route and menu entry in `frontend/src/app/app.routes.ts` and `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`

**Checkpoint**: User Story 4 is fully functional and independently testable.

---

## Phase 7: User Story 5 - Prepare SEO and Mobile-Friendly Localization (Priority: P3)

**Goal**: Customer website and mobile-ready APIs expose localized SEO metadata and consistent `Accept-Language` behavior while keeping English slugs valid for MVP.

**Independent Test**: Request public hotel content in English and Marathi and verify localized SEO title/description, stable English slugs, and same fallback behavior for Angular and mobile-shaped API calls.

### Tests and Contracts for User Story 5

- [ ] T090 [P] [US5] Add localized SEO metadata public API tests in `tests/AtithiSuite.API.Tests/Localization/LocalizedSeoTests.cs`
- [ ] T091 [P] [US5] Add mobile-safe localized response contract tests in `tests/AtithiSuite.API.Tests/Localization/MobileLocalizationContractTests.cs`
- [ ] T092 [P] [US5] Add Angular public route and SEO metadata tests in `frontend/src/app/features/hotel-details/hotel-details.component.spec.ts` and `frontend/src/app/features/accommodation/accommodation-page.component.spec.ts`

### Implementation for User Story 5

- [ ] T093 [US5] Add localized SEO fields to public customer DTOs in `src/AtithiSuite.Application/DTOs/Customer/CustomerBookingDtos.cs`
- [ ] T094 [US5] Map hotel and room SEO translation fields in `src/AtithiSuite.Application/Services/CustomerBookingService.cs`
- [ ] T095 [US5] Update public hotel search/detail SQL projections for SEO metadata in `src/AtithiSuite.Infrastructure/Persistence/Sql/Customer/customer-booking-api.sql`
- [ ] T096 [US5] Add language-aware SEO metadata handling in `frontend/src/app/core/services/customer-booking-api.service.ts`
- [ ] T097 [US5] Keep English slug compatibility while applying localized content in `frontend/src/app/features/hotel-details/hotel-details.component.ts`
- [ ] T098 [US5] Document mobile localization header and fallback contract in `specs/033-multilingual-localization/contracts/multilingual-localization-api.md`

**Checkpoint**: User Story 5 is fully functional and independently testable.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Finish documentation, verification, operations, and release readiness across selected stories.

- [ ] T099 [P] Update quickstart validation steps and implementation smoke notes in `specs/033-multilingual-localization/quickstart.md`
- [ ] T100 [P] Update data model notes for final table/procedure/index names in `specs/033-multilingual-localization/data-model.md`
- [ ] T101 [P] Update API contract examples after implementation in `specs/033-multilingual-localization/contracts/multilingual-localization-api.md`
- [ ] T102 [P] Add monitoring and rollback configuration notes in `src/AtithiSuite.API/appsettings.json` and `specs/033-multilingual-localization/quickstart.md`
- [ ] T103 Run `dotnet build atithi-suite.slnx --no-restore` from repository root and record any localization follow-ups in `specs/033-multilingual-localization/quickstart.md`
- [ ] T104 Run `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter Localization` from repository root and record results in `specs/033-multilingual-localization/quickstart.md`
- [ ] T105 Run `npm run build -- --configuration development` from `frontend/` and record results in `specs/033-multilingual-localization/quickstart.md`
- [ ] T106 Run focused Angular localization specs from `frontend/` and record results in `specs/033-multilingual-localization/quickstart.md`
- [ ] T107 Verify SQL deployment state for `dbo.Languages`, translation tables, and `dbo.MissingTranslationLogs` in `src/AtithiSuite.Infrastructure/Persistence/Sql/Localization/localization-tables.sql`
- [ ] T108 Review Marathi layout, PDF/document rendering, financial digit policy, and fallback behavior across screenshots or smoke notes in `specs/033-multilingual-localization/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup and blocks all user stories.
- **US1 Language Selection (Phase 3)**: Depends on Foundation and is the MVP slice.
- **US2 Master Data and Public Content (Phase 4)**: Depends on Foundation; benefits from US1 for UI language selection and header behavior.
- **US3 Transactions/Documents/Reports/Notifications (Phase 5)**: Depends on Foundation; can run after US1 message/resource infrastructure is stable.
- **US4 Translation Quality (Phase 6)**: Depends on Foundation and is most useful after US2/US3 produce missing translation events.
- **US5 SEO/Mobile (Phase 7)**: Depends on Foundation and US2 public content translation fields.
- **Polish (Phase 8)**: Depends on selected user stories being complete.

### User Story Dependencies

- **US1 (P1)**: Can start after Foundation; suggested MVP.
- **US2 (P1)**: Can start after Foundation; public/customer fallback is easiest to validate after US1.
- **US3 (P1)**: Can start after Foundation; depends on localized message/resource conventions from US1.
- **US4 (P2)**: Can start after Foundation but has richer validation after US2 or US3.
- **US5 (P3)**: Can start after Foundation and US2 public content shape is available.

### Within Each User Story

- Tests and OpenAPI coverage first.
- DTOs and repository contracts before services.
- Services before controllers.
- Backend localization/fallback before Angular consumption.
- Cache invalidation and audit logging before admin UI write flows.
- Smoke validation after each story checkpoint.

---

## Parallel Execution Examples

### Setup

- T003, T004, T005, T006, T007, and T008 can run in parallel because they create separate folders/files.

### Foundation

- T011, T012, T016, T017, T018, T019, and T020 can run in parallel after T009 is drafted.
- T013 depends on T011; T014 depends on T013; T015 and T022 both touch `src/AtithiSuite.API/Program.cs` and should be sequenced.

### US1

- T023, T024, T025, T026, T027, and T028 can run in parallel.
- T029 and T037 can run in parallel because backend DTOs and Angular component files are separate.

### US2

- T040, T041, T042, T043, T044, and T045 can run in parallel.
- T051, T052, T053, and T054 can be split by controller ownership after T048/T049 are available.

### US3

- T060, T061, T062, T063, and T064 can run in parallel.
- T066/T067/T068 should be sequenced for notification behavior; T069/T070/T071 can proceed separately from report work T073/T074.

### US4

- T077, T078, T079, and T080 can run in parallel.
- T081/T082/T083/T084 should be sequenced before T085/T086 and the Angular dashboard.

### US5

- T090, T091, and T092 can run in parallel.
- T093/T094/T095 should be sequenced before Angular consumption in T096/T097.

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 Setup.
2. Complete Phase 2 Foundation.
3. Complete Phase 3 US1 Language Selection.
4. Validate English and Marathi switching, `Accept-Language`, `Content-Language`, API message localization, validation localization, and fallback.
5. Demo or pause before wider master/transaction localization.

### Incremental Delivery

1. Deliver US1 so the platform has a working language switch and API culture contract.
2. Deliver US2 so public and master data can be translated and returned in Marathi.
3. Deliver US3 so operational transactions, documents, reports, and notifications become language-aware.
4. Deliver US4 so translation quality, missing translation logging, and cache invalidation are manageable.
5. Deliver US5 so public website SEO and future mobile behavior are ready.
6. Finish Phase 8 verification and production notes.

### Suggested MVP Scope

- US1 is the smallest useful MVP.
- US1 + US2 is the practical booking/customer MVP because room types, amenities, meal plans, rate plans, policies, and hotel content become localized.
- US3 is needed before production Marathi rollout for invoices, receipts, reports, and notifications.

---

## Notes

- Do not store Marathi transaction statuses or codes in business columns.
- Resource files own UI/system messages; translation tables own hotel content and master-data display values.
- Use Unicode SQL types for all translated text.
- Public/customer APIs must include language-aware fallback behavior without leaking internal fields.
- Angular guards and labels are UX only; backend authorization and business rules stay authoritative.
- Commit after each task or logical group.
