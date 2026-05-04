using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenAsync(string token);
    Task CreateAsync(RefreshToken token);
    Task RevokeAsync(string token, string? replacedBy = null);
    Task RevokeAllForUserAsync(Guid userId);
}
