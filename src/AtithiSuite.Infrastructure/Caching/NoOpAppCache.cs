using AtithiSuite.Application.Caching;

namespace AtithiSuite.Infrastructure.Caching;

public sealed class NoOpAppCache : IAppCache, ICacheHealthProbe, ICacheInvalidator
{
    public Task<CacheGetResult<T>> GetAsync<T>(
        CacheDomain domain,
        CacheKeyScope scope,
        string valueKey,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(CacheGetResult<T>.Bypass("Cache is disabled."));

    public Task SetAsync<T>(
        CacheDomain domain,
        CacheKeyScope scope,
        string valueKey,
        T? value,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public async Task<T> GetOrCreateAsync<T>(
        CacheDomain domain,
        CacheKeyScope scope,
        string valueKey,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default) =>
        await factory(cancellationToken);

    public Task RemoveAsync(
        CacheDomain domain,
        CacheKeyScope scope,
        string valueKey,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task InvalidateAsync(
        CacheDomain domain,
        CacheKeyScope scope,
        string reason,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<CacheHealthSnapshot> CheckAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new CacheHealthSnapshot
        {
            Enabled = false,
            Provider = CacheProviderMode.None.ToString(),
            Status = "Disabled",
            Message = "Cache is disabled by configuration.",
            ElapsedMs = 0
        });
}

