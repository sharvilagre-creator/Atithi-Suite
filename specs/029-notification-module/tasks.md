# Tasks: Notification Module

**Input**: Design documents from `specs/029-notification-module/`
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/notification-module.md`, `quickstart.md`
**Tests**: Required for API contracts, stored-procedure-backed data operations, service validation, dispatcher behavior, Angular routes/services/pages, and responsive queue/log/template UI.
**Organization**: Tasks are grouped by independently testable user story so templates, event queueing, dispatch/logging, operational review, and future-channel preparation can be delivered incrementally.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files or independent tests.
- **[Story]**: User story label, required only in user story phases.
- Every task includes concrete file paths.

---

## Phase 1: Setup (Shared Context)

**Purpose**: Confirm the feature scope and inspect existing notification, communication, booking, payment, and Angular surfaces before editing.

- [X] T001 Confirm active notification scope and acceptance criteria in `specs/029-notification-module/spec.md` and `specs/029-notification-module/plan.md`
- [X] T002 [P] Review notification API contracts and stored procedure names in `specs/029-notification-module/contracts/notification-module.md`
- [X] T003 [P] Review data entities and queue/log state transitions in `specs/029-notification-module/data-model.md`
- [X] T004 [P] Review implementation decisions and operational quickstart in `specs/029-notification-module/research.md` and `specs/029-notification-module/quickstart.md`
- [X] T005 [P] Inspect existing backend notification surfaces in `src/AtithiSuite.Application/Services/NotificationService.cs`, `src/AtithiSuite.Infrastructure/Repositories/NotificationRepository.cs`, and `src/AtithiSuite.API/Controllers/NotificationsController.cs`
- [X] T006 [P] Inspect existing Angular Communication routes, shell, models, services, and navigation in `frontend/src/app/features/communication/communication.routes.ts`, `frontend/src/app/features/communication/communication-shell.component.ts`, `frontend/src/app/core/models/communication.model.ts`, `frontend/src/app/core/services/communication.service.ts`, and `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Establish shared schema, contracts, authorization, repository/service foundations, Angular API models, and test support required by all notification stories.

**CRITICAL**: No user story should be implemented until this phase is complete.

- [X] T007 Create notification table and procedure foundation in `src/AtithiSuite.Infrastructure/Persistence/Sql/Communication/notification-module-stored-procedures.sql`
- [X] T008 [P] Define shared notification entities and constants in `src/AtithiSuite.Core/Entities/CommunicationEntities.cs`
- [X] T009 [P] Define notification repository and provider contracts in `src/AtithiSuite.Core/Interfaces/INotificationRepository.cs` and `src/AtithiSuite.Core/Interfaces/INotificationProvider.cs`
- [X] T010 [P] Define notification DTOs, filter requests, validation constants, and response contracts in `src/AtithiSuite.Application/DTOs/Communication/NotificationDtos.cs`
- [X] T011 Implement shared Dapper stored-procedure execution helpers in `src/AtithiSuite.Infrastructure/Repositories/NotificationRepository.cs`
- [X] T012 Implement shared notification validation and mapping helpers in `src/AtithiSuite.Application/Services/NotificationService.cs`
- [X] T013 Register notification services, providers, dispatcher configuration, and authorization policies in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`, `src/AtithiSuite.API/Program.cs`, and `src/AtithiSuite.API/appsettings.json`
- [X] T014 [P] Add backend test fixtures and fake repository/provider support in `tests/AtithiSuite.API.Tests/TestSupport/InMemoryNotificationRepository.cs`, `tests/AtithiSuite.API.Tests/TestSupport/NotificationTestData.cs`, and `tests/AtithiSuite.API.Tests/TestSupport/AtithiSuiteApiFactory.cs`
- [X] T015 [P] Add Angular notification model and service foundations in `frontend/src/app/core/models/communication.model.ts` and `frontend/src/app/core/services/communication.service.ts`
- [X] T016 Update Communication route shell and admin/owner navigation foundation in `frontend/src/app/features/communication/communication.routes.ts`, `frontend/src/app/features/communication/communication-shell.component.ts`, and `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T017 [P] Add baseline route and service specs in `frontend/src/app/features/communication/communication.routes.spec.ts` and `frontend/src/app/core/services/communication.service.spec.ts`

**Checkpoint**: Shared backend, SQL, Angular routing/navigation, and test support are ready.

---

## Phase 3: User Story 1 - Manage Notification Templates (Priority: P1)

**Goal**: Admin and manager users can create, edit, preview, clone, activate, and inactivate notification templates for hotel-specific and global defaults.

**Independent Test**: Create an Email template for `BOOKING_CONFIRMED`, preview it with `{{GuestName}}`, verify rendered subject/body, and confirm the template page works on mobile and desktop widths.

### Tests and Contracts for User Story 1

- [X] T018 [P] [US1] Add OpenAPI assertions for template list/detail/create/update/delete/preview/test-send endpoints in `tests/AtithiSuite.API.Tests/Communication/NotificationOpenApiTests.cs`
- [X] T019 [P] [US1] Add stored-procedure assertions for template and variable operations in `tests/AtithiSuite.API.Tests/Communication/NotificationRepositoryStoredProcedureTests.cs`
- [X] T020 [P] [US1] Add rendering tests for successful replacement, missing production variables, preview warnings, and Email subject validation in `tests/AtithiSuite.API.Tests/Communication/NotificationRenderingServiceTests.cs`
- [X] T021 [P] [US1] Add Angular template page tests for filters, tabs, validation, preview, clone, activate/inactivate, test-send, loading, error, and responsive layout in `frontend/src/app/features/communication/notification-template-page.component.spec.ts`

### Implementation for User Story 1

- [X] T022 [US1] Implement template compatibility tables, indexes, seed variables, and stored procedures in `src/AtithiSuite.Infrastructure/Persistence/Sql/Communication/notification-module-stored-procedures.sql`
- [X] T023 [US1] Implement template repository methods in `src/AtithiSuite.Infrastructure/Repositories/NotificationRepository.cs`
- [X] T024 [US1] Implement template validation, lookup fallback, clone, soft delete, and preview orchestration in `src/AtithiSuite.Application/Services/NotificationService.cs`
- [X] T025 [US1] Implement placeholder rendering and production missing-variable failure in `src/AtithiSuite.Application/Services/NotificationRenderingService.cs`
- [X] T026 [US1] Expose template endpoints in `src/AtithiSuite.API/Controllers/NotificationsController.cs` and compatible template routes in `src/AtithiSuite.API/Controllers/CommunicationController.cs`
- [X] T027 [US1] Implement Angular template API methods in `frontend/src/app/core/services/communication.service.ts`
- [X] T028 [US1] Build responsive template list, edit, preview, clone, activate/inactivate, and test-send UI in `frontend/src/app/features/communication/notification-template-page.component.ts`
- [X] T029 [US1] Wire template routes and legacy redirects in `frontend/src/app/features/communication/communication.routes.ts` and `frontend/src/app/features/communication/communication-shell.component.ts`
- [X] T030 [US1] Document template validation and preview behavior in `specs/029-notification-module/quickstart.md`

**Checkpoint**: Template management works independently for Email MVP templates and modeled future channels.

---

## Phase 4: User Story 2 - Queue Event-Driven Email Notifications (Priority: P1)

**Goal**: Booking, payment, refund, and invoice flows publish post-commit notification events that resolve recipients, templates, settings, rules, variables, and idempotency before inserting queue rows.

**Independent Test**: Complete a booking confirmation flow, verify the booking transaction commits, then verify exactly one guest Email queue item is inserted with an idempotency key.

### Tests and Contracts for User Story 2

- [X] T031 [P] [US2] Add service tests for post-commit event publishing, disabled settings skip decisions, missing recipient skips, and duplicate idempotency behavior in `tests/AtithiSuite.API.Tests/Communication/NotificationServiceTests.cs`
- [X] T032 [P] [US2] Add stored-procedure assertions for enqueue idempotency, skipped logs, attachments, and related entity fields in `tests/AtithiSuite.API.Tests/Communication/NotificationRepositoryStoredProcedureTests.cs`
- [X] T033 [P] [US2] Add integration coverage for booking/payment/refund/invoice event enqueue paths in `tests/AtithiSuite.API.Tests/NewReservation/BookingNotificationEventTests.cs`

### Implementation for User Story 2

- [X] T034 [US2] Implement queue, attachment, skipped log, rule, and idempotent enqueue procedures in `src/AtithiSuite.Infrastructure/Persistence/Sql/Communication/notification-module-stored-procedures.sql`
- [X] T035 [US2] Implement enqueue, settings, template, rule, and attachment repository methods in `src/AtithiSuite.Infrastructure/Repositories/NotificationRepository.cs`
- [X] T036 [US2] Implement event payload contracts and recipient hint models in `src/AtithiSuite.Application/DTOs/Communication/NotificationDtos.cs`
- [X] T037 [US2] Implement post-commit event orchestration in `src/AtithiSuite.Application/Services/NotificationEventPublisher.cs`
- [X] T038 [US2] Implement queue resolution, idempotency key generation, channel enablement, template rendering, skip logging, and attachment mapping in `src/AtithiSuite.Application/Services/NotificationService.cs`
- [X] T039 [US2] Publish booking confirmation and cancellation events after successful commits in `src/AtithiSuite.Application/Services/BookingPaymentService.cs` and `src/AtithiSuite.Application/Services/CheckInService.cs`
- [X] T040 [US2] Publish payment, refund, and invoice generated events after successful commits in `src/AtithiSuite.Application/Services/BookingPaymentService.cs` and `src/AtithiSuite.Application/Services/CheckoutService.cs`
- [X] T041 [US2] Register event publisher dependencies and environment configuration in `src/AtithiSuite.Infrastructure/DependencyInjection.cs` and `src/AtithiSuite.API/appsettings.json`
- [X] T042 [US2] Document event smoke-test SQL queries in `specs/029-notification-module/quickstart.md`

**Checkpoint**: Core business events create durable, idempotent notification queue work only after commits.

---

## Phase 5: User Story 3 - Dispatch, Retry, and Log Notifications (Priority: P1)

**Goal**: A hosted dispatcher claims pending rows, sends Email through a provider adapter, retries failures, and writes immutable delivery logs.

**Independent Test**: Queue a pending Email, run the dispatch worker against a fake provider, and verify queue status, attempt count, provider fields, timestamps, and log entry.

### Tests and Contracts for User Story 3

- [X] T043 [P] [US3] Add dispatcher tests for claim, send success, retry delay, exhausted failure, cancelled rows, and skipped provider configuration in `tests/AtithiSuite.API.Tests/Communication/NotificationDispatchWorkerTests.cs`
- [X] T044 [P] [US3] Add provider sender tests for Email payload validation and secret-reference-only configuration in `tests/AtithiSuite.API.Tests/Communication/NotificationProviderTests.cs`
- [X] T045 [P] [US3] Add stored-procedure assertions for claim due, mark sent, mark failed, retry, cancel, and log creation procedures in `tests/AtithiSuite.API.Tests/Communication/NotificationRepositoryStoredProcedureTests.cs`

### Implementation for User Story 3

- [X] T046 [US3] Implement claim due, mark sent, mark failed, retry, cancel, and log procedures in `src/AtithiSuite.Infrastructure/Persistence/Sql/Communication/notification-module-stored-procedures.sql`
- [X] T047 [US3] Implement dispatcher queue repository methods in `src/AtithiSuite.Infrastructure/Repositories/NotificationRepository.cs`
- [X] T048 [US3] Implement Email provider adapter and secret-reference handling in `src/AtithiSuite.Infrastructure/Notifications/EmailNotificationSender.cs`
- [X] T049 [US3] Implement hosted dispatcher batch processing, retry policy, processing timeout recovery, and health logging in `src/AtithiSuite.Infrastructure/Notifications/NotificationDispatchWorker.cs`
- [X] T050 [US3] Implement dispatch status mapping and provider result handling in `src/AtithiSuite.Application/Services/NotificationService.cs`
- [X] T051 [US3] Register dispatcher hosted service and notification options in `src/AtithiSuite.Infrastructure/DependencyInjection.cs` and `src/AtithiSuite.API/appsettings.json`
- [X] T052 [US3] Document dispatcher configuration and rollback-disable steps in `specs/029-notification-module/quickstart.md`

**Checkpoint**: Pending Email queue rows can be dispatched, retried, failed, cancelled, and logged.

---

## Phase 6: User Story 4 - Review Queue and Delivery History (Priority: P1)

**Goal**: Authorized staff can filter queue and logs by hotel, event, channel, recipient, status, date, and related entity, then retry, cancel, mark skipped, or resend where allowed.

**Independent Test**: Open queue and logs pages on desktop and mobile, apply filters, view details, retry a failed item, cancel a pending item, and confirm no page-level horizontal overflow.

### Tests and Contracts for User Story 4

- [X] T053 [P] [US4] Add OpenAPI assertions for queue list/detail/retry/cancel/mark-skipped and log list/detail/resend endpoints in `tests/AtithiSuite.API.Tests/Communication/NotificationOpenApiTests.cs`
- [X] T054 [P] [US4] Add service tests for queue/log filter validation, invalid state transitions, retry authorization, cancel authorization, and resend behavior in `tests/AtithiSuite.API.Tests/Communication/NotificationServiceTests.cs`
- [X] T055 [P] [US4] Add Angular queue page tests for tabs, filters, paging, detail, retry, cancel, mark skipped, loading, error, and responsive wrapping in `frontend/src/app/features/communication/notification-queue-page.component.spec.ts`
- [X] T056 [P] [US4] Add Angular logs page tests for filters, paging, detail, resend, long errors, loading, error, and responsive wrapping in `frontend/src/app/features/communication/notification-logs-page.component.spec.ts`

### Implementation for User Story 4

- [X] T057 [US4] Implement queue/log list, detail, retry, cancel, mark skipped, and resend stored procedures in `src/AtithiSuite.Infrastructure/Persistence/Sql/Communication/notification-module-stored-procedures.sql`
- [X] T058 [US4] Implement queue/log repository query and action methods in `src/AtithiSuite.Infrastructure/Repositories/NotificationRepository.cs`
- [X] T059 [US4] Implement queue/log filter validation, action validation, resend orchestration, and DTO mapping in `src/AtithiSuite.Application/Services/NotificationService.cs`
- [X] T060 [US4] Expose queue and log endpoints with authorization policies in `src/AtithiSuite.API/Controllers/NotificationsController.cs`
- [X] T061 [US4] Implement Angular queue/log service methods in `frontend/src/app/core/services/communication.service.ts`
- [X] T062 [US4] Build responsive Queue tabs, filters, table/card layout, detail, retry, cancel, and mark-skipped controls in `frontend/src/app/features/communication/notification-queue-page.component.ts`
- [X] T063 [US4] Build responsive Logs filters, table/card layout, detail, provider/error metadata, and resend controls in `frontend/src/app/features/communication/notification-logs-page.component.ts`
- [X] T064 [US4] Wire Queue and Logs routes and menu entries in `frontend/src/app/features/communication/communication.routes.ts`, `frontend/src/app/features/communication/communication-shell.component.ts`, and `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T065 [US4] Document queue/log smoke-test endpoints and responsive validation in `specs/029-notification-module/quickstart.md`

**Checkpoint**: Queue monitoring and delivery history are usable, auditable, and responsive.

---

## Phase 7: User Story 5 - Prepare SMS, WhatsApp, Push, In-app, and Reminders (Priority: P2)

**Goal**: The module models future channels, provider metadata, notification rules, in-app targets, and scheduled reminders without requiring schema redesign after the Email MVP.

**Independent Test**: Configure SMS and WhatsApp templates/settings as inactive or provider-disabled, publish supported events, and verify skipped decisions are logged without provider calls.

### Tests and Contracts for User Story 5

- [X] T066 [P] [US5] Add OpenAPI assertions for manual-send compatibility and modeled provider/rule endpoints in `tests/AtithiSuite.API.Tests/Communication/NotificationOpenApiTests.cs`
- [X] T067 [P] [US5] Add repository tests for channel/rule/reminder/provider metadata procedures and skipped decisions in `tests/AtithiSuite.API.Tests/Communication/NotificationRepositoryStoredProcedureTests.cs`
- [X] T068 [P] [US5] Add service tests for SMS, WhatsApp, Push, In-app, disabled provider, disabled rule, and reminder scheduling decisions in `tests/AtithiSuite.API.Tests/Communication/NotificationServiceTests.cs`
- [X] T069 [P] [US5] Add Angular route/service coverage for modeled provider settings, reminders, manual send, rules, in-app, and dashboard routes in `frontend/src/app/features/communication/communication.routes.spec.ts` and `frontend/src/app/core/services/communication.service.spec.ts`

### Implementation for User Story 5

- [X] T070 [US5] Implement channel, rule, provider metadata, in-app target, reminder, and manager summary schema/procedures in `src/AtithiSuite.Infrastructure/Persistence/Sql/Communication/notification-module-stored-procedures.sql`
- [X] T071 [US5] Implement rule, provider metadata, in-app, reminder, manual-send, and dashboard repository methods in `src/AtithiSuite.Infrastructure/Repositories/NotificationRepository.cs`
- [X] T072 [US5] Implement future-channel skip decisions, manual-send compatibility, and reminder schedule validation in `src/AtithiSuite.Application/Services/NotificationService.cs`
- [X] T073 [US5] Expose modeled provider, rule, reminder, manual-send, in-app, and dashboard endpoints in `src/AtithiSuite.API/Controllers/NotificationsController.cs`
- [X] T074 [US5] Implement Angular service methods for provider settings, reminders, manual send, rules, in-app notifications, and dashboard summary in `frontend/src/app/core/services/communication.service.ts`
- [X] T075 [US5] Build responsive provider settings page in `frontend/src/app/features/communication/provider-settings-page.component.ts`
- [X] T076 [US5] Build responsive in-app notifications page in `frontend/src/app/features/communication/in-app-notifications-page.component.ts`
- [X] T077 [US5] Build responsive reminders page in `frontend/src/app/features/communication/notification-reminders-page.component.ts`
- [X] T078 [US5] Build responsive manual send page in `frontend/src/app/features/communication/manual-send-page.component.ts`
- [X] T079 [US5] Build responsive notification rules page in `frontend/src/app/features/communication/notification-rules-page.component.ts`
- [X] T080 [US5] Build responsive notification dashboard page in `frontend/src/app/features/communication/notification-dashboard-page.component.ts`
- [X] T081 [US5] Wire future-channel routes and menu entries in `frontend/src/app/features/communication/communication.routes.ts`, `frontend/src/app/features/communication/communication-shell.component.ts`, and `frontend/src/app/shared/navigation/masters-setup-menu.config.ts`
- [X] T082 [US5] Document deferred provider rollout, Push/mobile registration, SignalR, reports, and channel smoke tests in `specs/029-notification-module/quickstart.md`

**Checkpoint**: Future channels, rules, reminders, in-app, and dashboard surfaces are modeled and safely skip until real providers are enabled.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Validate stored-procedure usage, API contracts, responsive UI, privacy, operational readiness, and release/rollback notes across all stories.

- [X] T083 [P] Add privacy and secret-reference tests for notification payloads, logs, provider settings, and guest-safe content in `tests/AtithiSuite.API.Tests/Communication/NotificationPrivacyTests.cs`
- [X] T084 [P] Add Communication route smoke tests for all notification pages in `frontend/src/app/features/communication/communication.routes.spec.ts`
- [X] T085 Review indexes, idempotency, queue-age performance, retry transitions, and SQL warnings in `src/AtithiSuite.Infrastructure/Persistence/Sql/Communication/notification-module-stored-procedures.sql`
- [ ] T086 Execute final notification SQL script and record object checks in `specs/029-notification-module/quickstart.md`
- [X] T087 Run backend build from `atithi-suite.slnx`
- [X] T088 Run focused notification backend tests from `tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj`
- [X] T089 Run Angular build and focused Communication specs from `frontend/package.json`
- [X] T090 Update rollout notes, monitoring signals, rollback steps, and deferred work in `specs/029-notification-module/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup and blocks all user stories.
- **US1 Templates**: Depends on Foundation; should land first because queueing and manual sends require template lookup/rendering.
- **US2 Event Queueing**: Depends on Foundation and US1 rendering/lookup.
- **US3 Dispatch/Retry/Logs**: Depends on Foundation and US2 queue rows.
- **US4 Queue/Logs Review**: Depends on Foundation, US2 queue data, and US3 status/log semantics.
- **US5 Future Channels and Reminders**: Depends on Foundation and should reuse US1-US4 channel, rule, queue, and log semantics.
- **Polish**: Depends on all desired stories.

### User Story Dependencies

- **US1 (P1)**: Can start after Foundation.
- **US2 (P1)**: Starts after US1 template lookup and rendering are available.
- **US3 (P1)**: Starts after US2 enqueue semantics are stable.
- **US4 (P1)**: Starts after queue/log repository contracts from US2 and US3 are stable.
- **US5 (P2)**: Can start after Foundation, but is safest after US1-US4 contracts stabilize.

### Within Each User Story

- Write tests and OpenAPI/stored-procedure assertions first.
- Implement SQL stored procedures before repository methods.
- Implement repository methods before application service orchestration.
- Implement service validation before controller endpoints.
- Implement Angular service calls before page components.
- Complete the independent test before marking a story done.

---

## Parallel Opportunities

- Setup tasks T002-T006 can run in parallel.
- Foundational tasks T008-T010, T014-T015, and T017 can run in parallel.
- Story test tasks marked `[P]` can run in parallel within each story.
- Angular page specs can be written in parallel with backend OpenAPI and stored-procedure tests.
- Provider/future-channel Angular pages in US5 can be split by component after service contracts are stable.

## Parallel Execution Examples

### US1 Templates

```text
Task A: T018 NotificationOpenApiTests.cs
Task B: T019 NotificationRepositoryStoredProcedureTests.cs
Task C: T020 NotificationRenderingServiceTests.cs
Task D: T021 notification-template-page.component.spec.ts
```

### US2 Event Queueing

```text
Task A: T031 NotificationServiceTests.cs
Task B: T032 NotificationRepositoryStoredProcedureTests.cs
Task C: T033 BookingNotificationEventTests.cs
```

### US4 Queue and Logs

```text
Task A: T053 NotificationOpenApiTests.cs
Task B: T055 notification-queue-page.component.spec.ts
Task C: T056 notification-logs-page.component.spec.ts
```

### US5 Future Channels

```text
Task A: T066 NotificationOpenApiTests.cs
Task B: T067 NotificationRepositoryStoredProcedureTests.cs
Task C: T069 communication.routes.spec.ts and communication.service.spec.ts
```

---

## Implementation Strategy

### MVP First

1. Complete Setup and Foundational phases.
2. Complete US1 Templates.
3. Complete US2 Event Queueing.
4. Complete US3 Dispatch/Retry/Logs.
5. Complete US4 Queue/Logs Review.
6. Validate build, tests, quickstart, and responsive Communication UI.

### Incremental Delivery

1. Template management demo.
2. Booking/payment/refund/invoice queueing demo.
3. Dispatcher retry/log demo.
4. Queue and logs operational UI demo.
5. Future-channel/reminder/rules/dashboard modeling demo.

### Suggested MVP Scope

US1 through US4 form the MVP promised by the plan: functional templates, post-commit Email queueing, dispatcher retry/logging, and operational Queue/Logs pages. US5 prepares SMS, WhatsApp, Push, In-app, reminders, rules, provider settings, manual send, and dashboard without enabling real non-Email providers.

---

## Format Validation

All tasks use the required markdown checkbox format with sequential task IDs. User-story tasks include `[US#]`; setup, foundation, and polish tasks omit story labels. Parallelizable tasks use `[P]` only where they touch distinct files or independent test files.

## Notes

- Notification data operations must use SQL Server stored procedures through Dapper `CommandType.StoredProcedure`.
- Provider secrets must remain secret references only.
- Angular UI must stay responsive and aligned with the existing Communication feature.
- Business modules must publish notifications only after successful commits.
- Queue and log rows must remain auditable for sent, failed, skipped, and cancelled outcomes.
