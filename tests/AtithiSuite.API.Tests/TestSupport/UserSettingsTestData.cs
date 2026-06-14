namespace AtithiSuite.API.Tests.TestSupport;

internal static class UserSettingsTestData
{
    public static readonly Guid AdminUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OwnerUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid VerificationId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid SessionId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    public static string Source(params string[] parts) => RepositorySourceAssertions.SourcePath(parts);

    public static string ReadSource(params string[] parts) => File.ReadAllText(Source(parts));
}
