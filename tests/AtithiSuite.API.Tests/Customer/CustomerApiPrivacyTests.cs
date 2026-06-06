using System.Net;
using System.Reflection;
using AtithiSuite.API.Tests.TestSupport;
using AtithiSuite.Application.DTOs.Customer;
using AtithiSuite.Application.DTOs.Payments;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace AtithiSuite.API.Tests.Customer;

public sealed class CustomerApiPrivacyTests : IClassFixture<AtithiSuiteApiFactory>
{
    private readonly AtithiSuiteApiFactory _factory;

    public CustomerApiPrivacyTests(AtithiSuiteApiFactory factory) => _factory = factory;

    [Fact]
    public async Task CustomerEndpoints_DenyAdminTokensAndPersistForbiddenTelemetry()
    {
        var telemetry = new RecordingProductionReadinessRepository();
        using var factory = WithTelemetry(telemetry);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "Admin");

        var response = await client.GetAsync("/api/v1/customer/profile");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains(telemetry.ErrorLogs, log =>
            log.StatusCode == StatusCodes.Status403Forbidden &&
            log.ErrorCode == AtithiSuite.Application.DTOs.SystemAdministration.ProductionErrorCodes.Forbidden &&
            log.RequestPath == "/api/v1/customer/profile");
    }

    [Fact]
    public void CustomerFrontendRoutesAndServices_DoNotCallAdminApis()
    {
        var customerFiles = new[]
        {
            Source("frontend", "src", "app", "core", "services", "customer-booking-api.service.ts"),
            Source("frontend", "src", "app", "core", "services", "customer-profile.service.ts"),
            Source("frontend", "src", "app", "core", "services", "customer-document.service.ts"),
            Source("frontend", "src", "app", "core", "services", "customer-mobile.service.ts"),
            Source("frontend", "src", "app", "core", "services", "luxury-hotel.service.ts"),
            Source("frontend", "src", "app", "core", "services", "review.service.ts")
        }.Concat(CustomerFeatureFiles());

        foreach (var file in customerFiles)
        {
            var source = File.ReadAllText(file);
            Assert.DoesNotContain("/api/v1/admin", source, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("/api/admin", source, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void CustomerFacingDtos_ExposeOnlyMaskedDocumentsAndProviderReferences()
    {
        var responseTypes = new[]
        {
            typeof(PublicHotelSummaryDto),
            typeof(PublicHotelDetailDto),
            typeof(PublicRoomTypeDto),
            typeof(PublicRatePlanDto),
            typeof(CustomerAvailabilitySearchResponse),
            typeof(CustomerAvailabilityOptionDto),
            typeof(CustomerBookingSummaryDto),
            typeof(CustomerBookingDetailDto),
            typeof(CustomerBookingResponse),
            typeof(CustomerDocumentDto),
            typeof(CustomerCancellationQuoteDto),
            typeof(CustomerPaymentSessionDto),
            typeof(CustomerPaymentCheckoutOptionsDto),
            typeof(CustomerPaymentCheckoutPrefillDto),
            typeof(CustomerPaymentHistoryDto),
            typeof(CustomerReceiptDto),
            typeof(CustomerInvoiceDto),
            typeof(CustomerProfileDto),
            typeof(CustomerIdProofUploadResponse),
            typeof(PublicReviewSummaryDto),
            typeof(PublicReviewDto),
            typeof(CustomerCurrentUserDto),
            typeof(CustomerNotificationPreferencesDto),
            typeof(CustomerReviewDto),
            typeof(CustomerNotificationDto),
            typeof(MobileAppConfigDto),
            typeof(MobileDeviceRegistrationResponse),
            typeof(MobileNotificationReadResponse),
            typeof(BookingPaymentStatusDto)
        };
        var forbiddenFragments = new[]
        {
            "Admin",
            "Staff",
            "Internal",
            "Override",
            "RawPayload",
            "ProviderRequestJson",
            "ProviderResponseJson",
            "ProviderSignature",
            "ProviderPaymentId",
            "ProviderOrderId",
            "DocumentNumber",
            "FileStoragePath",
            "FileUrl",
            "Password",
            "Otp",
            "Secret"
        };

        foreach (var property in responseTypes.SelectMany(type => type.GetProperties(BindingFlags.Instance | BindingFlags.Public)))
        {
            Assert.DoesNotContain(forbiddenFragments, fragment => property.Name.Contains(fragment, StringComparison.OrdinalIgnoreCase));
        }

        Assert.NotNull(typeof(CustomerPaymentHistoryDto).GetProperty(nameof(CustomerPaymentHistoryDto.MaskedTransactionReference)));
        Assert.Null(typeof(CustomerPaymentHistoryDto).GetProperty("TransactionReference"));
        Assert.NotNull(typeof(CustomerDocumentDto).GetProperty(nameof(CustomerDocumentDto.DisplayName)));
        Assert.Null(typeof(CustomerDocumentDto).GetProperty("DocumentNumber"));
    }

    [Fact]
    public void OtpAndPaymentSecrets_AreHashedCookieScopedOrExcludedFromCustomerContracts()
    {
        var identityAccess = File.ReadAllText(Source("src", "AtithiSuite.Application", "Services", "IdentityAccessService.cs"));
        var controller = File.ReadAllText(Source("src", "AtithiSuite.API", "Controllers", "CustomerAuthController.cs"));
        var appsettings = File.ReadAllText(Source("src", "AtithiSuite.API", "appsettings.json"));

        Assert.Contains("OtpHash = SecurityTokenHasher.Hash(otp)", identityAccess, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DevelopmentOtp = ReadBool(\"Identity:ExposeDevelopmentSecrets\", false) ? otp : null", identityAccess, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"ExposeDevelopmentSecrets\": false", appsettings, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresOnUtc)", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("return Ok(new { result.AccessToken, result.User })", controller, StringComparison.OrdinalIgnoreCase);

        var paymentDtos = File.ReadAllText(Source("src", "AtithiSuite.Application", "DTOs", "Customer", "CustomerBookingDtos.cs"));
        Assert.DoesNotContain("RawPayload", paymentDtos, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ProviderRequestJson", paymentDtos, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ProviderResponseJson", paymentDtos, StringComparison.OrdinalIgnoreCase);
    }

    private WebApplicationFactory<Program> WithTelemetry(RecordingProductionReadinessRepository telemetry) =>
        _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IProductionReadinessRepository>();
                services.AddSingleton<IProductionReadinessRepository>(telemetry);
            });
        });

    private static IEnumerable<string> CustomerFeatureFiles()
    {
        var featureRoot = Source("frontend", "src", "app", "features");
        foreach (var folder in new[] { "booking", "booking-search", "accommodation", "room-details", "home" })
        {
            var path = Path.Combine(featureRoot, folder);
            if (!Directory.Exists(path))
            {
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(path, "*.ts", SearchOption.AllDirectories))
            {
                yield return file;
            }
        }
    }

    private static string Source(params string[] parts) => Path.Combine([RepoRoot(), .. parts]);

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "atithi-suite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Unable to locate repository root.");
    }

    private sealed class RecordingProductionReadinessRepository : IProductionReadinessRepository
    {
        public List<ApiErrorLogRecord> ErrorLogs { get; } = [];

        public Task<Guid> InsertApiErrorLogAsync(ApiErrorLogRecord record, CancellationToken cancellationToken = default)
        {
            record.Id = record.Id == Guid.Empty ? Guid.NewGuid() : record.Id;
            ErrorLogs.Add(record);
            return Task.FromResult(record.Id);
        }

        public Task<PagedResult<ApiErrorLogRecord>> ListApiErrorLogsAsync(ApiErrorLogQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<ApiErrorLogRecord> { Items = ErrorLogs, TotalCount = ErrorLogs.Count });

        public Task<ApiErrorLogRecord?> GetApiErrorLogAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(ErrorLogs.FirstOrDefault(log => log.Id == id));

        public Task<Guid> InsertSupportOperationAsync(SupportOperationLogRecord record, CancellationToken cancellationToken = default) =>
            Task.FromResult(Guid.NewGuid());

        public Task<PagedResult<SupportOperationLogRecord>> ListSupportOperationsAsync(PagedQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<SupportOperationLogRecord>());

        public Task<IdempotencyRecord?> TryCreateIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) =>
            Task.FromResult<IdempotencyRecord?>(record);

        public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(string scope, string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult<IdempotencyRecord?>(null);

        public Task<IdempotencyRecord?> CompleteIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) =>
            Task.FromResult<IdempotencyRecord?>(null);

        public Task<IdempotencyRecord?> FailIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) =>
            Task.FromResult<IdempotencyRecord?>(null);

        public Task<DatabaseCleanupResult> RunDatabaseCleanupAsync(DatabaseCleanupCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DatabaseCleanupResult());

        public Task<PagedResult<FileAssetRecord>> ListFileAssetsAsync(FileAssetQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<FileAssetRecord>());

        public Task<FileAssetRecord?> GetFileAssetAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<FileAssetRecord?>(null);

        public Task<IReadOnlyList<ReadinessChecklistRunRecord>> ListReadinessChecklistRunsAsync(ReadinessChecklistRunQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReadinessChecklistRunRecord>>(Array.Empty<ReadinessChecklistRunRecord>());

        public Task<IReadOnlyList<ReadinessChecklistItemRecord>> ListReadinessChecklistItemsAsync(Guid runId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReadinessChecklistItemRecord>>(Array.Empty<ReadinessChecklistItemRecord>());

        public Task<ReadinessChecklistRunRecord?> CreateReadinessChecklistRunAsync(ReadinessChecklistCreateCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<ReadinessChecklistRunRecord?>(null);

        public Task<ReadinessChecklistItemRecord?> UpdateReadinessChecklistItemAsync(ReadinessChecklistItemUpdateCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<ReadinessChecklistItemRecord?>(null);

        public Task<ReadinessChecklistRunRecord?> ApproveReadinessChecklistRunAsync(ReadinessChecklistApprovalCommand command, CancellationToken cancellationToken = default) =>
            Task.FromResult<ReadinessChecklistRunRecord?>(null);
    }
}
