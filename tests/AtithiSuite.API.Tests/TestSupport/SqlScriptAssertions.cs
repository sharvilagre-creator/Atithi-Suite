using System.Text.RegularExpressions;
using Xunit;

namespace AtithiSuite.API.Tests.TestSupport;

public static class SqlScriptAssertions
{
    private static readonly Regex ProcedureRegex = new(
        @"CREATE\s+OR\s+ALTER\s+PROCEDURE\s+(?<name>(?:\[?dbo\]?\.)?\[?sp_[A-Za-z0-9_]+\]?)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string SqlPath(params string[] parts) =>
        RepositorySourceAssertions.SourcePath(["src", "AtithiSuite.Infrastructure", "Persistence", "Sql", .. parts]);

    public static string ReadSql(params string[] parts) => File.ReadAllText(SqlPath(parts));

    public static IReadOnlyList<string> ProcedureNames(string sql) =>
        ProcedureRegex
            .Matches(sql)
            .Select(match => match.Groups["name"].Value.Replace("[", string.Empty).Replace("]", string.Empty))
            .ToArray();

    public static void AssertContainsCreateOrAlterProcedure(string sql)
    {
        Assert.Contains("CREATE OR ALTER PROCEDURE", sql, StringComparison.OrdinalIgnoreCase);
    }

    public static void AssertProcedureNamesStartWith(string sql, string prefix)
    {
        var names = ProcedureNames(sql);

        Assert.NotEmpty(names);
        foreach (var name in names)
        {
            Assert.StartsWith($"dbo.{prefix}", name, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static void AssertIdempotentTableOrProcedureScript(string sql)
    {
        var isIdempotent = sql.Contains("CREATE OR ALTER PROCEDURE", StringComparison.OrdinalIgnoreCase) ||
                           sql.Contains("IF OBJECT_ID", StringComparison.OrdinalIgnoreCase) ||
                           sql.Contains("CREATE TABLE IF NOT EXISTS", StringComparison.OrdinalIgnoreCase);

        Assert.True(isIdempotent, "SQL script should use CREATE OR ALTER or object-existence checks.");
    }
}
