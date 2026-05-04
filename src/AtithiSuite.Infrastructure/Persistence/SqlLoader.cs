namespace AtithiSuite.Infrastructure.Persistence;

public static class SqlLoader
{
    /// <summary>
    /// Loads an embedded SQL file. Call as SqlLoader.Load("Hotels.SearchHotels")
    /// which maps to AtithiSuite.Infrastructure.Persistence.Sql.Hotels.SearchHotels.sql
    /// </summary>
    public static string Load(string name)
    {
        var assembly = typeof(SqlLoader).Assembly;
        var resource = $"AtithiSuite.Infrastructure.Persistence.Sql.{name}.sql";
        using var stream = assembly.GetManifestResourceStream(resource)
            ?? throw new FileNotFoundException($"SQL resource '{resource}' not found. Ensure Build Action = EmbeddedResource.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
