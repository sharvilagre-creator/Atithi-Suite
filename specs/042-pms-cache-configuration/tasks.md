# Tasks: PMS Cache Configuration

**Input**: Design documents from `specs/042-pms-cache-configuration/`
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/cache-configuration.md](./contracts/cache-configuration.md), [quickstart.md](./quickstart.md)

**Tests**: Required by the Atithi Suite Constitution and this feature spec. Backend unit/integration tests and API health contract tests must be added before implementation work for each story.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after shared cache foundation is complete.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files or depends only on completed foundation.
- **[Story]**: User story label for story-phase tasks only.
- Every task includes exact file paths.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Prepare package references, configuration defaults, and documentation hooks for the cache feature.

- [X] T001 Add `Microsoft.Extensions.Caching.StackExchangeRedis` and memory cache package references in `src/AtithiSuite.Infrastructure/AtithiSuite.Infrastructure.csproj`
- [X] T002 Add global `Cache` defaults from the contract in `src/AtithiSuite.API/appsettings.json`
- [X] T003 [P] Add cache quickstart configuration notes to `specs/042-pms-cache-configuration/quickstart.md`
- [X] T004 [P] Add cache implementation notes to `specs/042-pms-cache-configuration/contracts/cache-configuration.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core cache contracts and provider plumbing that must exist before any user story can use caching.

**CRITICAL**: No user story work can begin until this phase is complete.

- [X] T005 Create `CacheDomain`, `CacheKeyScope`, `CacheGetResult<T>`, and `CacheEntryEnvelope<T>` contracts in `src/AtithiSuite.Application/Caching/CacheContracts.cs`
- [X] T006 Create `IAppCache`, `ICacheInvalidator`, and `ICacheHealthProbe` interfaces in `src/AtithiSuite.Application/Caching/IAppCache.cs`
- [X] T007 Create cache option models `CacheOptions`, `LocalCacheOptions`, `RedisCacheOptions`, and `CacheDomainOptions` in `src/AtithiSuite.Infrastructure/Caching/CacheOptions.cs`
- [X] T008 [P] Create cache key builder implementation in `src/AtithiSuite.Infrastructure/Caching/CacheKeyBuilder.cs`
- [X] T009 [P] Create no-cache provider implementation in `src/AtithiSuite.Infrastructure/Caching/NoOpAppCache.cs`
- [X] T010 Create hybrid memory/distributed cache implementation with JSON envelope serialization in `src/AtithiSuite.Infrastructure/Caching/HybridAppCache.cs`
- [X] T011 Create generation-token invalidation service in `src/AtithiSuite.Infrastructure/Caching/CacheInvalidator.cs`
- [X] T012 Create non-secret cache health probe in `src/AtithiSuite.Infrastructure/Caching/CacheHealthProbe.cs`
- [X] T013 Register cache options, memory cache, optional Redis distributed cache, cache provider, invalidator, and health probe in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`
- [X] T014 [P] Add cache option binding/default tests in `tests/AtithiSuite.Application.Tests/Caching/CacheOptionsTests.cs`
- [X] T015 [P] Add key scope isolation tests in `tests/AtithiSuite.Application.Tests/Caching/CacheKeyBuilderTests.cs`
- [X] T016 [P] Add no-cache provider tests in `tests/AtithiSuite.Application.Tests/Caching/NoOpAppCacheTests.cs`
- [X] T017 Add hybrid cache hit, miss, serialization, null envelope, and fail-open tests in `tests/AtithiSuite.Application.Tests/Caching/HybridAppCacheTests.cs`

**Checkpoint**: Cache foundation compiles, disabled mode works without Redis, and user story work can begin.

---

## Phase 3: User Story 1 - Operations Can Control Caching Globally (Priority: P1)

**Goal**: Operators can enable or disable cache globally by configuration, and cacheable PMS reads still work correctly in either mode.

**Independent Test**: Start the API with cache disabled and enabled; verify supported reads work and health reports effective cache mode without exposing secrets.

### Tests and Contracts for User Story 1

- [X] T018 [P] [US1] Add API health contract tests for disabled, memory, and Redis-configured cache modes in `tests/AtithiSuite.API.Tests/ProductionReadiness/CacheHealthEndpointTests.cs`
- [X] T019 [P] [US1] Add cache-disabled integration tests for localization, hotel settings, and availability read paths in `tests/AtithiSuite.API.Tests/ProductionReadiness/CacheDisabledReadPathTests.cs`
- [X] T020 [P] [US1] Add configuration contract assertions for non-secret cache health messages in `tests/AtithiSuite.API.Tests/ProductionReadiness/CacheConfigurationContractTests.cs`

### Implementation for User Story 1

- [X] T021 [US1] Wire cache health probe into `SystemHealthService` in `src/AtithiSuite.Application/Services/SystemHealthService.cs`
- [X] T022 [US1] Preserve existing `/api/health` response shape while adding `Cache` component behavior in `src/AtithiSuite.API/Controllers/SystemHealthController.cs`
- [X] T023 [US1] Update API composition so cache disabled mode registers `NoOpAppCache` without requiring Redis in `src/AtithiSuite.API/Program.cs`
- [X] T024 [US1] Ensure startup validation never logs cache connection strings in `src/AtithiSuite.API/Program.cs`
- [X] T025 [US1] Add structured cache mode startup log without secrets in `src/AtithiSuite.Infrastructure/DependencyInjection.cs`

**Checkpoint**: User Story 1 is independently testable with global cache off/on and health diagnostics.

---

## Phase 4: User Story 2 - PMS Correctness Is Preserved (Priority: P1)

**Goal**: Cache cannot become authoritative for booking, inventory, payment, folio, check-in, check-out, or room status mutation decisions.

**Independent Test**: Run booking confirmation, cancellation, expiry, payment failure recovery, and room block tests with cache enabled and verify existing concurrency protections still prevent oversell.

### Tests and Contracts for User Story 2

- [X] T026 [P] [US2] Add cache-enabled availability-to-booking handoff test in `tests/AtithiSuite.API.Tests/Availability/AvailabilityCacheBookingHandoffTests.cs`
- [X] T027 [P] [US2] Add cache-enabled booking concurrency regression test in `tests/AtithiSuite.API.Tests/NewReservation/NewReservationCacheConcurrencyTests.cs`
- [X] T028 [P] [US2] Add cache-enabled payment hold expiry regression test in `tests/AtithiSuite.API.Tests/PaymentGateway/BookingPaymentHoldCacheSafetyTests.cs`
- [X] T029 [P] [US2] Add cache safety assertions for room block inventory mutations in `tests/AtithiSuite.API.Tests/Housekeeping/RoomBlockCacheSafetyTests.cs`

### Implementation for User Story 2

- [X] T030 [US2] Add explicit cache-bypass comments and guard helpers for final booking confirmation paths in `src/AtithiSuite.Application/Services/NewReservationService.cs`
- [X] T031 [US2] Add explicit cache-bypass comments and guard helpers for booking lifecycle release paths in `src/AtithiSuite.Application/Services/BookingLifecycleService.cs`
- [X] T032 [US2] Add explicit cache-bypass comments and guard helpers for booking payment mutation paths in `src/AtithiSuite.Application/Services/BookingPaymentService.cs`
- [X] T033 [US2] Add explicit cache-bypass comments and guard helpers for room block and room status mutation paths in `src/AtithiSuite.Application/Services/RoomBlockService.cs`
- [X] T034 [US2] Add a reusable `CacheSafety` helper for documenting non-cacheable PMS decisions in `src/AtithiSuite.Application/Caching/CacheSafety.cs`
- [X] T035 [US2] Ensure availability cache entries are used only before quote/booking confirmation by updating `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`

**Checkpoint**: User Story 2 proves PMS mutations remain authoritative and concurrency-safe with cache enabled.

---

## Phase 5: User Story 3 - Safe Cache Domains Have Tunable Policies (Priority: P2)

**Goal**: Safe cache domains can be enabled, disabled, and tuned independently for localization, master data, hotel settings, room setup, and short-lived availability search.

**Independent Test**: Configure distinct TTLs and domain switches, then verify each cacheable domain uses its policy and domain-level disable bypasses cache.

### Tests and Contracts for User Story 3

- [X] T036 [P] [US3] Add localization cache policy and invalidation tests in `tests/AtithiSuite.Application.Tests/Localization/LocalizationCachePolicyTests.cs`
- [X] T037 [P] [US3] Add amenity and master-data cache policy tests in `tests/AtithiSuite.Application.Tests/Caching/MasterDataCachePolicyTests.cs`
- [X] T038 [P] [US3] Add hotel settings cache policy and invalidation tests in `tests/AtithiSuite.Application.Tests/Caching/HotelSettingsCachePolicyTests.cs`
- [X] T039 [P] [US3] Add room setup lookup cache policy tests in `tests/AtithiSuite.Application.Tests/Caching/RoomSetupCachePolicyTests.cs`
- [X] T040 [P] [US3] Add availability search TTL and domain-disable tests in `tests/AtithiSuite.API.Tests/Availability/AvailabilitySearchCachePolicyTests.cs`

### Implementation for User Story 3

- [X] T041 [US3] Replace `ConcurrentDictionary` localization storage with `IAppCache` while preserving `ILocalizationCacheService` behavior in `src/AtithiSuite.Application/Services/Localization/LocalizationCacheService.cs`
- [X] T042 [US3] Add localization invalidation through `ICacheInvalidator` in `src/AtithiSuite.Application/Services/Localization/LocalizationService.cs`
- [X] T043 [US3] Add cache-aside for active amenity lookup reads in `src/AtithiSuite.Application/Services/AmenityLookupService.cs`
- [X] T044 [US3] Add cache-aside and write invalidation for hotel operational settings in `src/AtithiSuite.Application/Services/HotelOperationalSettingsService.cs`
- [X] T045 [US3] Add cache-aside and write invalidation for hotel booking policy settings in `src/AtithiSuite.Application/Services/HotelBookingPolicySettingsService.cs`
- [X] T046 [US3] Add cache-aside for safe room setup lookup reads and invalidation after writes in `src/AtithiSuite.Application/Services/RoomSetupService.cs`
- [X] T047 [US3] Add cache-aside for source channel lookup reads and invalidation after writes in `src/AtithiSuite.Application/Services/SourceChannelService.cs`
- [X] T048 [US3] Add cache-aside for rate inventory lookup reads with default domain disabled in `src/AtithiSuite.Application/Services/RateInventoryService.cs`
- [X] T049 [US3] Add short-lived display-only availability search caching in `src/AtithiSuite.Application/Services/AvailabilitySearchService.cs`

**Checkpoint**: User Story 3 proves safe cache domains can be tuned independently without cross-domain side effects.

---

## Phase 6: User Story 4 - Cache Failures Degrade Gracefully (Priority: P2)

**Goal**: Cache provider failures do not break supported cacheable reads and are visible through health/logging without leaking secrets.

**Independent Test**: Simulate distributed cache failures and verify fallback reads, degraded health, and structured cache error events.

### Tests and Contracts for User Story 4

- [X] T050 [P] [US4] Add distributed cache failure fallback tests in `tests/AtithiSuite.Application.Tests/Caching/CacheFailureFallbackTests.cs`
- [X] T051 [P] [US4] Add degraded cache health tests with sanitized messages in `tests/AtithiSuite.API.Tests/ProductionReadiness/CacheDegradedHealthTests.cs`
- [X] T052 [P] [US4] Add structured cache event logging tests in `tests/AtithiSuite.Application.Tests/Caching/CacheTelemetryTests.cs`

### Implementation for User Story 4

- [X] T053 [US4] Add fail-open exception handling and event logging for get/set/remove operations in `src/AtithiSuite.Infrastructure/Caching/HybridAppCache.cs`
- [X] T054 [US4] Add sanitized health failure reporting in `src/AtithiSuite.Infrastructure/Caching/CacheHealthProbe.cs`
- [X] T055 [US4] Add cache event constants and logging property names in `src/AtithiSuite.Application/Caching/CacheTelemetry.cs`
- [X] T056 [US4] Add fallback count and cache error metadata to cache health output in `src/AtithiSuite.Application/Services/SystemHealthService.cs`

**Checkpoint**: User Story 4 proves Redis/memory cache failures degrade gracefully and are observable.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Final validation, documentation, security review, and operational readiness.

- [X] T057 [P] Update provider-neutral licensing and Redis/Valkey deployment notes in `specs/042-pms-cache-configuration/quickstart.md`
- [X] T058 [P] Update cache monitoring and rollback notes in `specs/042-pms-cache-configuration/plan.md`
- [X] T059 [P] Review OpenAPI health response expectations and update tests in `tests/AtithiSuite.API.Tests/ProductionReadiness/CacheHealthEndpointTests.cs`
- [X] T060 Run backend test suite for cache feature in `atithi-suite.slnx`
- [X] T061 Run repository search for unsafe cached payment, folio, document, token, and final booking mutation paths in `src/`
- [X] T062 Validate quickstart disabled, memory, and Redis-compatible scenarios in `specs/042-pms-cache-configuration/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup; blocks all user stories.
- **User Story 1 (Phase 3)**: Depends on Foundation.
- **User Story 2 (Phase 4)**: Depends on Foundation and should be validated before enabling availability caching in production.
- **User Story 3 (Phase 5)**: Depends on Foundation; safe read domains can proceed after US1 diagnostics exist.
- **User Story 4 (Phase 6)**: Depends on Foundation; can proceed in parallel with US3 after US1 health shape exists.
- **Polish (Phase 7)**: Depends on selected stories being complete.

### User Story Dependencies

- **US1 Operations Can Control Caching Globally**: MVP story; should ship first.
- **US2 PMS Correctness Is Preserved**: Must complete before turning on availability search caching outside tests.
- **US3 Safe Cache Domains Have Tunable Policies**: Can be delivered incrementally by domain after US1 and Foundation.
- **US4 Cache Failures Degrade Gracefully**: Can run alongside US3 but should be complete before Redis is enabled in production.

### Within Each User Story

- Tests and contract assertions come first and should fail or expose missing behavior before implementation.
- Application contracts precede Infrastructure implementations.
- Infrastructure registration precedes API health wiring.
- Cache consumers must include scope/invalidation tests before enabling their domain by default.

## Parallel Opportunities

- T003 and T004 can run in parallel with package/config setup.
- T008, T009, T014, T015, and T016 can run in parallel after T005-T007 are drafted.
- US1 tests T018-T020 can run in parallel before T021-T025.
- US2 tests T026-T029 can run in parallel because they target different workflows.
- US3 tests T036-T040 can run in parallel by cache domain.
- US4 tests T050-T052 can run in parallel with US3 implementation once Foundation is complete.
- Documentation tasks T057-T059 can run in parallel during polish.

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1 setup.
2. Complete Phase 2 cache foundation.
3. Complete Phase 3 global switch and health diagnostics.
4. Validate no-cache and memory-cache modes without Redis.
5. Stop and decide which domain to implement first.

### Incremental Delivery

1. Foundation + US1: cache can be enabled/disabled safely with health visibility.
2. US2: prove cache cannot affect PMS authoritative decisions.
3. US3: enable safe cache domains one by one, starting with localization and master data.
4. US4: harden provider failure behavior before production Redis/Valkey rollout.
5. Polish: validate quickstart, monitoring, rollback, and full regression suite.

## Summary

- Total tasks: 62
- Setup tasks: 4
- Foundational tasks: 13
- US1 tasks: 8
- US2 tasks: 10
- US3 tasks: 14
- US4 tasks: 7
- Polish tasks: 6
- Suggested MVP scope: Phase 1 + Phase 2 + User Story 1
