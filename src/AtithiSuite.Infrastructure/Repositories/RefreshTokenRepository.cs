using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly IDbConnectionFactory _db;

    public RefreshTokenRepository(IDbConnectionFactory db) => _db = db;

    public async Task<RefreshToken?> GetByTokenAsync(string token)
    {
        using var connection = _db.CreateConnection();
        using var grid = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.sp_Auth_RefreshTokens_GetByToken",
            new { Token = token },
            commandType: CommandType.StoredProcedure));

        var refreshToken = await grid.ReadSingleOrDefaultAsync<RefreshToken>();
        if (refreshToken is null)
        {
            return null;
        }

        var user = await grid.ReadSingleOrDefaultAsync<User>();
        if (user is not null)
        {
            refreshToken.User = user;
        }

        return refreshToken;
    }

    public async Task CreateAsync(RefreshToken token)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_Auth_RefreshTokens_Create",
            new
            {
                token.RefreshTokenId,
                token.UserId,
                token.Token,
                token.ExpiresAt,
                token.CreatedAt,
                token.RevokedAt,
                token.ReplacedBy
            },
            commandType: CommandType.StoredProcedure));
    }

    public async Task RevokeAsync(string token, string? replacedBy = null)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_Auth_RefreshTokens_Revoke",
            new { Token = token, ReplacedBy = replacedBy },
            commandType: CommandType.StoredProcedure));
    }

    public async Task RevokeAllForUserAsync(Guid userId)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_Auth_RefreshTokens_RevokeAllForUser",
            new { UserId = userId },
            commandType: CommandType.StoredProcedure));
    }
}
