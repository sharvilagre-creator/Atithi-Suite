using System.Data;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly IDbConnectionFactory _db;

    public UserRepository(IDbConnectionFactory db) => _db = db;

    public async Task<User?> GetByEmailAsync(string email)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>(new CommandDefinition(
            "dbo.sp_Auth_Users_GetByEmail",
            new { Email = email.ToLowerInvariant() },
            commandType: CommandType.StoredProcedure));

        if (user is null)
        {
            return null;
        }

        user.UserRoles = await LoadUserRolesAsync(connection, user);
        return user;
    }

    public async Task<User?> GetByIdAsync(Guid userId)
    {
        using var connection = _db.CreateConnection();
        var user = await connection.QuerySingleOrDefaultAsync<User>(new CommandDefinition(
            "dbo.sp_Auth_Users_GetById",
            new { UserId = userId },
            commandType: CommandType.StoredProcedure));

        if (user is null)
        {
            return null;
        }

        user.UserRoles = await LoadUserRolesAsync(connection, user);
        return user;
    }

    public async Task<Guid> CreateAsync(User user)
    {
        user.Email = user.Email.ToLowerInvariant();
        user.CreatedAt = DateTime.UtcNow;

        using var connection = _db.CreateConnection();
        return await connection.QuerySingleAsync<Guid>(new CommandDefinition(
            "dbo.sp_Auth_Users_Save",
            ToSaveParameters(user),
            commandType: CommandType.StoredProcedure));
    }

    public async Task UpdateAsync(User user)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_Auth_Users_Save",
            ToSaveParameters(user),
            commandType: CommandType.StoredProcedure));
    }

    public async Task<IList<string>> GetRolesAsync(Guid userId)
    {
        using var connection = _db.CreateConnection();
        var roles = await connection.QueryAsync<Role>(new CommandDefinition(
            "dbo.sp_Auth_Users_GetRoles",
            new { UserId = userId },
            commandType: CommandType.StoredProcedure));

        return roles.Select(role => role.RoleName).ToList();
    }

    public async Task AssignRoleAsync(Guid userId, int roleId)
    {
        using var connection = _db.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.sp_Auth_UserRoles_Assign",
            new { UserId = userId, RoleId = roleId },
            commandType: CommandType.StoredProcedure));
    }

    public async Task<bool> DeactivateAsync(Guid userId)
    {
        using var connection = _db.CreateConnection();
        var affected = await connection.QuerySingleAsync<int>(new CommandDefinition(
            "dbo.sp_Auth_Users_Deactivate",
            new { UserId = userId },
            commandType: CommandType.StoredProcedure));

        return affected > 0;
    }

    private static object ToSaveParameters(User user) => new
    {
        user.UserId,
        user.FirstName,
        user.LastName,
        user.Email,
        user.PasswordHash,
        user.Phone,
        user.IsActive
    };

    private static async Task<ICollection<UserRole>> LoadUserRolesAsync(IDbConnection connection, User user)
    {
        var roles = (await connection.QueryAsync<Role>(new CommandDefinition(
            "dbo.sp_Auth_Users_GetRoles",
            new { user.UserId },
            commandType: CommandType.StoredProcedure))).ToList();

        return roles.Select(role => new UserRole
        {
            UserId = user.UserId,
            RoleId = role.RoleId,
            User = user,
            Role = role
        }).ToList();
    }
}
