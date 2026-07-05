# Contract: PMS Cache Configuration

## Configuration Contract

Configuration section name: `Cache`

```json
{
  "Cache": {
    "Enabled": false,
    "Provider": "None",
    "KeyPrefix": "atithi:pms",
    "SchemaVersion": "v1",
    "FailOpen": true,
    "RequireProviderOnStartup": false,
    "L1": {
      "Enabled": false,
      "DefaultTtlSeconds": 60,
      "SizeLimitEntries": 10000
    },
    "Redis": {
      "ConnectionString": "",
      "InstanceName": "atithi:pms:",
      "ConnectTimeoutMs": 5000,
      "OperationTimeoutMs": 1000
    },
    "Domains": {
      "Localization": {
        "Enabled": true,
        "TtlSeconds": 1800,
        "L1TtlSeconds": 300,
        "CacheNullValues": true
      },
      "MasterData": {
        "Enabled": true,
        "TtlSeconds": 3600,
        "L1TtlSeconds": 300
      },
      "HotelSettings": {
        "Enabled": true,
        "TtlSeconds": 900,
        "L1TtlSeconds": 120
      },
      "RoomSetup": {
        "Enabled": true,
        "TtlSeconds": 900,
        "L1TtlSeconds": 120
      },
      "RateInventoryLookups": {
        "Enabled": false,
        "TtlSeconds": 300,
        "L1TtlSeconds": 60
      },
      "AvailabilitySearch": {
        "Enabled": false,
        "TtlSeconds": 30,
        "L1TtlSeconds": 5
      },
      "WalkInRoomHold": {
        "Enabled": false,
        "TtlSeconds": 600
      }
    }
  }
}
```

Rules:

- `Enabled=false` forces no-cache behavior.
- `Provider=None` must not require Redis.
- `Provider=Redis` uses `Redis:ConnectionString` from environment/secret configuration.
- Domain `Enabled=false` bypasses caching only for that domain.
- `L1.Enabled=true` is allowed only for cacheable read data; distributed correctness must not rely on L1.
- Local and CI environments should keep `Enabled=false` unless a test explicitly configures memory or Redis-compatible cache.
- Production rollout should enable domains one at a time, starting with localization or master data.

## Environment Variable Examples

```powershell
$env:Cache__Enabled = "true"
$env:Cache__Provider = "Redis"
$env:Cache__Redis__ConnectionString = "localhost:6379"
$env:Cache__Domains__AvailabilitySearch__Enabled = "true"
$env:Cache__Domains__AvailabilitySearch__TtlSeconds = "30"
```

## Application Cache Interface Contract

The Application layer owns the provider-neutral contract.

```csharp
public interface IAppCache
{
    Task<CacheGetResult<T>> GetAsync<T>(
        CacheDomain domain,
        CacheKeyScope scope,
        string valueKey,
        CancellationToken cancellationToken = default);

    Task SetAsync<T>(
        CacheDomain domain,
        CacheKeyScope scope,
        string valueKey,
        T? value,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default);

    Task<T> GetOrCreateAsync<T>(
        CacheDomain domain,
        CacheKeyScope scope,
        string valueKey,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(
        CacheDomain domain,
        CacheKeyScope scope,
        string valueKey,
        CancellationToken cancellationToken = default);
}
```

```csharp
public interface ICacheInvalidator
{
    Task InvalidateAsync(
        CacheDomain domain,
        CacheKeyScope scope,
        string reason,
        CancellationToken cancellationToken = default);
}
```

Contract behavior:

- Disabled domain returns cache miss and does not set values.
- Cache provider exceptions are caught and converted to miss/fallback when fail-open is enabled.
- Deserialization/version mismatch is treated as miss.
- `GetOrCreateAsync` must call `factory` exactly once per request flow on miss.

## Key Format Contract

```text
{prefix}:{environment}:{schemaVersion}:{domain}:{scopeHash}:{generation}:{valueHash}
```

Rules:

- `scopeHash` is derived from normalized non-secret scope fields.
- `valueHash` is derived from normalized non-secret value key parts or request parameters.
- Hotel-scoped values must include hotel ID in scope input.
- Localization values must include language code in scope input.
- User-specific values should normally not be cached; if cached, user/access scope must be included.

## Health Endpoint Contract

Existing endpoint:

```http
GET /api/health
GET /api/health/ready
```

The existing `HealthCheckResponse.components` list must include a `Cache` component.

Disabled example:

```json
{
  "name": "Cache",
  "status": "Disabled",
  "elapsedMs": 0,
  "message": "Cache is disabled by configuration.",
  "metadata": {
    "cache.provider": "None",
    "cache.enabled": "False",
    "cache.fallback_count": "0"
  }
}
```

Healthy Redis example:

```json
{
  "name": "Cache",
  "status": "Healthy",
  "elapsedMs": 12,
  "message": "Redis cache provider is reachable."
}
```

Unavailable Redis example:

```json
{
  "name": "Cache",
  "status": "Degraded",
  "elapsedMs": 1000,
  "message": "Configured cache provider is unavailable; reads will fall back to source data."
}
```

Rules:

- Messages must not include connection strings or secrets.
- Public health uses safe messages only.
- Internal logs can include exception type and correlation ID.
- Metadata may include provider, enabled state, sanitized error code, and fallback count.

## Cache Event Contract

Structured log event names:

- `cache_hit`
- `cache_miss`
- `cache_set`
- `cache_remove`
- `cache_bypass`
- `cache_error`
- `cache_invalidation`
- `cache_invalidation_error`

Minimum properties:

- `cache.domain`
- `cache.provider`
- `cache.scope_hash`
- `cache.key_hash`
- `cache.elapsed_ms`
- `cache.outcome`
- `correlation_id`
