# Implementation Plan: PMS Cache Configuration

**Branch**: `037-payment-gateway-module` | **Date**: 2026-06-28 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `specs/042-pms-cache-configuration/spec.md`

## Summary

Add a globally configurable PMS cache layer that can be disabled completely, enabled per safe cache domain, and backed by Redis-compatible distributed cache with an optional in-process L1. SQL Server and existing transactional stored procedure paths remain authoritative for booking, payment, folio, check-in/check-out, and inventory mutations. Cache is introduced with fail-open read behavior, scoped/versioned keys, explicit invalidation, health diagnostics, and tests proving cache-enabled behavior matches cache-disabled business results.

## Technical Context

**Language/Version**: C# on .NET 10 for backend; Angular frontend is unaffected except any later admin diagnostics UI.  
**Primary Dependencies**: ASP.NET Core Web API, Dapper, Microsoft.Data.SqlClient, `Microsoft.Extensions.Caching.Memory`, `Microsoft.Extensions.Caching.StackExchangeRedis`, System.Text.Json, Serilog.  
**Storage**: SQL Server remains source of truth; Redis-compatible distributed cache is optional runtime infrastructure; in-memory L1 is process-local only.  
**Testing**: `dotnet test` for Application/API tests; targeted integration tests under `tests/AtithiSuite.API.Tests`; Angular tests only if UI diagnostics are added.  
**Target Platform**: ASP.NET Core API deployed as modular monolith; local/dev/CI must run with cache disabled or memory-only.  
**Project Type**: Web service/backend platform feature with configuration and health contract changes.  
**Performance Goals**: Reduce repeated DB reads for safe lookup/localization/hotel settings flows; availability search cache TTL 15-30 seconds; cache lookup failure must not block supported reads.  
**Constraints**: Fail open for cache read/write errors; never use cache for final booking/payment/inventory decisions; keys must be environment and hotel scoped; no secrets or payment/document payloads in cache.  
**Scale/Scope**: Initial scope covers cache infrastructure, localization/master-data/hotel-settings/room-setup lookups, short-lived availability display caching, health diagnostics, and optional walk-in room hold design.

## Constitution Check

*GATE: Passed before Phase 0 research. Re-checked after Phase 1 design: Passed.*

- Technology: Uses ASP.NET Core/.NET 10 and Angular remains API consumer only.
- Architecture: Adds Application abstractions and Infrastructure implementations; API remains composition root; no domain entities exposed.
- API-first: Existing `/api/health` contract is documented for cache component behavior. No user-facing API shape changes are required for cached reads.
- System shape: Keeps modular monolith. No microservice or cache-owned data store is introduced.
- Business rules: Booking, pricing, cancellation, payment, inventory, and availability authority stays backend/SQL transactional path.
- Booking integrity: Availability cache is display-only; final booking still revalidates through existing SQL/stored procedure concurrency protections.
- Identity/security: Cache keys include authorization-relevant scope or skip caching; secrets and sensitive payment/document data are excluded.
- Auditability: Cache invalidation follows authoritative writes; inventory/payment/audit responsibilities are unchanged.
- Quality: Requires cache-on/cache-off tests, fallback tests, key scope tests, health contract tests, and existing booking concurrency tests with cache enabled.
- Operations: Environment configuration, health checks, structured logs/metrics, and rollback via global/domain disable flags are planned.

## Project Structure

### Documentation (this feature)

```text
specs/042-pms-cache-configuration/
|-- spec.md
|-- plan.md
|-- research.md
|-- data-model.md
|-- quickstart.md
`-- contracts/
    `-- cache-configuration.md
```

### Source Code (repository root)

```text
src/
|-- AtithiSuite.Application/
|   |-- Caching/
|   |   |-- IAppCache.cs
|   |   |-- ICacheKeyBuilder.cs
|   |   |-- ICacheInvalidator.cs
|   |   `-- CacheDomain.cs
|   `-- Services/
|       |-- Localization/
|       |-- AvailabilitySearchService.cs
|       |-- HotelOperationalSettingsService.cs
|       |-- HotelBookingPolicySettingsService.cs
|       |-- AmenityLookupService.cs
|       |-- SourceChannelService.cs
|       |-- RateInventoryService.cs
|       `-- RoomSetupService.cs
|-- AtithiSuite.Infrastructure/
|   |-- Caching/
|   |   |-- CacheOptions.cs
|   |   |-- CacheDomainOptions.cs
|   |   |-- HybridAppCache.cs
|   |   |-- NoOpAppCache.cs
|   |   |-- CacheKeyBuilder.cs
|   |   |-- CacheInvalidator.cs
|   |   `-- CacheHealthProbe.cs
|   `-- DependencyInjection.cs
`-- AtithiSuite.API/
    |-- Program.cs
    |-- appsettings.json
    `-- Controllers/SystemHealthController.cs

tests/
|-- AtithiSuite.Application.Tests/
|   |-- Caching/
|   `-- Localization/
`-- AtithiSuite.API.Tests/
    |-- Availability/
    |-- ProductionReadiness/
    |-- RoomSetup/
    `-- TestSupport/
```

**Structure Decision**: Add cache abstractions to Application because services should depend on policy-oriented cache contracts, not Redis or memory cache. Add provider registration and implementation to Infrastructure. API only wires configuration and exposes health through the existing health service. Cache consumers start at the application service layer rather than repositories so authorization and hotel scope are known before a value is cached.

## Design Decisions

1. **Global switch with safe defaults**
   - Default `Cache:Enabled=false`, `Cache:Provider=None`.
   - Local/CI run without Redis.
   - Production can enable `Provider=Redis` and opt into domains gradually.

2. **Provider modes**
   - `None`: registers `NoOpAppCache`; always misses and does not store.
   - `Memory`: uses `IMemoryCache` only; suitable for local/single-instance safe reads.
   - `Redis`: uses Redis-compatible `IDistributedCache` as L2 and optional `IMemoryCache` as L1.

3. **Cache-aside only**
   - Services call `GetOrCreateAsync`.
   - On miss, query repository/SQL and set cache.
   - On write, commit SQL first, then invalidate relevant cache scopes.
   - No write-through or cache-owned business state for critical workflows.

4. **Versioned scoped keys**
   - Key shape: `{prefix}:{environment}:{schemaVersion}:{domain}:{scopeHash}:{generation}:{valueHash}`.
   - Scope includes hotel/tenant, culture/language, user/access scope where needed, and normalized request parameters.
   - Invalidation bumps a generation token for the domain/scope, avoiding Redis key enumeration.

5. **Fail-open behavior**
   - Cache get/set/remove failures are logged and counted, but cacheable reads fall back to SQL.
   - Health reports `Degraded` when configured cache is unavailable.
   - A future `RequireProviderOnStartup` flag may make production fail fast, but default is operational continuity.

6. **PMS risk boundaries**
   - Cache safe read-only or short-lived display data only.
   - Never cache final booking confirmation decisions, payment mutation state, folio balances, check-in/check-out mutations, or room status writes.
   - Availability search response may be cached for 15-30 seconds, but booking confirmation revalidates through SQL.

## Implementation Sequence

1. Add package references and configuration schema.
2. Add Application cache interfaces and domain enum.
3. Add Infrastructure `NoOpAppCache`, `HybridAppCache`, key builder, invalidator, health probe, and DI registration.
4. Replace current localization `ConcurrentDictionary` cache with the new policy while preserving existing invalidation behavior.
5. Add cache-aside to safe lookup/master-data services: amenities, source channels lookups, hotel settings, room setup lookups, rate plan lookups.
6. Add short-lived availability search caching inside `AvailabilitySearchService.SearchAsync`.
7. Wire cache health into `SystemHealthService`, replacing the current "Cache provider is not configured yet" placeholder.
8. Add tests for disabled/enabled behavior, fallback, invalidation, scope isolation, and existing booking concurrency with cache enabled.
9. Evaluate Redis-backed walk-in room holds as a follow-up slice once base cache abstractions and health behavior are stable.

## Cache Domain Policy

| Domain | Default Enabled | TTL | L1 TTL | Scope | Notes |
|--------|-----------------|-----|--------|-------|-------|
| Localization | true when cache enabled | 30 minutes | 5 minutes | language + scope + key | Supports null/negative values with envelope metadata. |
| MasterData | true when cache enabled | 30-60 minutes | 5 minutes | hotel/access scope when applicable | Amenities, meal plans, cancellation policies, safe lookups. |
| HotelSettings | true when cache enabled | 5-15 minutes | 1-5 minutes | hotel | Invalidate after settings writes. |
| RoomSetup | true when cache enabled | 5-15 minutes | 1-5 minutes | hotel + setup type | Room types, bed types, view types, floors/buildings where safe. |
| RateInventoryLookups | false initially | 1-5 minutes | 30-60 seconds | hotel + access scope | Enable after write invalidation tests are in place. |
| AvailabilitySearch | false initially | 15-30 seconds | 5-10 seconds | hotel + normalized search hash | Display only; never final confirmation authority. |
| WalkInRoomHold | false initially | hold duration | none or <= 30 seconds | hotel + room + stay | Follow-up unless included in implementation sprint. |

## Invalidation Strategy

- Use `ICacheInvalidator.InvalidateAsync(domain, scope)` to bump the generation token.
- Use `RemoveAsync` for exact keys where a service owns a single cache entry.
- Call invalidation after successful SQL writes in:
  - Localization translation create/update/delete.
  - Hotel operational and booking policy settings writes.
  - Amenity/source channel/rate plan/room setup writes.
  - Inventory-affecting room setup and room block writes.
- Availability search invalidation can combine short TTL with hotel/date-range generation bump for inventory/rate writes.
- If invalidation fails, log `cache_invalidation_error`; do not roll back the committed SQL write.

## Testing Plan

- Unit tests for `CacheOptions` binding/defaults, key builder scope isolation, serialization envelope, and no-cache behavior.
- Application tests proving cache miss queries repository, cache hit avoids duplicate repository call, invalidation forces re-read, and Redis/memory failures fall back.
- Localization tests for existing null-value behavior, scope invalidation, and language normalization.
- API tests for `/api/health` cache component in disabled, healthy, and degraded modes.
- Availability tests proving cached search output is display-only and booking confirmation/concurrency tests still use authoritative SQL paths.
- Existing SQL convention, booking, payment hold, room block, and rate inventory tests must pass with cache enabled.

## Rollback Plan

- Set `Cache:Enabled=false` to bypass all cache usage.
- Disable individual domains under `Cache:Domains:{Domain}:Enabled=false` if only one area is stale.
- Keep package/DI code deployed but route all calls through `NoOpAppCache`.
- If Redis is unavailable, allow fail-open fallback and report degraded health.

## Monitoring and Operations

- Alert when the health `Cache` component is `Degraded` for more than one readiness interval.
- Track `cache_error`, `cache_invalidation_error`, and `cache.fallback_count` trends by environment and domain.
- Review cache hit/miss ratios only for enabled domains; disabled domains intentionally bypass.
- Treat availability-search cache as display acceleration only; investigate any booking mismatch through SQL transaction logs, not cached values.
- Roll back by domain first when only one read area is stale; use the global switch for provider instability or broad uncertainty.

## Complexity Tracking

No constitution violations or exceptional complexity are required. Redis-compatible cache is an infrastructure dependency, not a new system of record or microservice split.
