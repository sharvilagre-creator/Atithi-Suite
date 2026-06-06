using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.BackgroundJobs;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtOperationalJobTests
{
    [Fact]
    public async Task PaymentStatusSync_PullsEnabledGoMmtConnections()
    {
        var repository = GoMmtRepository(settings => settings.PaymentStatusImportEnabled = true);
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var goMmt = new RecordingGoMmtService();
        var job = new GoMmtPaymentStatusSyncJob(backgroundJobs, repository, goMmt, NullLogger<GoMmtPaymentStatusSyncJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal(repository.Connection.OtaConnectionId, goMmt.PaymentConnectionId);
        Assert.NotNull(goMmt.PaymentRequest);
        Assert.True(goMmt.PaymentRequest!.ToDate >= goMmt.PaymentRequest.FromDate);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Contains("updated", backgroundJobs.LastMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SettlementSync_UsesPaymentPullForSettlementEnabledConnections()
    {
        var repository = GoMmtRepository(settings => settings.SettlementImportEnabled = true);
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var goMmt = new RecordingGoMmtService();
        var paymentJob = new GoMmtPaymentStatusSyncJob(backgroundJobs, repository, goMmt, NullLogger<GoMmtPaymentStatusSyncJob>.Instance);
        var job = new GoMmtSettlementSyncJob(backgroundJobs, paymentJob, NullLogger<GoMmtSettlementSyncJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal(repository.Connection.OtaConnectionId, goMmt.PaymentConnectionId);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
        Assert.Equal(nameof(GoMmtSettlementSyncJob), backgroundJobs.LastJobName);
    }

    [Fact]
    public async Task InvoiceUploadRetry_RetriesPendingAndFailedInvoices()
    {
        var repository = GoMmtRepository(settings => settings.GstInvoiceUploadEnabled = true);
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var goMmt = new RecordingGoMmtService();
        var job = new GoMmtInvoiceUploadRetryJob(backgroundJobs, repository, goMmt, NullLogger<GoMmtInvoiceUploadRetryJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal(2, goMmt.InvoiceUploadRequests.Count);
        Assert.All(goMmt.InvoiceUploadRequests, request => Assert.Equal("Retry", request.Request.Action));
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
    }

    [Fact]
    public async Task ReconciliationJob_QueuesGoMmtOperationalRun()
    {
        var repository = GoMmtRepository();
        repository.GoMmtSettings = Settings(repository.Connection);
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var reconciliation = new OtaReconciliationService(repository);
        var job = new GoMmtReconciliationJob(backgroundJobs, repository, reconciliation, NullLogger<GoMmtReconciliationJob>.Instance);

        await job.ExecuteAsync();

        Assert.Contains(repository.ReconciliationRuns, run => run.RunType == "GoMmtOperational");
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
    }

    private static FakeOtaRepository GoMmtRepository(Action<GoMmtConnectionSettingsRecord>? configure = null)
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 4;
        repository.Connection.ChannelCode = "GO_MMT";
        repository.Connection.ChannelName = "MakeMyTrip / Goibibo";
        repository.Connection.Status = "Active";
        repository.GoMmtSettings = Settings(repository.Connection);
        configure?.Invoke(repository.GoMmtSettings);
        return repository;
    }

    private static GoMmtConnectionSettingsRecord Settings(OtaHotelConnectionRecord connection) => new()
    {
        OtaConnectionId = connection.OtaConnectionId,
        HotelId = connection.HotelId,
        OtaChannelId = connection.OtaChannelId,
        ChannelCode = "GO_MMT",
        ExternalHotelCode = "GOMMT100",
        BookingImportEnabled = true,
        PaymentStatusImportEnabled = false,
        SettlementImportEnabled = false,
        GstInvoiceUploadEnabled = false,
        ManualGstTrackingEnabled = true
    };

    private sealed class RecordingGoMmtService : IGoMmtIntegrationService
    {
        public Guid PaymentConnectionId { get; private set; }
        public GoMmtPaymentPullRequest? PaymentRequest { get; private set; }
        public List<(Guid Id, GoMmtInvoiceUploadRequest Request)> InvoiceUploadRequests { get; } = [];

        public Task<OtaApiResponse<GoMmtPaymentPullResponse>> PullPaymentsAsync(Guid connectionId, GoMmtPaymentPullRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            PaymentConnectionId = connectionId;
            PaymentRequest = request;
            return Task.FromResult(new OtaApiResponse<GoMmtPaymentPullResponse>
            {
                Success = true,
                Message = "Pulled",
                Data = new GoMmtPaymentPullResponse { Status = "Pulled", PaymentRecordsUpdated = 1, SettlementRecordsUpdated = 1 }
            });
        }

        public Task<GoMmtInvoiceUploadPage> ListInvoiceUploadsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
        {
            var id = query.Status == "Failed"
                ? Guid.Parse("22222222-2222-2222-2222-222222222222")
                : Guid.Parse("11111111-1111-1111-1111-111111111111");
            return Task.FromResult(new GoMmtInvoiceUploadPage
            {
                Items =
                [
                    new()
                    {
                        InvoiceUploadRecordId = id,
                        HotelId = Guid.NewGuid(),
                        OtaConnectionId = query.ConnectionId ?? Guid.NewGuid(),
                        OtaChannelId = 4,
                        BookingId = Guid.NewGuid(),
                        ExternalReservationId = query.Status == "Failed" ? "MMT-FAILED" : "MMT-PENDING",
                        UploadStatus = query.Status ?? "Pending"
                    }
                ],
                TotalCount = 1
            });
        }

        public Task<OtaApiResponse<GoMmtInvoiceUploadRecordDto>> UploadInvoiceAsync(Guid invoiceUploadRecordId, GoMmtInvoiceUploadRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            InvoiceUploadRequests.Add((invoiceUploadRecordId, request));
            return Task.FromResult(new OtaApiResponse<GoMmtInvoiceUploadRecordDto>
            {
                Success = true,
                Message = "Retried",
                Data = new GoMmtInvoiceUploadRecordDto
                {
                    InvoiceUploadRecordId = invoiceUploadRecordId,
                    BookingId = Guid.NewGuid(),
                    ExternalReservationId = "MMT-INV",
                    UploadStatus = "Pending"
                }
            });
        }

        public Task<GoMmtConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, GoMmtConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtTokenValidationResponse>> ValidateTokenAsync(Guid connectionId, GoMmtTokenValidationRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtProductFetchResponse>> FetchProductsAsync(Guid connectionId, GoMmtProductFetchRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtAriSyncResponse>> QueueAriSyncAsync(Guid connectionId, GoMmtAriSyncRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtBookingPullResponse>> PullBookingsAsync(Guid connectionId, GoMmtBookingPullRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GoMmtHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GoMmtSettlementPage> ListSettlementsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtSettlementRecordDto>> ReconcileSettlementAsync(Guid settlementRecordId, GoMmtSettlementReconcileRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
