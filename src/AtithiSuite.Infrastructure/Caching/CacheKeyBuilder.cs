using System.Security.Cryptography;
using System.Text;
using AtithiSuite.Application.Caching;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Caching;

public sealed class CacheKeyBuilder : ICacheKeyBuilder
{
    private readonly CacheOptions _options;

    public CacheKeyBuilder(IOptions<CacheOptions> options)
    {
        _options = options.Value;
        _options.ApplyDefaults();
    }

    public string BuildKey(CacheDomain domain, CacheKeyScope scope, string valueKey, string generation)
    {
        var safeGeneration = string.IsNullOrWhiteSpace(generation) ? "0" : generation.Trim();
        return string.Join(':',
            _options.KeyPrefix,
            NormalizePart(_options.EnvironmentName),
            NormalizePart(_options.SchemaVersion),
            NormalizePart(domain.ToString()),
            BuildScopeHash(domain, scope),
            NormalizePart(safeGeneration),
            BuildValueHash(valueKey));
    }

    public string BuildGenerationKey(CacheDomain domain, CacheKeyScope scope) =>
        string.Join(':',
            _options.KeyPrefix,
            NormalizePart(_options.EnvironmentName),
            NormalizePart(_options.SchemaVersion),
            NormalizePart(domain.ToString()),
            BuildScopeHash(domain, scope),
            "generation");

    public string BuildScopeHash(CacheDomain domain, CacheKeyScope scope)
    {
        var material = string.Join('|',
            domain,
            scope.HotelId?.ToString("N") ?? "",
            scope.TenantId?.ToString("N") ?? "",
            Normalize(scope.LanguageCode),
            Normalize(scope.UserScope),
            Normalize(scope.AccessScope),
            Normalize(scope.RequestHash));
        return Hash(material);
    }

    public string BuildValueHash(string valueKey) =>
        Hash(Normalize(valueKey));

    private static string NormalizePart(string value) =>
        Normalize(value).Replace(':', '-');

    private static string Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "" : value.Trim().ToLowerInvariant();

    private static string Hash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes)[..24].ToLowerInvariant();
    }
}

