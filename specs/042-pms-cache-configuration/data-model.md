# Data Model: PMS Cache Configuration

## CacheConfiguration

Represents the effective cache settings bound from environment-specific configuration.

**Fields**:

- `Enabled`: bool. Global cache switch. Default `false`.
- `Provider`: enum `None | Memory | Redis`. Default `None`.
- `KeyPrefix`: string. Default `atithi:pms`; must be non-empty and safe for key use.
- `EnvironmentName`: string. Derived from hosting environment.
- `SchemaVersion`: string. Default `v1`; bump when serialized payload compatibility changes.
- `FailOpen`: bool. Default `true`; when true, cache failures fall back to authoritative reads.
- `RequireProviderOnStartup`: bool. Default `false`; optional production hardening.
- `L1`: `LocalCacheOptions`.
- `Redis`: `RedisCacheOptions`.
- `Domains`: map of `CacheDomain` to `CacheDomainPolicy`.

**Validation Rules**:

- If `Enabled=false`, provider registration must resolve to no-cache behavior regardless of other values.
- If `Provider=Redis` and connection string is missing, health must be degraded and runtime must fall back when `FailOpen=true`.
- `KeyPrefix` and `SchemaVersion` must not contain whitespace-only values.

## LocalCacheOptions

Controls optional in-process L1 cache.

**Fields**:

- `Enabled`: bool. Default `false`.
- `DefaultTtlSeconds`: int. Default `60`.
- `SizeLimitEntries`: int? Optional memory pressure guard.

**Validation Rules**:

- L1 TTL must be less than or equal to L2/domain TTL.
- L1 must not be used as the only provider for cross-instance state such as distributed room holds.

## RedisCacheOptions

Controls Redis-compatible L2 configuration.

**Fields**:

- `ConnectionString`: string? Source from secret/environment configuration.
- `InstanceName`: string. Optional provider-specific prefix.
- `ConnectTimeoutMs`: int. Default `5000`.
- `OperationTimeoutMs`: int. Default `1000`.

**Validation Rules**:

- Connection string must never be logged or returned by health endpoints.
- Timeouts should be short enough that fallback reads are not delayed excessively.

## CacheDomain

Named cache area with independent policy.

**Values**:

- `Localization`
- `MasterData`
- `HotelSettings`
- `RoomSetup`
- `RateInventoryLookups`
- `AvailabilitySearch`
- `WalkInRoomHold`

## CacheDomainPolicy

Domain-specific enablement and freshness settings.

**Fields**:

- `Enabled`: bool. Defaults depend on domain and global setting.
- `TtlSeconds`: int. L2/default TTL.
- `L1TtlSeconds`: int? Optional smaller L1 TTL.
- `CacheNullValues`: bool. Useful for localization misses.
- `FailOpen`: bool? Domain override.

**Validation Rules**:

- `AvailabilitySearch.TtlSeconds` should remain between 15 and 60 seconds.
- Mutation-sensitive domains must have either explicit invalidation or very short TTL.
- Null caching must use an envelope so null is distinguishable from cache miss.

## CacheKeyScope

Normalized scoping data used to prevent cross-scope leakage.

**Fields**:

- `Environment`: hosting environment name.
- `Domain`: cache domain.
- `HotelId`: Guid? Required for hotel-scoped data.
- `TenantId`: Guid? Optional future tenant scope.
- `LanguageCode`: string? Required for localization.
- `UserScope`: string? Required only when payload depends on caller identity/permissions.
- `AccessScope`: string? Required when payload depends on role/property access.
- `RequestHash`: string? Hash of normalized query parameters.
- `Generation`: string. Domain/scope generation token.

**Validation Rules**:

- Hotel-scoped data must include `HotelId`.
- User-specific data should usually not be cached; if cached, `UserScope` is required.
- Raw PII should not be used in keys; hash normalized values when needed.

## CacheEntryEnvelope

Serialized cache payload wrapper.

**Fields**:

- `SchemaVersion`: string.
- `StoredOnUtc`: DateTimeOffset.
- `ExpiresOnUtc`: DateTimeOffset.
- `HasValue`: bool.
- `PayloadType`: string.
- `Payload`: generic value or serialized JSON node.

**Validation Rules**:

- Deserialization failure is treated as cache miss and logged.
- Version mismatch is treated as cache miss.
- Payload must not contain secrets, raw payment credentials, or sensitive document data.

## CacheInvalidationEvent

Application-level request to remove or expire cache scope after authoritative writes.

**Fields**:

- `Domain`: cache domain.
- `Scope`: `CacheKeyScope`.
- `Reason`: string.
- `CorrelationId`: string?.
- `ActorId`: Guid?.
- `OccurredOnUtc`: DateTimeOffset.

**State Transitions**:

- `Requested` -> `Applied` when generation token is bumped or exact key removed.
- `Requested` -> `FailedOpen` when invalidation fails after SQL commit; log and rely on TTL/fallback.

## CacheHealthSnapshot

Non-secret diagnostic view for health endpoints and logs.

**Fields**:

- `Enabled`: bool.
- `Provider`: string.
- `Status`: `Disabled | Healthy | Degraded | Unhealthy | Unknown`.
- `Message`: string.
- `ElapsedMs`: int?.
- `LastErrorCode`: string?.
- `CheckedOnUtc`: DateTimeOffset.

**Validation Rules**:

- Must not include connection strings, secrets, tokens, or raw exception messages in public health.
- Detailed diagnostics can be logged internally with correlation IDs.
