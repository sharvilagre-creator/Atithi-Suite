# Research: PMS Cache Configuration

## Decision: Use cache-aside with global/domain feature switches

**Rationale**: Cache-aside keeps SQL Server and stored procedures authoritative while allowing safe read paths to benefit from Redis or memory cache. A global switch provides the required operational kill switch, and per-domain switches avoid coupling low-risk localization caching to higher-risk availability display caching.

**Alternatives considered**:

- Write-through cache: rejected because PMS writes are already transactional SQL operations and should not depend on cache commit behavior.
- Response caching middleware: rejected because authorization, hotel scope, language scope, and invalidation needs are application-specific.
- Repository-level caching only: rejected because repositories do not always know user/access scope and cache safety policy.

## Decision: Redis-compatible distributed cache plus optional in-memory L1

**Rationale**: Redis-compatible cache works across multiple API instances and supports TTLs needed for PMS display data and temporary operational state. L1 memory cache reduces repeated serialization/network cost for very hot safe data such as localization labels.

**Alternatives considered**:

- `IMemoryCache` only: acceptable for local or single-instance deployment, but unsafe for multi-instance production room holds or shared invalidation.
- SQL Server cache table: simpler licensing, but adds load to the source of truth and weakens the performance isolation benefit.
- CDN/browser cache: unsuitable for authenticated hotel-scoped PMS data.

## Decision: Default cache disabled, no Redis required for local/CI

**Rationale**: The project already runs without external cache infrastructure. Defaulting to disabled avoids surprising local setup failures and lets production opt in explicitly.

**Alternatives considered**:

- Redis required at startup: rejected for local/CI friction and because cache should not be a hard dependency for safe read workflows.
- Memory enabled by default: rejected because multi-instance behavior would differ between environments.

## Decision: Fail open for cache failures and report degraded health

**Rationale**: Hotel operations should continue if cache is down. Fallback to SQL preserves correctness while health diagnostics alert operators.

**Alternatives considered**:

- Fail closed on cache errors: rejected because cache is not the source of truth.
- Silent fallback only: rejected because operators need visibility into degraded cache behavior.

## Decision: Versioned/generational cache keys for broad invalidation

**Rationale**: Redis key enumeration is operationally risky and `IDistributedCache` does not provide prefix deletion. Generation tokens allow scope invalidation by changing a small version value that future keys include.

**Alternatives considered**:

- Prefix delete: rejected because it needs provider-specific scans and can be expensive.
- TTL-only invalidation: rejected for admin writes where users expect quick freshness.
- Pub/sub invalidation only: useful later, but not necessary for first implementation.

## Decision: Cache application DTO/result values, not domain entities

**Rationale**: API/application DTOs are stable, serializable, and safe to scope. Domain entities should remain inside business logic and persistence boundaries.

**Alternatives considered**:

- Cache raw SQL rows: rejected because it couples cache payloads to database shape and bypasses service-level validation.
- Cache HTTP responses: rejected due to auth/scope and error envelope concerns.

## Decision: Availability cache is display-only and short-lived

**Rationale**: Availability search can be expensive and repeated, but the PMS integrity rule requires final confirmation to re-check authoritative inventory under transaction/concurrency controls.

**Alternatives considered**:

- No availability caching: safest, but misses an important public/staff search performance target.
- Longer availability TTLs: rejected due to overbooking perception and stale display risk.

## Decision: Redis licensing posture remains provider-neutral

**Rationale**: The implementation should depend on Redis-compatible protocols and .NET abstractions rather than Redis-specific server features for core behavior. This allows Redis, Redis Cloud, Azure/AWS managed Redis-compatible services, or Valkey where licensing policy prefers it.

**Alternatives considered**:

- Hard-code Redis server assumptions: rejected because deployment/licensing choices may vary by customer or hosting environment.
