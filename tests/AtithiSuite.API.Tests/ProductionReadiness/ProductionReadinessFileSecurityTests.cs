using AtithiSuite.Application.Services;
using AtithiSuite.Application.Validators.Hotel;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessFileSecurityTests
{
    [Theory]
    [InlineData("id.exe", "application/pdf", 1024, true)]
    [InlineData("id.pdf", "application/x-msdownload", 1024, true)]
    [InlineData("id.pdf", "application/pdf", 6 * 1024 * 1024, true)]
    [InlineData("id.pdf", "application/pdf", 1024, false)]
    public async Task Customer_id_proof_upload_rejects_unsafe_files(string fileName, string contentType, long sizeBytes, bool signatureMatches)
    {
        var service = new CustomerDocumentService(new ThrowingDocumentRepository(), new LinkedCustomerScopeService());

        var ex = await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            service.UploadIdProofAsync(new CustomerIdProofUploadCommand
            {
                BookingId = Guid.NewGuid(),
                DocumentTypeId = 1,
                DocumentNumber = "DOC123",
                FileName = fileName,
                ContentType = contentType,
                FileSizeInBytes = sizeBytes,
                MaxFileSizeBytes = 5 * 1024 * 1024,
                FileSignatureMatchesContentType = signatureMatches
            }, Guid.NewGuid()));

        Assert.Contains("file", ex.Errors.Keys);
    }

    [Fact]
    public void Hotel_media_validator_rejects_unsafe_content_type_and_size()
    {
        var validator = new HotelMediaUploadValidator();

        var result = validator.Validate(new HotelMediaUploadRequest
        {
            AssetType = "gallery",
            FileName = "room.jpg",
            ContentType = "application/x-msdownload",
            FileSizeInBytes = 6 * 1024 * 1024
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(HotelMediaUploadRequest.ContentType));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(HotelMediaUploadRequest.FileSizeInBytes));
    }

    [Fact]
    public void File_asset_policy_classifies_public_and_private_assets()
    {
        var service = new FileAssetService(new EmptyProductionReadinessRepository());

        var publicAsset = service.ValidateUpload("RoomPhoto", "room.webp", "image/webp", 1024);
        var privateAsset = service.ValidateUpload("GuestIdProof", "guest.pdf", "application/pdf", 1024);
        var rejected = service.ValidateUpload("GuestIdProof", "guest.exe", "application/x-msdownload", 1024);

        Assert.True(publicAsset.IsAllowed);
        Assert.Equal("Public", publicAsset.Visibility);
        Assert.True(privateAsset.IsAllowed);
        Assert.Equal("Private", privateAsset.Visibility);
        Assert.False(rejected.IsAllowed);
    }

    [Fact]
    public async Task Private_file_download_ignores_caller_supplied_hotel_scope()
    {
        var hotelId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var actorId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var fileId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var repository = new EmptyProductionReadinessRepository
        {
            FileAsset = PrivateFile(fileId, hotelId)
        };
        var service = new FileAssetService(repository);

        await Assert.ThrowsAsync<ProductionReadinessForbiddenException>(() =>
            service.GetDownloadAsync(fileId, actorId, hotelId, isAdmin: false));
    }

    [Fact]
    public async Task Private_file_download_allows_matching_owner_user()
    {
        var actorId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var fileId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var repository = new EmptyProductionReadinessRepository
        {
            FileAsset = PrivateFile(fileId, hotelId: null, ownerUserId: actorId)
        };
        var service = new FileAssetService(repository);

        var result = await service.GetDownloadAsync(fileId, actorId, hotelId: null, isAdmin: false);

        Assert.Equal(fileId, result.Id);
        Assert.Equal("Private", result.Visibility);
    }

    [Fact]
    public void File_asset_endpoints_keep_private_files_authorized()
    {
        var controller = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.API", "Controllers", "FileAssetsController.cs"));
        var service = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.Application", "Services", "FileAssetService.cs"));
        var customerDocuments = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.Application", "Services", "CustomerDocumentService.cs"));
        var checkout = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.Application", "Services", "CheckoutService.cs"));
        var payments = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.Application", "Services", "BookingPaymentService.cs"));

        Assert.Contains("public/file-assets", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("file-assets/{id:guid}/download", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[Authorize]", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("GuestIdProof", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RegistrationCard", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PaymentDocument", service, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IFileAssetService", customerDocuments, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IFileAssetService", checkout, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IFileAssetService", payments, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class LinkedCustomerScopeService : ICustomerIdentityScopeService
    {
        public Task<CustomerIdentityScopeRecord> ResolveAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CustomerIdentityScopeRecord
            {
                UserId = userId,
                CustomerIds = [Guid.NewGuid()]
            });
    }

    private sealed class ThrowingDocumentRepository : ICustomerDocumentRepository
    {
        public Task<CustomerVoucherRecord?> GetVoucherAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CustomerInvoiceRecord>> GetInvoicesAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerInvoiceRecord?> GetInvoiceAsync(Guid invoiceId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerReceiptRecord?> GetReceiptAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerGuestDocumentRecord> AddIdProofAsync(CustomerGuestDocumentCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class EmptyProductionReadinessRepository : IProductionReadinessRepository
    {
        public FileAssetRecord? FileAsset { get; set; }

        public Task<Guid> InsertApiErrorLogAsync(ApiErrorLogRecord record, CancellationToken cancellationToken = default) => Task.FromResult(Guid.NewGuid());
        public Task<PagedResult<ApiErrorLogRecord>> ListApiErrorLogsAsync(ApiErrorLogQuery query, CancellationToken cancellationToken = default) => Task.FromResult(new PagedResult<ApiErrorLogRecord>());
        public Task<ApiErrorLogRecord?> GetApiErrorLogAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<ApiErrorLogRecord?>(null);
        public Task<Guid> InsertSupportOperationAsync(SupportOperationLogRecord record, CancellationToken cancellationToken = default) => Task.FromResult(Guid.NewGuid());
        public Task<PagedResult<SupportOperationLogRecord>> ListSupportOperationsAsync(PagedQuery query, CancellationToken cancellationToken = default) => Task.FromResult(new PagedResult<SupportOperationLogRecord>());
        public Task<IdempotencyRecord?> TryCreateIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(record);
        public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(string scope, string idempotencyKey, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<IdempotencyRecord?> CompleteIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<IdempotencyRecord?> FailIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<DatabaseCleanupResult> RunDatabaseCleanupAsync(DatabaseCleanupCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new DatabaseCleanupResult());
        public Task<PagedResult<FileAssetRecord>> ListFileAssetsAsync(FileAssetQuery query, CancellationToken cancellationToken = default) => Task.FromResult(new PagedResult<FileAssetRecord>());
        public Task<FileAssetRecord?> GetFileAssetAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(FileAsset?.Id == id ? FileAsset : null);
        public Task<IReadOnlyList<ReadinessChecklistRunRecord>> ListReadinessChecklistRunsAsync(ReadinessChecklistRunQuery query, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ReadinessChecklistRunRecord>>([]);
        public Task<IReadOnlyList<ReadinessChecklistItemRecord>> ListReadinessChecklistItemsAsync(Guid runId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ReadinessChecklistItemRecord>>([]);
        public Task<ReadinessChecklistRunRecord?> CreateReadinessChecklistRunAsync(ReadinessChecklistCreateCommand command, CancellationToken cancellationToken = default) => Task.FromResult<ReadinessChecklistRunRecord?>(null);
        public Task<ReadinessChecklistItemRecord?> UpdateReadinessChecklistItemAsync(ReadinessChecklistItemUpdateCommand command, CancellationToken cancellationToken = default) => Task.FromResult<ReadinessChecklistItemRecord?>(null);
        public Task<ReadinessChecklistRunRecord?> ApproveReadinessChecklistRunAsync(ReadinessChecklistApprovalCommand command, CancellationToken cancellationToken = default) => Task.FromResult<ReadinessChecklistRunRecord?>(null);
    }

    private static FileAssetRecord PrivateFile(Guid id, Guid? hotelId, Guid? ownerUserId = null) => new()
    {
        Id = id,
        HotelId = hotelId,
        OwnerUserId = ownerUserId,
        FileCategory = "GuestIdProof",
        Visibility = "Private",
        OriginalFileName = "guest.pdf",
        ContentType = "application/pdf",
        Extension = ".pdf",
        FileSizeBytes = 1024,
        StoragePath = "private/guest.pdf",
        ScanStatus = "Clean",
        Status = "Active",
        CreatedOnUtc = DateTime.UtcNow
    };
}
