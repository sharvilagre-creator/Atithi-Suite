using System.Text.Json;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerDocumentServiceTests
{
    private static readonly Guid ActorUserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid BookingId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid HotelId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid DocumentId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public async Task UploadIdProofAsync_StoresPrivatePendingVerificationDocumentWithMaskedDisplay()
    {
        var context = TestContext.Create();

        var result = await context.Service.UploadIdProofAsync(ValidUpload(), ActorUserId);

        Assert.Equal(DocumentId, result.DocumentId);
        Assert.Equal("PendingVerification", result.Status);
        Assert.Equal("Passport ending 4321", result.DisplayName);
        Assert.Equal("GuestIdProof", context.FileAssets.LastCategory);
        Assert.Equal("Private", context.FileAssets.LastVisibility);
        Assert.Equal(1, context.Repository.AddCallCount);
        Assert.Equal("A1234567894321", context.Repository.LastCommand?.DocumentNumber);
        Assert.Null(context.Repository.LastCommand?.FileUrl);
        Assert.StartsWith($"private/customer-documents/{BookingId:N}/", context.Repository.LastCommand?.FileStoragePath);
        Assert.Equal("application/pdf", context.Repository.LastCommand?.ContentType);
        Assert.Equal(1024, context.Repository.LastCommand?.FileSizeInBytes);
    }

    [Fact]
    public async Task UploadIdProofAsync_RejectsInvalidFileTypeSizeSignatureAndPolicy()
    {
        var context = TestContext.Create();

        await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            context.Service.UploadIdProofAsync(ValidUpload(fileName: "guest.exe", contentType: "application/x-msdownload"), ActorUserId));

        await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            context.Service.UploadIdProofAsync(ValidUpload(fileSize: 6 * 1024 * 1024, maxBytes: 5 * 1024 * 1024), ActorUserId));

        await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            context.Service.UploadIdProofAsync(ValidUpload(signatureMatches: false), ActorUserId));

        context = TestContext.Create();
        context.FileAssets.IsAllowed = false;
        context.FileAssets.Message = "File failed private storage policy.";

        var policy = await Assert.ThrowsAsync<CustomerApiValidationException>(() =>
            context.Service.UploadIdProofAsync(ValidUpload(), ActorUserId));

        Assert.Contains("policy", policy.Errors["file"][0], StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, context.Repository.AddCallCount);
    }

    [Fact]
    public async Task UploadIdProofAsync_DeniesNonOwnedAndCheckedOutBookingsBeforeStorage()
    {
        var context = TestContext.Create();
        context.Repository.Booking = null;

        await Assert.ThrowsAsync<CustomerApiNotFoundException>(() =>
            context.Service.UploadIdProofAsync(ValidUpload(), ActorUserId));
        Assert.Equal(0, context.Repository.AddCallCount);

        context = TestContext.Create();
        context.Repository.Booking!.BookingStatus = "CheckedOut";

        await Assert.ThrowsAsync<CustomerApiConflictException>(() =>
            context.Service.UploadIdProofAsync(ValidUpload(), ActorUserId));
        Assert.Equal(0, context.Repository.AddCallCount);
    }

    [Fact]
    public async Task DeleteDocumentAsync_DeletesPendingOwnedDocumentAndTreatsVerifiedOrMissingAsNotFound()
    {
        var context = TestContext.Create();

        await context.Service.DeleteDocumentAsync(BookingId, DocumentId, ActorUserId);

        Assert.Equal(BookingId, context.Repository.LastDeleteBookingId);
        Assert.Equal(DocumentId, context.Repository.LastDeleteDocumentId);

        context.Repository.DeleteResult = false;
        await Assert.ThrowsAsync<CustomerApiNotFoundException>(() =>
            context.Service.DeleteDocumentAsync(BookingId, DocumentId, ActorUserId));
    }

    [Fact]
    public async Task UploadIdProofAsync_ReplaysCompletedIdempotencyAndRejectsHashConflict()
    {
        var replay = new CustomerIdProofUploadResponse
        {
            DocumentId = DocumentId,
            BookingId = BookingId,
            DocumentType = "Passport",
            DisplayName = "Passport ending 4321",
            Status = "PendingVerification",
            UploadedOnUtc = DateTime.UtcNow
        };
        var context = TestContext.Create(new RecordingProductionReadinessRepository
        {
            TryCreateResult = new IdempotencyRecord
            {
                Scope = $"customer:{ActorUserId:N}:booking-{BookingId:N}-document-upload",
                IdempotencyKey = "upload-key",
                Status = "Succeeded",
                ResponseJson = JsonSerializer.Serialize(replay, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                WasCreated = false
            }
        });

        var result = await context.Service.UploadIdProofAsync(ValidUpload(idempotencyKey: "upload-key"), ActorUserId);

        Assert.Equal(DocumentId, result.DocumentId);
        Assert.Equal(0, context.Repository.AddCallCount);

        context = TestContext.Create(new RecordingProductionReadinessRepository
        {
            TryCreateResult = new IdempotencyRecord
            {
                Scope = $"customer:{ActorUserId:N}:booking-{BookingId:N}-document-upload",
                IdempotencyKey = "upload-key",
                Status = "Succeeded",
                RequestHash = "different",
                ResponseJson = JsonSerializer.Serialize(replay, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                WasCreated = false
            }
        });

        await Assert.ThrowsAsync<CustomerApiConflictException>(() =>
            context.Service.UploadIdProofAsync(ValidUpload(idempotencyKey: "upload-key"), ActorUserId));
        Assert.Equal(0, context.Repository.AddCallCount);
    }

    private static CustomerIdProofUploadCommand ValidUpload(
        string fileName = "guest.pdf",
        string contentType = "application/pdf",
        long fileSize = 1024,
        long maxBytes = 5 * 1024 * 1024,
        bool signatureMatches = true,
        string? idempotencyKey = null) => new()
    {
        BookingId = BookingId,
        DocumentTypeId = 1,
        DocumentNumber = "A1234567894321",
        IssuingCountry = "IN",
        FileName = fileName,
        ContentType = contentType,
        FileSizeInBytes = fileSize,
        MaxFileSizeBytes = maxBytes,
        FileSignatureMatchesContentType = signatureMatches,
        IdempotencyKey = idempotencyKey
    };

    private sealed class TestContext
    {
        public required CustomerDocumentService Service { get; init; }
        public required RecordingCustomerDocumentRepository Repository { get; init; }
        public required RecordingFileAssetService FileAssets { get; init; }

        public static TestContext Create(IProductionReadinessRepository? idempotency = null)
        {
            var repository = new RecordingCustomerDocumentRepository();
            var fileAssets = new RecordingFileAssetService();
            return new TestContext
            {
                Service = new CustomerDocumentService(repository, new FixedScopeService(), fileAssets, idempotency),
                Repository = repository,
                FileAssets = fileAssets
            };
        }
    }

    private sealed class FixedScopeService : ICustomerIdentityScopeService
    {
        public Task<CustomerIdentityScopeRecord> ResolveAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CustomerIdentityScopeRecord
            {
                UserId = userId,
                CustomerAccountId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
                CustomerIds = [Guid.Parse("11111111-1111-1111-1111-111111111111")],
                GuestIds = [Guid.Parse("22222222-2222-2222-2222-222222222222")],
                Email = "asha@example.test",
                MobileNumber = "+919876543210"
            });
    }

    private sealed class RecordingCustomerDocumentRepository : ICustomerDocumentRepository
    {
        public int AddCallCount { get; private set; }
        public CustomerGuestDocumentCommand? LastCommand { get; private set; }
        public Guid? LastDeleteBookingId { get; private set; }
        public Guid? LastDeleteDocumentId { get; private set; }
        public bool DeleteResult { get; set; } = true;
        public CustomerDocumentBookingRecord? Booking { get; set; } = new()
        {
            BookingId = BookingId,
            HotelId = HotelId,
            BookingStatus = "Confirmed",
            CheckInDate = new DateOnly(2026, 7, 10),
            CheckoutDate = new DateOnly(2026, 7, 12)
        };

        public Task<CustomerDocumentBookingRecord?> GetDocumentBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) =>
            Task.FromResult(bookingId == BookingId ? Booking : null);

        public Task<CustomerGuestDocumentRecord> AddIdProofAsync(CustomerGuestDocumentCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            AddCallCount++;
            LastCommand = command;
            return Task.FromResult(new CustomerGuestDocumentRecord
            {
                DocumentId = DocumentId,
                BookingId = command.BookingId,
                DocumentType = "Passport",
                MaskedDocumentNumber = "**********4321",
                Status = "PendingVerification",
                UploadedOnUtc = DateTime.UtcNow
            });
        }

        public Task<bool> DeleteDocumentAsync(Guid bookingId, Guid documentId, CustomerIdentityScopeRecord scope, Guid actorUserId, CancellationToken cancellationToken = default)
        {
            LastDeleteBookingId = bookingId;
            LastDeleteDocumentId = documentId;
            return Task.FromResult(DeleteResult);
        }

        public Task<CustomerVoucherRecord?> GetVoucherAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CustomerInvoiceRecord>> GetInvoicesAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerInvoiceRecord?> GetInvoiceAsync(Guid invoiceId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<CustomerReceiptRecord?> GetReceiptAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class RecordingFileAssetService : IFileAssetService
    {
        public string? LastCategory { get; private set; }
        public string LastVisibility { get; set; } = "Private";
        public bool IsAllowed { get; set; } = true;
        public string? Message { get; set; }

        public FileAssetUploadPolicyResult ValidateUpload(string fileCategory, string fileName, string? contentType, long fileSizeBytes)
        {
            LastCategory = fileCategory;
            return new FileAssetUploadPolicyResult
            {
                FileCategory = fileCategory,
                Visibility = LastVisibility,
                IsAllowed = IsAllowed,
                Message = Message
            };
        }

        public string BuildSecureDownloadUrl(Guid fileAssetId, string fileCategory) => throw new NotSupportedException();
        public Task<PagedResponse<FileAssetDto>> ListPublicAssetsAsync(FileAssetListQueryDto query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResponse<FileAssetDto>> ListPrivateAssetsAsync(FileAssetListQueryDto query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FileAssetDownloadDto> GetDownloadAsync(Guid id, Guid actorId, Guid? hotelId, bool isAdmin, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class RecordingProductionReadinessRepository : IProductionReadinessRepository
    {
        public IdempotencyRecord? TryCreateResult { get; set; }
        public Task<IdempotencyRecord?> TryCreateIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) => Task.FromResult(TryCreateResult);
        public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(string scope, string idempotencyKey, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<IdempotencyRecord?> CompleteIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<IdempotencyRecord?> FailIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);

        public Task<Guid> InsertApiErrorLogAsync(ApiErrorLogRecord record, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<ApiErrorLogRecord>> ListApiErrorLogsAsync(ApiErrorLogQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ApiErrorLogRecord?> GetApiErrorLogAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Guid> InsertSupportOperationAsync(SupportOperationLogRecord record, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<SupportOperationLogRecord>> ListSupportOperationsAsync(PagedQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<DatabaseCleanupResult> RunDatabaseCleanupAsync(DatabaseCleanupCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<FileAssetRecord>> ListFileAssetsAsync(FileAssetQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FileAssetRecord?> GetFileAssetAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ReadinessChecklistRunRecord>> ListReadinessChecklistRunsAsync(ReadinessChecklistRunQuery query, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ReadinessChecklistItemRecord>> ListReadinessChecklistItemsAsync(Guid runId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReadinessChecklistRunRecord?> CreateReadinessChecklistRunAsync(ReadinessChecklistCreateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReadinessChecklistItemRecord?> UpdateReadinessChecklistItemAsync(ReadinessChecklistItemUpdateCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReadinessChecklistRunRecord?> ApproveReadinessChecklistRunAsync(ReadinessChecklistApprovalCommand command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
