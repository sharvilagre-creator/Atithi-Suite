using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerDocumentEndpointsTests : IClassFixture<AtithiSuiteApiFactory>
{
    private static readonly Guid DocumentId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly Guid InvoiceId = Guid.Parse("22222222-3333-4444-5555-666666666666");
    private static readonly Guid PaymentId = Guid.Parse("33333333-4444-5555-6666-777777777777");

    private readonly AtithiSuiteApiFactory _factory;

    public CustomerDocumentEndpointsTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task OwnedDocumentMetadataEndpoints_ReturnVoucherDocumentsInvoiceAndReceiptData()
    {
        var repository = new OwnerScopedDocumentRepository();
        var fileAssets = new RecordingFileAssetService();
        using var factory = WithDocumentDependencies(repository, fileAssets);
        var client = factory.CreateClient().WithCustomerIdentity();

        var voucher = await client.GetAsync($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/voucher");
        var documents = await client.GetAsync($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/documents");
        var invoices = await client.GetAsync($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/invoices");
        var latestInvoice = await client.GetAsync($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/invoice");
        var invoice = await client.GetAsync($"/api/v1/customer/invoices/{InvoiceId}");
        var receipts = await client.GetAsync($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/receipts");
        var receipt = await client.GetAsync($"/api/v1/customer/payments/{PaymentId}/receipt");

        Assert.Equal(HttpStatusCode.OK, voucher.StatusCode);
        Assert.Equal(HttpStatusCode.OK, documents.StatusCode);
        Assert.Equal(HttpStatusCode.OK, invoices.StatusCode);
        Assert.Equal(HttpStatusCode.OK, latestInvoice.StatusCode);
        Assert.Equal(HttpStatusCode.OK, invoice.StatusCode);
        Assert.Equal(HttpStatusCode.OK, receipts.StatusCode);
        Assert.Equal(HttpStatusCode.OK, receipt.StatusCode);

        var voucherJson = await ReadDataJsonAsync(voucher);
        Assert.Equal("Voucher", voucherJson.GetProperty("documentType").GetString());
        Assert.Equal($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/voucher", voucherJson.GetProperty("downloadUrl").GetString());

        var documentsJson = await ReadDataJsonAsync(documents);
        Assert.Equal(4, documentsJson.GetArrayLength());
        Assert.Contains(documentsJson.EnumerateArray(), item => item.GetProperty("documentType").GetString() == "IdProof");
        Assert.Contains(documentsJson.EnumerateArray(), item => item.GetProperty("documentType").GetString() == "Invoice");
        Assert.Contains(documentsJson.EnumerateArray(), item => item.GetProperty("documentType").GetString() == "Receipt");

        var invoiceJson = await ReadDataJsonAsync(invoice);
        Assert.Equal("INV-WEB-1001", invoiceJson.GetProperty("invoiceNumber").GetString());
        Assert.Equal($"/api/v1/customer/invoices/{InvoiceId}/download", invoiceJson.GetProperty("downloadUrl").GetString());

        var receiptJson = await ReadDataJsonAsync(receipt);
        Assert.Equal("RCT-WEB-1001", receiptJson.GetProperty("receiptNumber").GetString());
        Assert.Equal($"/api/v1/customer/payments/{PaymentId}/receipt/download", receiptJson.GetProperty("downloadUrl").GetString());

        Assert.Equal(CustomerApiTestData.CustomerUserId, repository.LastScope?.UserId);
        Assert.Empty(fileAssets.DownloadRequests);
    }

    [Fact]
    public async Task DownloadEndpoints_ReturnSignedUrlsAfterOwnerAuthorizationAndPrivateNoStoreHeaders()
    {
        var repository = new OwnerScopedDocumentRepository();
        var fileAssets = new RecordingFileAssetService();
        using var factory = WithDocumentDependencies(repository, fileAssets);
        var client = factory.CreateClient().WithCustomerIdentity();

        var invoiceDownload = await client.GetAsync($"/api/v1/customer/invoices/{InvoiceId}/download");
        var receiptDownload = await client.GetAsync($"/api/v1/customer/payments/{PaymentId}/receipt/download");

        Assert.Equal(HttpStatusCode.OK, invoiceDownload.StatusCode);
        Assert.Equal(HttpStatusCode.OK, receiptDownload.StatusCode);
        AssertPrivateNoStore(invoiceDownload);
        AssertPrivateNoStore(receiptDownload);

        var invoiceJson = await ReadDataJsonAsync(invoiceDownload);
        var receiptJson = await ReadDataJsonAsync(receiptDownload);
        Assert.Equal($"https://files.example.test/private/Invoice/{InvoiceId}?sig=test", invoiceJson.GetProperty("downloadUrl").GetString());
        Assert.Equal($"https://files.example.test/private/Receipt/{PaymentId}?sig=test", receiptJson.GetProperty("downloadUrl").GetString());
        Assert.Contains(fileAssets.DownloadRequests, request => request.FileAssetId == InvoiceId && request.FileCategory == "Invoice");
        Assert.Contains(fileAssets.DownloadRequests, request => request.FileAssetId == PaymentId && request.FileCategory == "Receipt");
    }

    [Fact]
    public async Task DownloadEndpoints_DenyNonCustomerBeforeSignedUrlGeneration()
    {
        var repository = new OwnerScopedDocumentRepository();
        var fileAssets = new RecordingFileAssetService();
        using var factory = WithDocumentDependencies(repository, fileAssets);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Admin");

        var response = await client.GetAsync($"/api/v1/customer/invoices/{InvoiceId}/download");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(repository.LastScope);
        Assert.Empty(fileAssets.DownloadRequests);
    }

    [Fact]
    public async Task NonOwnedDocumentEndpoints_ReturnNotFoundWithoutBuildingSignedUrlsOrLeakingIds()
    {
        var repository = new OwnerScopedDocumentRepository();
        var fileAssets = new RecordingFileAssetService();
        using var factory = WithDocumentDependencies(repository, fileAssets);
        var client = factory.CreateClient().WithNonOwnerCustomerIdentity();

        var voucher = await client.GetAsync($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/voucher");
        var documents = await client.GetAsync($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/documents");
        var invoiceDownload = await client.GetAsync($"/api/v1/customer/invoices/{InvoiceId}/download");
        var receiptDownload = await client.GetAsync($"/api/v1/customer/payments/{PaymentId}/receipt/download");

        await AssertNotFoundWithoutLeakAsync(voucher, CustomerApiTestData.BookingId.ToString(), InvoiceId.ToString(), PaymentId.ToString());
        await AssertNotFoundWithoutLeakAsync(documents, CustomerApiTestData.BookingId.ToString(), InvoiceId.ToString(), PaymentId.ToString());
        await AssertNotFoundWithoutLeakAsync(invoiceDownload, CustomerApiTestData.BookingId.ToString(), InvoiceId.ToString(), PaymentId.ToString());
        await AssertNotFoundWithoutLeakAsync(receiptDownload, CustomerApiTestData.BookingId.ToString(), InvoiceId.ToString(), PaymentId.ToString());
        Assert.Empty(fileAssets.DownloadRequests);
    }

    [Fact]
    public async Task UploadDocument_ValidatesOwnerFilePolicyAndStoresPrivatePendingDocument()
    {
        var repository = new OwnerScopedDocumentRepository();
        var fileAssets = new RecordingFileAssetService();
        using var factory = WithDocumentDependencies(repository, fileAssets);
        var client = factory.CreateClient().WithCustomerIdentity();

        var response = await client.PostAsync(
            $"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/id-proof",
            UploadContent("guest.pdf", "application/pdf", [0x25, 0x50, 0x44, 0x46, 0x2D]));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadDataJsonAsync(response);
        Assert.Equal("PendingVerification", json.GetProperty("status").GetString());
        Assert.Contains("4321", json.GetProperty("displayName").GetString());
        Assert.Equal(1, repository.AddCallCount);
        Assert.Null(repository.LastUpload?.FileUrl);
        Assert.StartsWith($"private/customer-documents/{CustomerApiTestData.BookingId:N}/", repository.LastUpload?.FileStoragePath);
        Assert.Equal("GuestIdProof", fileAssets.LastUploadCategory);
    }

    [Fact]
    public async Task UploadDocument_ReturnsFileAndOwnershipErrorsWithoutMutation()
    {
        var repository = new OwnerScopedDocumentRepository();
        using var factory = WithDocumentDependencies(repository, new RecordingFileAssetService());
        var client = factory.CreateClient().WithCustomerIdentity();

        var unsupported = await client.PostAsync(
            $"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/documents",
            UploadContent("guest.txt", "text/plain", [0x41, 0x42]));
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, unsupported.StatusCode);
        Assert.Equal(0, repository.AddCallCount);

        var oversized = await client.PostAsync(
            $"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/documents",
            UploadContent("guest.pdf", "application/pdf", OversizedPdf()));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, oversized.StatusCode);
        Assert.Equal(0, repository.AddCallCount);

        using var nonOwnerFactory = WithDocumentDependencies(new OwnerScopedDocumentRepository(), new RecordingFileAssetService());
        var nonOwnerClient = nonOwnerFactory.CreateClient().WithNonOwnerCustomerIdentity();
        var nonOwner = await nonOwnerClient.PostAsync(
            $"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/id-proof",
            UploadContent("guest.pdf", "application/pdf", [0x25, 0x50, 0x44, 0x46]));
        Assert.Equal(HttpStatusCode.NotFound, nonOwner.StatusCode);

        repository = new OwnerScopedDocumentRepository { BookingStatus = "CheckedOut" };
        using var checkedOutFactory = WithDocumentDependencies(repository, new RecordingFileAssetService());
        var checkedOutClient = checkedOutFactory.CreateClient().WithCustomerIdentity();
        var checkedOut = await checkedOutClient.PostAsync(
            $"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/id-proof",
            UploadContent("guest.pdf", "application/pdf", [0x25, 0x50, 0x44, 0x46]));
        Assert.Equal(HttpStatusCode.Conflict, checkedOut.StatusCode);
        Assert.Equal(0, repository.AddCallCount);
    }

    [Fact]
    public async Task DeleteDocument_DeletesOnlyOwnedPendingDocuments()
    {
        var repository = new OwnerScopedDocumentRepository();
        using var factory = WithDocumentDependencies(repository, new RecordingFileAssetService());
        var client = factory.CreateClient().WithCustomerIdentity();

        var deleted = await client.DeleteAsync($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/documents/{DocumentId}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(DocumentId, repository.LastDeletedDocumentId);

        repository.DeleteResult = false;
        var verifiedOrMissing = await client.DeleteAsync($"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/documents/{DocumentId}");

        Assert.Equal(HttpStatusCode.NotFound, verifiedOrMissing.StatusCode);
    }

    [Fact]
    public async Task UploadDocument_ReplaysIdempotentResponseAndRejectsConflictingReplay()
    {
        var replay = new CustomerIdProofUploadResponse
        {
            DocumentId = DocumentId,
            BookingId = CustomerApiTestData.BookingId,
            DocumentType = "Passport",
            DisplayName = "Passport ending 4321",
            Status = "PendingVerification",
            UploadedOnUtc = DateTime.UtcNow
        };
        var idempotency = new RecordingProductionReadinessRepository
        {
            TryCreateResult = new IdempotencyRecord
            {
                Scope = $"customer:{CustomerApiTestData.CustomerUserId:N}:booking-{CustomerApiTestData.BookingId:N}-document-upload",
                IdempotencyKey = "upload-key",
                Status = "Succeeded",
                ResponseJson = JsonSerializer.Serialize(replay, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                WasCreated = false
            }
        };
        var repository = new OwnerScopedDocumentRepository();
        using var factory = WithDocumentDependencies(repository, new RecordingFileAssetService(), idempotency);
        var client = factory.CreateClient().WithCustomerIdentity();

        var response = await PostUploadWithKeyAsync(client, "upload-key");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, repository.AddCallCount);

        idempotency = new RecordingProductionReadinessRepository
        {
            TryCreateResult = new IdempotencyRecord
            {
                Scope = $"customer:{CustomerApiTestData.CustomerUserId:N}:booking-{CustomerApiTestData.BookingId:N}-document-upload",
                IdempotencyKey = "upload-key",
                Status = "Succeeded",
                RequestHash = "different",
                ResponseJson = JsonSerializer.Serialize(replay, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                WasCreated = false
            }
        };
        using var conflictFactory = WithDocumentDependencies(new OwnerScopedDocumentRepository(), new RecordingFileAssetService(), idempotency);
        var conflictClient = conflictFactory.CreateClient().WithCustomerIdentity();

        var conflict = await PostUploadWithKeyAsync(conflictClient, "upload-key");

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
    }

    private WebApplicationFactory<Program> WithDocumentDependencies(
        OwnerScopedDocumentRepository repository,
        RecordingFileAssetService fileAssets,
        IProductionReadinessRepository? idempotency = null) =>
        _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICustomerDocumentRepository>();
                services.RemoveAll<ICustomerIdentityScopeService>();
                services.RemoveAll<IFileAssetService>();
                services.RemoveAll<IProductionReadinessRepository>();
                services.AddSingleton<ICustomerDocumentRepository>(repository);
                services.AddSingleton<ICustomerIdentityScopeService, FixedCustomerIdentityScopeService>();
                services.AddSingleton<IFileAssetService>(fileAssets);
                services.AddSingleton(idempotency ?? new RecordingProductionReadinessRepository());
            });
        });

    private static Task<HttpResponseMessage> PostUploadWithKeyAsync(HttpClient client, string idempotencyKey)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/customer/bookings/{CustomerApiTestData.BookingId}/id-proof")
        {
            Content = UploadContent("guest.pdf", "application/pdf", [0x25, 0x50, 0x44, 0x46])
        };
        message.Headers.Add("Idempotency-Key", idempotencyKey);
        return client.SendAsync(message);
    }

    private static MultipartFormDataContent UploadContent(string fileName, string contentType, byte[] bytes)
    {
        var content = new MultipartFormDataContent();
        content.Add(new StringContent("1"), "documentTypeId");
        content.Add(new StringContent("A1234567894321"), "documentNumber");
        content.Add(new StringContent("IN"), "issuingCountry");
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(file, "file", fileName);
        return content;
    }

    private static byte[] OversizedPdf()
    {
        var bytes = new byte[(5 * 1024 * 1024) + 1];
        bytes[0] = 0x25;
        bytes[1] = 0x50;
        bytes[2] = 0x44;
        bytes[3] = 0x46;
        return bytes;
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static async Task<JsonElement> ReadDataJsonAsync(HttpResponseMessage response)
    {
        var json = await ReadJsonAsync(response);
        Assert.True(json.GetProperty("success").GetBoolean());
        return json.GetProperty("data").Clone();
    }

    private static void AssertPrivateNoStore(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues("Cache-Control", out var cacheValues));
        var cacheControl = string.Join(",", cacheValues);
        Assert.Contains("private", cacheControl, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("no-store", cacheControl, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("max-age=0", cacheControl, StringComparison.OrdinalIgnoreCase);
        Assert.True(response.Headers.TryGetValues("Pragma", out var pragmaValues));
        Assert.Contains("no-cache", string.Join(",", pragmaValues), StringComparison.OrdinalIgnoreCase);
    }

    private static async Task AssertNotFoundWithoutLeakAsync(HttpResponseMessage response, params string[] leakedValues)
    {
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var json = await ReadJsonAsync(response);
        var message = json.GetProperty("message").GetString() ?? string.Empty;
        Assert.Contains("not found", message, StringComparison.OrdinalIgnoreCase);
        foreach (var leakedValue in leakedValues)
        {
            Assert.DoesNotContain(leakedValue, message, StringComparison.OrdinalIgnoreCase);
        }
    }

    private sealed class FixedCustomerIdentityScopeService : ICustomerIdentityScopeService
    {
        public Task<CustomerIdentityScopeRecord> ResolveAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CustomerIdentityScopeRecord
            {
                UserId = userId,
                CustomerAccountId = userId == CustomerApiTestData.CustomerUserId
                    ? CustomerApiTestData.CustomerAccountId
                    : CustomerApiTestData.NonOwnerCustomerAccountId,
                CustomerIds =
                [
                    userId == CustomerApiTestData.CustomerUserId
                        ? CustomerApiTestData.CustomerId
                        : CustomerApiTestData.NonOwnerCustomerId
                ],
                GuestIds =
                [
                    userId == CustomerApiTestData.CustomerUserId
                        ? CustomerApiTestData.GuestId
                        : CustomerApiTestData.NonOwnerGuestId
                ],
                Email = userId == CustomerApiTestData.CustomerUserId ? "asha@example.test" : "neel@example.test",
                MobileNumber = userId == CustomerApiTestData.CustomerUserId ? "+919876543210" : "+919812345678"
            });
    }

    private sealed class OwnerScopedDocumentRepository : ICustomerDocumentRepository
    {
        public CustomerIdentityScopeRecord? LastScope { get; private set; }
        public int AddCallCount { get; private set; }
        public string BookingStatus { get; set; } = "Confirmed";
        public bool DeleteResult { get; set; } = true;
        public CustomerGuestDocumentCommand? LastUpload { get; private set; }
        public Guid? LastDeletedDocumentId { get; private set; }

        public Task<CustomerDocumentBookingRecord?> GetDocumentBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastScope = scope;
            return Task.FromResult(IsOwner(scope) && bookingId == CustomerApiTestData.BookingId
                ? new CustomerDocumentBookingRecord
                {
                    BookingId = bookingId,
                    HotelId = CustomerApiTestData.PublicHotelId,
                    CustomerId = CustomerApiTestData.CustomerId,
                    PrimaryGuestId = CustomerApiTestData.GuestId,
                    BookingStatus = BookingStatus,
                    CheckInDate = CustomerApiTestData.PublicCheckIn,
                    CheckoutDate = CustomerApiTestData.PublicCheckout
                }
                : null);
        }

        public Task<CustomerVoucherRecord?> GetVoucherAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastScope = scope;
            return Task.FromResult(IsOwner(scope) && bookingId == CustomerApiTestData.BookingId
                ? new CustomerVoucherRecord
                {
                    BookingId = bookingId,
                    BookingNumber = CustomerApiTestData.BookingNumber,
                    DisplayName = "Booking voucher",
                    Status = "Available"
                }
                : null);
        }

        public Task<IReadOnlyList<CustomerDocumentRecord>> GetDocumentsAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastScope = scope;
            return Task.FromResult<IReadOnlyList<CustomerDocumentRecord>>(IsOwner(scope) && bookingId == CustomerApiTestData.BookingId
                ? [
                    new CustomerDocumentRecord
                    {
                        DocumentId = DocumentId,
                        BookingId = bookingId,
                        DocumentType = "IdProof",
                        DisplayName = "ID proof ending 4321",
                        Status = "PendingVerification",
                        UploadedOnUtc = new DateTime(2026, 7, 1, 9, 0, 0, DateTimeKind.Utc),
                        DownloadUrl = $"/api/v1/customer/bookings/{bookingId}/documents/{DocumentId}"
                    }
                ]
                : []);
        }

        public Task<IReadOnlyList<CustomerInvoiceRecord>> GetInvoicesAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastScope = scope;
            return Task.FromResult<IReadOnlyList<CustomerInvoiceRecord>>(IsOwner(scope) && bookingId == CustomerApiTestData.BookingId
                ? [Invoice()]
                : []);
        }

        public Task<CustomerInvoiceRecord?> GetLatestInvoiceForBookingAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastScope = scope;
            return Task.FromResult<CustomerInvoiceRecord?>(IsOwner(scope) && bookingId == CustomerApiTestData.BookingId ? Invoice() : null);
        }

        public Task<CustomerInvoiceRecord?> GetInvoiceAsync(Guid invoiceId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastScope = scope;
            return Task.FromResult<CustomerInvoiceRecord?>(IsOwner(scope) && invoiceId == InvoiceId ? Invoice() : null);
        }

        public Task<IReadOnlyList<CustomerReceiptRecord>> GetReceiptsAsync(Guid bookingId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastScope = scope;
            return Task.FromResult<IReadOnlyList<CustomerReceiptRecord>>(IsOwner(scope) && bookingId == CustomerApiTestData.BookingId
                ? [Receipt()]
                : []);
        }

        public Task<CustomerReceiptRecord?> GetReceiptAsync(Guid paymentId, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            LastScope = scope;
            return Task.FromResult<CustomerReceiptRecord?>(IsOwner(scope) && paymentId == PaymentId ? Receipt() : null);
        }

        public Task<CustomerGuestDocumentRecord> AddIdProofAsync(CustomerGuestDocumentCommand command, CustomerIdentityScopeRecord scope, CancellationToken cancellationToken = default)
        {
            AddCallCount++;
            LastUpload = command;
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
            LastScope = scope;
            LastDeletedDocumentId = documentId;
            return Task.FromResult(IsOwner(scope) && bookingId == CustomerApiTestData.BookingId && documentId == DocumentId && DeleteResult);
        }

        private static bool IsOwner(CustomerIdentityScopeRecord scope) =>
            scope.UserId == CustomerApiTestData.CustomerUserId &&
            scope.CustomerIds.Contains(CustomerApiTestData.CustomerId);

        private static CustomerInvoiceRecord Invoice() => new()
        {
            InvoiceId = InvoiceId,
            BookingId = CustomerApiTestData.BookingId,
            InvoiceNumber = "INV-WEB-1001",
            InvoiceDateUtc = new DateTime(2026, 7, 2, 8, 0, 0, DateTimeKind.Utc),
            CurrencyCode = "INR",
            GrandTotalAmount = 4200m,
            PaidAmount = 4200m,
            BalanceAmount = 0m,
            InvoiceStatus = "Issued"
        };

        private static CustomerReceiptRecord Receipt() => new()
        {
            PaymentId = PaymentId,
            BookingId = CustomerApiTestData.BookingId,
            BookingNumber = CustomerApiTestData.BookingNumber,
            ReceiptNumber = "RCT-WEB-1001",
            Amount = 4200m,
            CurrencyCode = "INR",
            PaymentStatus = "Paid",
            PaidOnUtc = new DateTime(2026, 7, 2, 8, 30, 0, DateTimeKind.Utc)
        };
    }

    private sealed class RecordingFileAssetService : IFileAssetService
    {
        public List<(Guid FileAssetId, string FileCategory)> DownloadRequests { get; } = [];
        public string? LastUploadCategory { get; private set; }

        public string BuildSecureDownloadUrl(Guid fileAssetId, string fileCategory)
        {
            DownloadRequests.Add((fileAssetId, fileCategory));
            return $"https://files.example.test/private/{fileCategory}/{fileAssetId}?sig=test";
        }

        public FileAssetUploadPolicyResult ValidateUpload(string fileCategory, string fileName, string? contentType, long fileSizeBytes)
        {
            LastUploadCategory = fileCategory;
            return new FileAssetUploadPolicyResult { FileCategory = fileCategory, Visibility = "Private", IsAllowed = true };
        }

        public Task<PagedResponse<FileAssetDto>> ListPublicAssetsAsync(FileAssetListQueryDto query, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PagedResponse<FileAssetDto>> ListPrivateAssetsAsync(FileAssetListQueryDto query, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<FileAssetDownloadDto> GetDownloadAsync(Guid id, Guid actorId, Guid? hotelId, bool isAdmin, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class RecordingProductionReadinessRepository : IProductionReadinessRepository
    {
        public IdempotencyRecord? TryCreateResult { get; set; }
        public Task<IdempotencyRecord?> TryCreateIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) =>
            Task.FromResult<IdempotencyRecord?>(TryCreateResult ?? new IdempotencyRecord
            {
                Scope = record.Scope,
                IdempotencyKey = record.IdempotencyKey,
                HotelId = record.HotelId,
                RequestHash = record.RequestHash,
                Status = "Processing",
                WasCreated = true
            });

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
