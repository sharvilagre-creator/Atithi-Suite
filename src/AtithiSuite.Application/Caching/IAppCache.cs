namespace AtithiSuite.Application.Caching;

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

public interface ICacheInvalidator
{
    Task InvalidateAsync(
        CacheDomain domain,
        CacheKeyScope scope,
        string reason,
        CancellationToken cancellationToken = default);
}

public interface ICacheHealthProbe
{
    Task<CacheHealthSnapshot> CheckAsync(CancellationToken cancellationToken = default);
}

public interface ICacheKeyBuilder
{
    string BuildKey(CacheDomain domain, CacheKeyScope scope, string valueKey, string generation);
    string BuildGenerationKey(CacheDomain domain, CacheKeyScope scope);
    string BuildScopeHash(CacheDomain domain, CacheKeyScope scope);
    string BuildValueHash(string valueKey);
}

