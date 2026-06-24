using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IFileAssetService
{
    Task<PagedResponse<FileAssetDto>> ListPublicAssetsAsync(FileAssetListQueryDto query, CancellationToken cancellationToken = default);
    Task<PagedResponse<FileAssetDto>> ListPrivateAssetsAsync(FileAssetListQueryDto query, CancellationToken cancellationToken = default);
    Task<FileAssetDownloadDto> GetDownloadAsync(Guid id, Guid actorId, Guid? hotelId, bool isAdmin, CancellationToken cancellationToken = default);
    FileAssetUploadPolicyResult ValidateUpload(string fileCategory, string fileName, string? contentType, long fileSizeBytes);
    string BuildSecureDownloadUrl(Guid fileAssetId, string fileCategory);
}

public sealed class FileAssetService : IFileAssetService
{
    private const long PublicMaxBytes = 10 * 1024 * 1024;
    private const long PrivateMaxBytes = 5 * 1024 * 1024;

    private static readonly Dictionary<string, FilePolicy> Policies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["HotelGallery"] = new FilePolicy("Public", PublicMaxBytes, new[] { ".jpg", ".jpeg", ".png", ".webp" }, new[] { "image/jpeg", "image/png", "image/webp" }),
        ["RoomPhoto"] = new FilePolicy("Public", PublicMaxBytes, new[] { ".jpg", ".jpeg", ".png", ".webp" }, new[] { "image/jpeg", "image/png", "image/webp" }),
        ["Logo"] = new FilePolicy("Public", 2 * 1024 * 1024, new[] { ".jpg", ".jpeg", ".png", ".webp", ".svg" }, new[] { "image/jpeg", "image/png", "image/webp", "image/svg+xml" }),
        ["GuestIdProof"] = new FilePolicy("Private", PrivateMaxBytes, new[] { ".pdf", ".jpg", ".jpeg", ".png" }, new[] { "application/pdf", "image/jpeg", "image/png" }),
        ["Invoice"] = new FilePolicy("Private", PrivateMaxBytes, new[] { ".pdf" }, new[] { "application/pdf" }),
        ["Receipt"] = new FilePolicy("Private", PrivateMaxBytes, new[] { ".pdf" }, new[] { "application/pdf" }),
        ["RegistrationCard"] = new FilePolicy("Private", PrivateMaxBytes, new[] { ".pdf", ".jpg", ".jpeg", ".png" }, new[] { "application/pdf", "image/jpeg", "image/png" }),
        ["PaymentDocument"] = new FilePolicy("Private", PrivateMaxBytes, new[] { ".pdf", ".jpg", ".jpeg", ".png" }, new[] { "application/pdf", "image/jpeg", "image/png" })
    };

    private readonly IProductionReadinessRepository _repository;
    private readonly IIdentityAccessRepository? _identityAccess;

    public FileAssetService(IProductionReadinessRepository repository, IIdentityAccessRepository? identityAccess = null)
    {
        _repository = repository;
        _identityAccess = identityAccess;
    }

    public async Task<PagedResponse<FileAssetDto>> ListPublicAssetsAsync(FileAssetListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListFileAssetsAsync(new FileAssetQuery
        {
            HotelId = query.HotelId,
            Visibility = "Public",
            FileCategory = Normalize(query.FileCategory),
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return ToPaged(result, includeDownloadUrl: true);
    }

    public async Task<PagedResponse<FileAssetDto>> ListPrivateAssetsAsync(FileAssetListQueryDto query, CancellationToken cancellationToken = default)
    {
        var visibility = Normalize(query.Visibility);
        if (!string.IsNullOrWhiteSpace(visibility) && !visibility.Equals("Private", StringComparison.OrdinalIgnoreCase))
        {
            throw new ProductionReadinessValidationException("Only private file assets are available from this endpoint.", Error("visibility", "Visibility must be Private."));
        }

        var result = await _repository.ListFileAssetsAsync(new FileAssetQuery
        {
            HotelId = query.HotelId,
            Visibility = "Private",
            FileCategory = Normalize(query.FileCategory),
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return ToPaged(result, includeDownloadUrl: false);
    }

    public async Task<FileAssetDownloadDto> GetDownloadAsync(Guid id, Guid actorId, Guid? hotelId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        _ = hotelId;

        if (id == Guid.Empty)
        {
            throw new ProductionReadinessValidationException("File asset id is required.", Error("id", "File asset id is required."));
        }

        var record = await _repository.GetFileAssetAsync(id, cancellationToken)
            ?? throw new ProductionReadinessNotFoundException("File asset was not found.");

        if (!record.Status.Equals("Active", StringComparison.OrdinalIgnoreCase) ||
            record.ScanStatus.Equals("Infected", StringComparison.OrdinalIgnoreCase) ||
            record.ScanStatus.Equals("Failed", StringComparison.OrdinalIgnoreCase))
        {
            throw new ProductionReadinessForbiddenException("File asset is not available for download.");
        }

        if (record.Visibility.Equals("Private", StringComparison.OrdinalIgnoreCase))
        {
            if (actorId == Guid.Empty)
            {
                throw new ProductionReadinessForbiddenException("Authentication is required for private files.");
            }

            if (!isAdmin && !await CanAccessPrivateFileAsync(record, actorId, cancellationToken))
            {
                throw new ProductionReadinessForbiddenException("File asset is outside the caller hotel scope.");
            }
        }

        return new FileAssetDownloadDto
        {
            Id = record.Id,
            OriginalFileName = record.OriginalFileName,
            ContentType = record.ContentType,
            FileSizeBytes = record.FileSizeBytes,
            Visibility = record.Visibility,
            DownloadUrl = BuildSecureDownloadUrl(record.Id, record.FileCategory),
            ExpiresOnUtc = DateTime.UtcNow.AddMinutes(record.Visibility.Equals("Private", StringComparison.OrdinalIgnoreCase) ? 10 : 60)
        };
    }

    private async Task<bool> CanAccessPrivateFileAsync(FileAssetRecord record, Guid actorId, CancellationToken cancellationToken)
    {
        if (record.OwnerUserId.HasValue && record.OwnerUserId.Value == actorId)
        {
            return true;
        }

        if (!record.HotelId.HasValue || _identityAccess is null)
        {
            return false;
        }

        return await _identityAccess.HasHotelAccessAsync(actorId, record.HotelId.Value, cancellationToken);
    }

    public FileAssetUploadPolicyResult ValidateUpload(string fileCategory, string fileName, string? contentType, long fileSizeBytes)
    {
        if (!Policies.TryGetValue(fileCategory, out var policy))
        {
            return Denied(fileCategory, "File category is not supported.");
        }

        var extension = Path.GetExtension(fileName ?? string.Empty);
        if (string.IsNullOrWhiteSpace(extension) || !policy.Extensions.Contains(extension))
        {
            return Denied(fileCategory, "File extension is not allowed.");
        }

        if (string.IsNullOrWhiteSpace(contentType) || !policy.ContentTypes.Contains(contentType))
        {
            return Denied(fileCategory, "File content type is not allowed.");
        }

        if (fileSizeBytes <= 0 || fileSizeBytes > policy.MaxSizeBytes)
        {
            return Denied(fileCategory, "File size exceeds the allowed limit.");
        }

        return new FileAssetUploadPolicyResult
        {
            FileCategory = fileCategory,
            Visibility = policy.Visibility,
            IsAllowed = true
        };
    }

    public string BuildSecureDownloadUrl(Guid fileAssetId, string fileCategory) =>
        $"/api/v1/file-assets/{fileAssetId}/download?category={Uri.EscapeDataString(fileCategory)}";

    private static PagedResponse<FileAssetDto> ToPaged(PagedResult<FileAssetRecord> result, bool includeDownloadUrl) => new()
    {
        Items = result.Items.Select(row => Map(row, includeDownloadUrl)).ToList(),
        TotalCount = result.TotalCount,
        PageNumber = result.PageNumber,
        PageSize = result.PageSize
    };

    private static FileAssetDto Map(FileAssetRecord record, bool includeDownloadUrl) => new()
    {
        Id = record.Id,
        HotelId = record.HotelId,
        RelatedEntityName = record.RelatedEntityName,
        RelatedEntityId = record.RelatedEntityId,
        FileCategory = record.FileCategory,
        Visibility = record.Visibility,
        OriginalFileName = record.OriginalFileName,
        ContentType = record.ContentType,
        Extension = record.Extension,
        FileSizeBytes = record.FileSizeBytes,
        DownloadUrl = includeDownloadUrl ? $"/api/v1/file-assets/{record.Id}/download" : null,
        ScanStatus = record.ScanStatus,
        Status = record.Status,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static FileAssetUploadPolicyResult Denied(string fileCategory, string message) => new()
    {
        FileCategory = fileCategory,
        IsAllowed = false,
        Message = message
    };

    private static Dictionary<string, string[]> Error(string field, string message) => new() { [field] = [message] };
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;

    private sealed record FilePolicy(string Visibility, long MaxSizeBytes, HashSet<string> Extensions, HashSet<string> ContentTypes)
    {
        public FilePolicy(string visibility, long maxSizeBytes, string[] extensions, string[] contentTypes)
            : this(visibility, maxSizeBytes, new HashSet<string>(extensions, StringComparer.OrdinalIgnoreCase), new HashSet<string>(contentTypes, StringComparer.OrdinalIgnoreCase))
        {
        }
    }
}

public sealed class ProductionReadinessForbiddenException : Exception
{
    public ProductionReadinessForbiddenException(string message) : base(message)
    {
    }
}
