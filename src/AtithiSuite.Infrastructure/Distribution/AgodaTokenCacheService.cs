using System.Security.Cryptography;
using System.Text;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Distribution;

public interface IAgodaTokenCacheService
{
    Task<OtaProviderTokenCacheRecord?> GetAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaProviderTokenCacheRecord> SaveAsync(Guid connectionId, int otaChannelId, string tokenType, string accessToken, DateTime expiresOnUtc, string status = "Active", string? lastError = null, CancellationToken cancellationToken = default);
    string? TryDecrypt(OtaProviderTokenCacheRecord? record);
}

public sealed class AgodaTokenCacheService : IAgodaTokenCacheService
{
    private readonly IOtaRepository _repository;
    private readonly AgodaOptions _options;

    public AgodaTokenCacheService(IOtaRepository repository, IOptions<AgodaOptions> options)
    {
        _repository = repository;
        _options = options.Value;
    }

    public Task<OtaProviderTokenCacheRecord?> GetAsync(Guid connectionId, CancellationToken cancellationToken = default) =>
        _repository.GetProviderTokenCacheAsync(connectionId, cancellationToken);

    public Task<OtaProviderTokenCacheRecord> SaveAsync(
        Guid connectionId,
        int otaChannelId,
        string tokenType,
        string accessToken,
        DateTime expiresOnUtc,
        string status = "Active",
        string? lastError = null,
        CancellationToken cancellationToken = default) =>
        _repository.SaveProviderTokenCacheAsync(new SaveOtaProviderTokenCacheCommand
        {
            OtaConnectionId = connectionId,
            OtaChannelId = otaChannelId,
            TokenType = string.IsNullOrWhiteSpace(tokenType) ? "Bearer" : tokenType.Trim(),
            AccessTokenEncrypted = Encrypt(accessToken),
            ExpiresOnUtc = expiresOnUtc,
            RefreshStatus = string.IsNullOrWhiteSpace(status) ? "Active" : status.Trim(),
            LastError = lastError
        }, cancellationToken);

    public string? TryDecrypt(OtaProviderTokenCacheRecord? record)
    {
        if (record is null || string.IsNullOrWhiteSpace(record.AccessTokenEncrypted))
        {
            return null;
        }

        try
        {
            var bytes = Convert.FromBase64String(record.AccessTokenEncrypted);
            if (bytes.Length < 17)
            {
                return null;
            }

            var iv = bytes[..16];
            var cipher = bytes[16..];
            using var aes = Aes.Create();
            aes.Key = Entropy();
            aes.IV = iv;
            using var decryptor = aes.CreateDecryptor();
            var plain = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            return null;
        }
    }

    private string Encrypt(string accessToken)
    {
        var value = string.IsNullOrWhiteSpace(accessToken) ? Guid.NewGuid().ToString("N") : accessToken;
        using var aes = Aes.Create();
        aes.Key = Entropy();
        aes.GenerateIV();
        using var encryptor = aes.CreateEncryptor();
        var cipher = encryptor.TransformFinalBlock(Encoding.UTF8.GetBytes(value), 0, Encoding.UTF8.GetByteCount(value));
        return Convert.ToBase64String(aes.IV.Concat(cipher).ToArray());
    }

    private byte[] Entropy() =>
        SHA256.HashData(Encoding.UTF8.GetBytes(string.IsNullOrWhiteSpace(_options.TokenEncryptionKey)
            ? "atithi-suite-agoda-token-cache-v1"
            : _options.TokenEncryptionKey));
}
