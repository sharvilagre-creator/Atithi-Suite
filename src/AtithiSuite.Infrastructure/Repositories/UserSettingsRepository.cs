using System.Data;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class UserSettingsRepository : IUserSettingsRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public UserSettingsRepository(IDbConnectionFactory connectionFactory) => _connectionFactory = connectionFactory;

    public async Task<UserSettingsProfileRecord?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserSettingsProfileRecord>(Command(
            "dbo.sp_UserSettings_Profile_Get",
            new { UserId = userId },
            cancellationToken));
    }

    public async Task<UserSettingsProfileRecord?> UpdateProfileAsync(UserSettingsProfileUpdateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserSettingsProfileRecord>(Command(
            "dbo.sp_UserSettings_Profile_Update",
            command,
            cancellationToken));
    }

    public async Task<UserSettingsSecurityRecord?> GetSecurityAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserSettingsSecurityRecord>(Command(
            "dbo.sp_UserSettings_Security_Get",
            new { UserId = userId },
            cancellationToken));
    }

    public async Task<UserDisplayPreferenceRecord?> GetDisplayPreferenceAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserDisplayPreferenceRecord>(Command(
            "dbo.sp_UserSettings_DisplayPreference_Get",
            new { UserId = userId },
            cancellationToken));
    }

    public async Task<UserDisplayPreferenceRecord> SaveDisplayPreferenceAsync(UserDisplayPreferenceSaveCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleAsync<UserDisplayPreferenceRecord>(Command(
            "dbo.sp_UserSettings_DisplayPreference_Save",
            command,
            cancellationToken));
    }

    public async Task<ContactVerificationRecord> CreateContactVerificationAsync(ContactVerificationCreateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleAsync<ContactVerificationRecord>(Command(
            "dbo.sp_UserSettings_ContactVerification_Create",
            command,
            cancellationToken));
    }

    public async Task<ContactVerificationRecord?> GetContactVerificationAsync(Guid verificationId, Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ContactVerificationRecord>(Command(
            "dbo.sp_UserSettings_ContactVerification_Get",
            new { VerificationId = verificationId, UserId = userId },
            cancellationToken));
    }

    public async Task CancelContactVerificationAsync(Guid verificationId, Guid userId, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Command(
            "dbo.sp_UserSettings_ContactVerification_Cancel",
            new { VerificationId = verificationId, UserId = userId },
            cancellationToken));
    }

    public async Task<ContactVerificationRecord?> VerifyContactVerificationAsync(ContactVerificationVerifyCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ContactVerificationRecord>(Command(
            "dbo.sp_UserSettings_ContactVerification_Verify",
            command,
            cancellationToken));
    }

    public async Task<IdentityPagedResult<UserSettingsLoginActivityRecord>> ListLoginActivityAsync(UserSettingsActivityListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = (await connection.QueryAsync<UserSettingsLoginActivityRecord>(Command(
            "dbo.sp_UserSettings_LoginActivity_ListMine",
            command,
            cancellationToken))).AsList();
        return Page(rows);
    }

    public async Task<IdentityPagedResult<UserSettingsSessionRecord>> ListSessionsAsync(UserSettingsSessionListCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        var rows = (await connection.QueryAsync<UserSettingsSessionRecord>(Command(
            "dbo.sp_UserSettings_UserSessions_ListMine",
            command,
            cancellationToken))).AsList();
        return Page(rows);
    }

    public async Task RevokeSessionAsync(Guid userId, Guid sessionId, string? reason, CancellationToken cancellationToken = default)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(Command(
            "dbo.sp_UserSettings_UserSession_RevokeMine",
            new { UserId = userId, SessionId = sessionId, Reason = reason },
            cancellationToken));
    }

    private static CommandDefinition Command(string commandText, object? parameters = null, CancellationToken cancellationToken = default) =>
        new(commandText, parameters, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken);

    private static IdentityPagedResult<T> Page<T>(IReadOnlyList<T> rows)
    {
        var totalCount = 0;
        if (rows.Count > 0)
        {
            var property = typeof(T).GetProperty("TotalCount");
            if (property?.GetValue(rows[0]) is int value) totalCount = value;
        }

        return new IdentityPagedResult<T>
        {
            Items = rows,
            TotalCount = totalCount
        };
    }
}
