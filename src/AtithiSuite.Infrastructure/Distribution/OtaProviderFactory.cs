using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class OtaProviderFactory : IOtaProviderFactory
{
    private readonly IReadOnlyDictionary<string, IOtaProviderAdapter> _adapters;

    public OtaProviderFactory(IEnumerable<IOtaProviderAdapter> adapters)
    {
        _adapters = adapters
            .GroupBy(adapter => Normalize(adapter.OtaCode), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
    }

    public IOtaProviderAdapter GetAdapter(string otaCode) =>
        TryGetAdapter(otaCode, out var adapter)
            ? adapter
            : throw new InvalidOperationException($"OTA provider adapter '{otaCode}' is not registered.");

    public bool TryGetAdapter(string otaCode, out IOtaProviderAdapter adapter) =>
        _adapters.TryGetValue(Normalize(otaCode), out adapter!);

    private static string Normalize(string value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().Replace("-", "_", StringComparison.Ordinal).ToUpperInvariant();
}
