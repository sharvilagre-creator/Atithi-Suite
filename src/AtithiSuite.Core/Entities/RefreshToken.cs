namespace AtithiSuite.Core.Entities;

public class RefreshToken
{
    public Guid RefreshTokenId { get; set; }
    public Guid UserId { get; set; }
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? ReplacedBy { get; set; }

    public User User { get; set; } = null!;
    public bool IsActive => RevokedAt == null && ExpiresAt > DateTime.UtcNow;
}
