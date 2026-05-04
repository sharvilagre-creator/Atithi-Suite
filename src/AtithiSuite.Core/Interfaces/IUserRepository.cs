using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(Guid userId);
    Task<Guid> CreateAsync(User user);
    Task UpdateAsync(User user);
    Task<IList<string>> GetRolesAsync(Guid userId);
    Task AssignRoleAsync(Guid userId, int roleId);
    Task<bool> DeactivateAsync(Guid userId);
}
