using System.Collections.Concurrent;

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

    public bool TryGet(string scope, string languageCode, string key, out string? value) =>
        _values.TryGetValue(CacheKey(scope, languageCode, key), out value);

    public void Set(string scope, string languageCode, string key, string? value) =>
        _values[CacheKey(scope, languageCode, key)] = value;

    public int Invalidate(string scope, string languageCode, string key) =>
        _values.TryRemove(CacheKey(scope, languageCode, key), out _) ? 1 : 0;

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

        return removedCount;
    }

    public int Clear()
    {
        var removedCount = _values.Count;
        _values.Clear();
        return removedCount;
    }

    private static string CacheKey(string scope, string languageCode, string key) =>
        $"{scope.Trim()}|{LocalizationService.NormalizeLanguageCode(languageCode)}|{key.Trim()}";
}
