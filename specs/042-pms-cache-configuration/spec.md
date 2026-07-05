# Feature Specification: PMS Cache Configuration

**Feature Branch**: `042-pms-cache-configuration`  
**Created**: 2026-06-28  
**Status**: Draft  
**Input**: User description: "Make global configuration so cache can be enabled or disabled, implementing Redis plus a small in-memory L1 cache for Atithi Suite PMS."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Operations Can Control Caching Globally (Priority: P1)

Platform operators can enable or disable application caching through environment-specific configuration without code changes or redeploying a custom build.

**Why this priority**: PMS correctness and production support require a fast kill switch if cached data causes stale reads, dependency instability, or troubleshooting uncertainty.

**Independent Test**: Start the API with caching disabled and verify supported PMS reads still work from the source of truth, then enable caching and verify the same reads continue to return correct data.

**Acceptance Criteria**:

1. **Given** cache is globally disabled, **When** a user searches availability, loads hotel settings, or views localized labels, **Then** the API bypasses cache and reads from the authoritative backend data source.
2. **Given** cache is globally enabled, **When** repeated safe read requests are made, **Then** the API may serve cacheable data faster while returning the same business result as the authoritative source.
3. **Given** cache configuration changes between environments, **When** the API starts, **Then** it reports effective cache mode without exposing secrets.

---

### User Story 2 - PMS Correctness Is Preserved (Priority: P1)

Booking, payment, folio, check-in, check-out, and inventory mutation flows never rely on stale cached data for final decisions.

**Why this priority**: Availability, pricing, payments, and room state are high-trust PMS behaviors; caching must improve speed without creating overbooking or billing risk.

**Independent Test**: Execute booking confirmation, cancellation, expiry, payment failure recovery, and room block scenarios while cache is enabled and verify final writes re-check authoritative data and preserve existing concurrency guarantees.

**Acceptance Criteria**:

1. **Given** cached availability exists, **When** a booking is confirmed, **Then** the backend re-validates availability through the authoritative transactional path before committing the booking.
2. **Given** booking, payment, folio, or check-in data changed, **When** users request affected screens, **Then** stale cache is not allowed to override the committed business state.
3. **Given** concurrent booking attempts target the same dates, **When** cache is enabled, **Then** existing overbooking protections still prevent oversell.

---

### User Story 3 - Safe Cache Domains Have Tunable Policies (Priority: P2)

Operators and developers can configure safe cache domains such as localization, master data, hotel settings, room setup lookups, and short-lived availability search independently.

**Why this priority**: Different PMS data has different freshness requirements; one global TTL would be either unsafe or ineffective.

**Independent Test**: Configure distinct TTLs for localization, hotel settings, master data, and availability search, then verify each domain applies its configured behavior and can be disabled independently if required.

**Acceptance Criteria**:

1. **Given** cache is enabled for localization, **When** localized labels are read repeatedly, **Then** the system uses the configured localization cache policy.
2. **Given** availability search caching is enabled, **When** public or staff availability searches repeat, **Then** the cache is short-lived and never used for final booking confirmation.
3. **Given** a cache domain is disabled, **When** that domain is requested, **Then** the system bypasses caching for that domain only while other enabled domains continue to operate.

---

### User Story 4 - Cache Failures Degrade Gracefully (Priority: P2)

When the distributed cache is unavailable or unhealthy, the PMS continues to serve supported workflows from the source of truth and exposes operational signals.

**Why this priority**: A cache dependency should not become a single point of failure for hotel operations.

**Independent Test**: Simulate distributed cache connection failure and verify cacheable reads fall back to authoritative data, health checks report degraded status, and errors are logged with correlation IDs.

**Acceptance Criteria**:

1. **Given** the distributed cache is unavailable, **When** users perform supported cacheable read workflows, **Then** the API falls back to authoritative data instead of failing only because cache is down.
2. **Given** cache operations fail repeatedly, **When** operators inspect health and logs, **Then** cache degradation is visible without leaking connection secrets.
3. **Given** the cache becomes healthy again, **When** cacheable reads continue, **Then** normal cache behavior resumes without manual data repair.

## Edge Cases

- Global cache is enabled but no distributed cache connection is configured.
- Distributed cache is reachable at startup but fails during request processing.
- Cache keys must not leak data across hotels, tenants, languages, users, or environments.
- Admin changes to hotel settings, master data, rates, room setup, localization, or inventory-affecting values must invalidate or bypass affected cache entries.
- Cache payload schema changes between releases must not cause unsafe deserialization or stale business results.
- Short-lived availability cache may be stale for display, but booking confirmation must remain transactional and authoritative.
- Multiple API instances must share distributed cache state where the cached data affects cross-instance behavior.
- Local development should work without requiring Redis or Valkey.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST provide global configuration to enable or disable caching for the PMS API without code changes.
- **FR-002**: System MUST support per-domain cache enablement and TTL configuration for at least localization, master data/lookups, hotel settings, room setup, and availability search.
- **FR-003**: System MUST preserve SQL Server and existing transactional stored procedure paths as the source of truth for booking confirmation, inventory mutation, payments, folios, check-in, check-out, and room status changes.
- **FR-004**: System MUST support a distributed cache provider for multi-instance production deployments and a no-cache mode for local, test, or emergency operation.
- **FR-005**: System SHOULD support a small in-process cache layer for very hot, safe read-only values when enabled by configuration.
- **FR-006**: System MUST construct cache keys with environment, hotel or tenant scope where applicable, language or user scope where applicable, cache domain, and a version namespace.
- **FR-007**: System MUST avoid caching sensitive secrets, payment credentials, raw tokens, personally sensitive document data, and any payload that authorization rules cannot safely scope.
- **FR-008**: System MUST invalidate or bypass relevant cache entries after writes to hotel settings, room setup, amenities, source channels, rate/inventory configuration, localization, and room block/inventory-affecting data.
- **FR-009**: System MUST treat cache read/write failures as non-fatal for supported cacheable reads and fall back to authoritative data.
- **FR-010**: System MUST expose cache health, effective provider mode, and non-secret operational diagnostics.
- **FR-011**: System MUST emit structured logs or metrics for cache hit, miss, set, remove, bypass, and error events.
- **FR-012**: System MUST include tests proving cache-enabled and cache-disabled behavior returns correct PMS results.
- **FR-013**: System MUST include tests proving final booking and inventory mutation workflows do not rely on cached availability.
- **FR-014**: If temporary room holds are moved to distributed cache in this feature, system MUST preserve hold expiry semantics and must still re-check authoritative availability before booking confirmation.

### Operational Requirements *(include for production-facing features)*

- **OR-001**: Feature MUST document local, test, staging, and production cache configuration including safe defaults.
- **OR-002**: Feature MUST include health check and monitoring expectations for cache availability, latency, hit/miss rate, and fallback count.
- **OR-003**: Feature MUST define rollback behavior for disabling cache globally and for disabling individual cache domains.
- **OR-004**: Feature MUST document provider licensing posture and allow Redis-compatible alternatives where deployment policy prefers them.

### Key Entities *(include if feature involves data)*

- **CacheConfiguration**: Effective global and per-domain cache settings, provider mode, key prefix, TTL values, and local-cache options.
- **CacheDomainPolicy**: Domain-specific cache behavior for localization, master data, hotel settings, room setup, availability search, and optional room holds.
- **CacheKeyScope**: Normalized scope components used to prevent cross-environment, cross-hotel, cross-language, or cross-user data leakage.
- **CacheEntryMetadata**: Non-secret metadata used for observability, versioning, TTL decisions, and invalidation.
- **CacheInvalidationEvent**: Application event or service call that removes affected cache entries after authoritative writes.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Operators can disable all cache usage with one configuration change and all supported cacheable PMS reads still complete successfully.
- **SC-002**: Supported safe read workflows produce identical business results with cache enabled and disabled in integration tests.
- **SC-003**: Booking confirmation and inventory mutation tests continue to prevent oversell under concurrent requests with cache enabled.
- **SC-004**: Cache health and fallback behavior are visible in logs or health diagnostics without exposing secrets.
- **SC-005**: Cache keys and invalidation tests prove hotel-scoped and language-scoped data cannot be returned to the wrong scope.
- **SC-006**: Local development and CI can run without a distributed cache service by using no-cache or in-memory-safe configuration.

## Assumptions

- Atithi Suite remains a modular monolith with ASP.NET Core API, Angular frontend, SQL Server, Dapper repositories, and stored procedure-based critical writes.
- Redis-compatible distributed caching is preferred for production, with Valkey acceptable where licensing policy favors a BSD-compatible Redis alternative.
- The first delivery focuses on cache infrastructure, safe read-only domains, and short-lived availability display caching; broader token/session/cache migrations can be phased after the base abstraction is stable.
- Cache settings are environment-driven and do not require UI administration in the first implementation.
