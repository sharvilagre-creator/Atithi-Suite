namespace AtithiSuite.Core.Interfaces;

public interface IOtaProviderFactory
{
    IOtaProviderAdapter GetAdapter(string otaCode);
    bool TryGetAdapter(string otaCode, out IOtaProviderAdapter adapter);
}
