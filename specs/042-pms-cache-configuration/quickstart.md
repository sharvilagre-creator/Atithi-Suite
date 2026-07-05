# Quickstart: PMS Cache Configuration

## 1. Start With Cache Disabled

Default local configuration should not require Redis or Valkey.

```json
"Cache": {
  "Enabled": false,
  "Provider": "None"
}
```

Run backend tests:

```powershell
dotnet test .\atithi-suite.slnx
```

Expected result: cacheable PMS reads still work from SQL/source services, and health reports cache disabled rather than failing startup.

## 2. Enable Memory-Only Cache Locally

Use this for quick local behavior checks where cross-instance correctness is not required.

```powershell
$env:Cache__Enabled = "true"
$env:Cache__Provider = "Memory"
$env:Cache__L1__Enabled = "true"
$env:Cache__Domains__Localization__Enabled = "true"
dotnet run --project .\src\AtithiSuite.API\AtithiSuite.API.csproj
```

Verify:

```powershell
Invoke-RestMethod http://localhost:5011/api/health
```

## 3. Enable Redis-Compatible Cache

Start Redis or Valkey locally, then:

```powershell
$env:Cache__Enabled = "true"
$env:Cache__Provider = "Redis"
$env:Cache__Redis__ConnectionString = "localhost:6379"
$env:Cache__L1__Enabled = "true"
$env:Cache__Domains__Localization__Enabled = "true"
$env:Cache__Domains__MasterData__Enabled = "true"
$env:Cache__Domains__HotelSettings__Enabled = "true"
dotnet run --project .\src\AtithiSuite.API\AtithiSuite.API.csproj
```

Expected health component:

```text
Cache: Healthy
```

### Licensing and Provider Notes

- The application code uses provider-neutral `IDistributedCache` abstractions and does not require a paid Redis license by itself.
- Self-managed Redis Community Edition or Valkey can be used without application licensing fees, subject to the chosen server distribution license and hosting costs.
- Managed Redis-compatible services may charge by instance size, memory, network, backups, support tier, and high-availability options.
- Do not hard-code connection strings; use environment variables or secret configuration.

## 4. Enable Short-Lived Availability Cache

Only after cache infrastructure and invalidation tests pass:

```powershell
$env:Cache__Domains__AvailabilitySearch__Enabled = "true"
$env:Cache__Domains__AvailabilitySearch__TtlSeconds = "30"
```

Expected behavior:

- Repeated availability searches can hit cache.
- Booking confirmation still re-checks SQL availability under the existing transactional path.
- Existing concurrency tests still prevent oversell.

## 5. Emergency Rollback

Disable all caching:

```powershell
$env:Cache__Enabled = "false"
```

Disable only one domain:

```powershell
$env:Cache__Domains__AvailabilitySearch__Enabled = "false"
```

No database rollback is required because cache is not a source of truth.

## 6. Verification Checklist

- `GET /api/health` includes a non-secret `Cache` component.
- Disabled scenario: `Cache:Enabled=false`, `Provider=None`, no Redis process required.
- Memory scenario: `Cache:Enabled=true`, `Provider=Memory`, repeated localization/master-data reads remain correct.
- Redis-compatible scenario: `Cache:Enabled=true`, `Provider=Redis`, health reports healthy when reachable and degraded when unavailable.
- Cache disabled mode returns correct localization, settings, lookup, and availability responses.
- Cache enabled mode returns the same business results as disabled mode.
- Redis outage causes fallback and degraded health, not failed supported reads.
- Hotel/language scoped keys cannot return data across scopes.
- Booking confirmation, cancellation, expiry, payment failure recovery, and room block tests pass with cache enabled.

## 7. Implementation Notes

- The default `Cache:Enabled=false` path registers a no-op provider.
- The `Memory` provider is for local/single-instance safe reads only.
- The `Redis` provider uses Redis-compatible infrastructure through .NET distributed cache abstractions.
- Health output must stay non-secret; connection strings belong in environment or secret configuration only.
