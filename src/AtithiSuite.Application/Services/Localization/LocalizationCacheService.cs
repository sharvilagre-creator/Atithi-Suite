using System.Collections.Concurrent;
using AtithiSuite.Application.Caching;

namespace AtithiSuite.Application.Services.Localization;

public interface ILocalizationCacheService
{
    bool TryGet(string scope, string languageCode, string key, out string? value);
    void Set(string scope, string languageCode, string key, string? value);
    int Invalidate(string scope, string languageCode, string key);
    int InvalidateScope(string scope, string? languageCode = null);
    int Clear();
    static string BuildKey(params string[] parts) =>
        string.Join("|", parts.Select(part => part.Trim()));
}

public sealed class LocalizationCacheService : ILocalizationCacheService
{
    private readonly ConcurrentDictionary<string, string?> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly IAppCache? _cache;
    private readonly ICacheInvalidator? _invalidator;

    public LocalizationCacheService(IAppCache? cache = null, ICacheInvalidator? invalidator = null)
    {
        _cache = cache;
        _invalidator = invalidator;
    }

    public bool TryGet(string scope, string languageCode, string key, out string? value)
    {
        var localKey = CacheKey(scope, languageCode, key);
        if (_values.TryGetValue(localKey, out value))
        {
            return true;
        }

        if (_cache is null)
        {
            return false;
        }

        var cached = _cache.GetAsync<string>(
                CacheDomain.Localization,
                Scope(scope, languageCode),
                key.Trim(),
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        if (!cached.HasValue)
        {
            value = null;
            return false;
        }

        value = cached.Value;
        _values[localKey] = value;
        return true;
    }

    public void Set(string scope, string languageCode, string key, string? value)
    {
        _values[CacheKey(scope, languageCode, key)] = value;
        _cache?.SetAsync(
                CacheDomain.Localization,
                Scope(scope, languageCode),
                key.Trim(),
                value,
                cancellationToken: CancellationToken.None)
            .GetAwaiter()
            .GetResult();
    }

    public int Invalidate(string scope, string languageCode, string key)
    {
        var cacheScope = Scope(scope, languageCode);
        var removed = _values.TryRemove(CacheKey(scope, languageCode, key), out _) ? 1 : 0;
        _cache?.RemoveAsync(
                CacheDomain.Localization,
                cacheScope,
                key.Trim(),
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        _invalidator?.InvalidateAsync(
                CacheDomain.Localization,
                cacheScope,
                "localization-entry-invalidated",
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        return removed;
    }

    public int InvalidateScope(string scope, string? languageCode = null)
    {
        var prefix = string.IsNullOrWhiteSpace(languageCode)
            ? $"{scope.Trim()}|"
            : $"{scope.Trim()}|{languageCode.Trim()}|";
        var removedCount = 0;

        foreach (var key in _values.Keys.Where(key => key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
        {
            if (_values.TryRemove(key, out _))
            {
                removedCount++;
            }
        }

        _invalidator?.InvalidateAsync(
                CacheDomain.Localization,
                Scope(scope, languageCode),
                "localization-scope-invalidated",
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();

        return removedCount;
    }

    public int Clear()
    {
        var removedCount = _values.Count;
        _values.Clear();
        _invalidator?.InvalidateAsync(
                CacheDomain.Localization,
                CacheKeyScope.Global,
                "localization-cache-cleared",
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        return removedCount;
    }

    private static CacheKeyScope Scope(string scope, string? languageCode) =>
        new(
            LanguageCode: string.IsNullOrWhiteSpace(languageCode)
                ? null
                : LocalizationService.NormalizeLanguageCode(languageCode),
            AccessScope: scope.Trim());

    private static string CacheKey(string scope, string languageCode, string key) =>
        $"{scope.Trim()}|{LocalizationService.NormalizeLanguageCode(languageCode)}|{key.Trim()}";
}
