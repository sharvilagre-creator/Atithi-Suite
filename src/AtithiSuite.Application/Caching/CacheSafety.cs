namespace AtithiSuite.Application.Caching;

public static class CacheSafety
{
    public static bool IsAuthoritativeMutation(string operationName) =>
        !string.IsNullOrWhiteSpace(operationName);

    public static string AuthoritativeSourceMessage(string operationName) =>
        $"{operationName.Trim()} must use the authoritative SQL transaction path and must not rely on cached display data.";
}

