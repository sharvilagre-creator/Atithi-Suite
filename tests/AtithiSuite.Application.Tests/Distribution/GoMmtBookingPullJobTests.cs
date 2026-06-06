using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.BackgroundJobs;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtBookingPullJobTests
{
    [Fact]
    public async Task ExecuteAsync_PullsEnabledActiveGoMmtConnectionsWithBoundedWindow()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 4;
        repository.Connection.ChannelCode = "GO_MMT";
        repository.Connection.ChannelName = "MakeMyTrip / Goibibo";
        repository.Connection.Status = "Active";
        repository.Connection.IsReservationImportEnabled = true;
        repository.GoMmtSettings = new GoMmtConnectionSettingsRecord
        {
            OtaConnectionId = repository.Connection.OtaConnectionId,
            HotelId = repository.Connection.HotelId,
            OtaChannelId = repository.Connection.OtaChannelId,
            ChannelCode = "GO_MMT",
            ExternalHotelCode = "GOMMT100",
            BookingImportEnabled = true,
            CancellationImportEnabled = true,
            ModificationImportEnabled = true,
            BookingPollingIntervalMinutes = 15
        };
        var backgroundJobs = new RecordingBackgroundJobRepository();
        var goMmtService = new RecordingGoMmtService();
        var job = new GoMmtBookingPullJob(backgroundJobs, repository, goMmtService, NullLogger<GoMmtBookingPullJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal(repository.Connection.OtaConnectionId, goMmtService.ConnectionId);
        Assert.NotNull(goMmtService.Request);
        Assert.True(goMmtService.Request!.ToUtc > goMmtService.Request.FromUtc);
        Assert.True(goMmtService.Request.IncludeCancellations);
        Assert.True(goMmtService.Request.IncludeModifications);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
    }

    [Fact]
    public async Task ExecuteAsync_PagesThroughAllActiveGoMmtConnections()
    {
        var repository = new FakeOtaRepository();
        repository.Connections.Clear();
        for (var index = 0; index < 101; index++)
        {
            var connection = Connection(index);
            repository.Connections.Add(connection);
            repository.GoMmtSettingsByConnectionId[connection.OtaConnectionId] = Settings(connection);
        }

        var backgroundJobs = new RecordingBackgroundJobRepository();
        var goMmtService = new RecordingGoMmtService();
        var job = new GoMmtBookingPullJob(backgroundJobs, repository, goMmtService, NullLogger<GoMmtBookingPullJob>.Instance);

        await job.ExecuteAsync();

        Assert.Equal(101, goMmtService.ConnectionIds.Count);
        Assert.Equal(repository.Connections[^1].OtaConnectionId, goMmtService.ConnectionIds[^1]);
        Assert.Equal("Healthy", backgroundJobs.LastStatus);
    }

    private static OtaHotelConnectionRecord Connection(int index) => new()
    {
        OtaConnectionId = Guid.Parse($"11111111-1111-1111-1111-{index + 1:000000000000}"),
        HotelId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OtaChannelId = 4,
        ChannelCode = "GO_MMT",
        ChannelName = "MakeMyTrip / Goibibo",
        ExternalHotelCode = $"GOMMT{index + 1:000}",
        ConnectionName = $"Go-MMT {index + 1}",
        Environment = "Sandbox",
        Status = "Active",
        IsReservationImportEnabled = true,
        CreatedOnUtc = DateTime.UtcNow
    };

    private static GoMmtConnectionSettingsRecord Settings(OtaHotelConnectionRecord connection) => new()
    {
        OtaConnectionId = connection.OtaConnectionId,
        HotelId = connection.HotelId,
        OtaChannelId = connection.OtaChannelId,
        ChannelCode = "GO_MMT",
        ExternalHotelCode = connection.ExternalHotelCode,
        BookingImportEnabled = true,
        CancellationImportEnabled = true,
        ModificationImportEnabled = true,
        BookingPollingIntervalMinutes = 15
    };

    private sealed class RecordingGoMmtService : IGoMmtIntegrationService
    {
        public Guid ConnectionId { get; private set; }
        public GoMmtBookingPullRequest? Request { get; private set; }
        public List<Guid> ConnectionIds { get; } = [];

        public Task<OtaApiResponse<GoMmtBookingPullResponse>> PullBookingsAsync(Guid connectionId, GoMmtBookingPullRequest request, Guid actorId, CancellationToken cancellationToken = default)
        {
            ConnectionId = connectionId;
            ConnectionIds.Add(connectionId);
            Request = request;
            return Task.FromResult(new OtaApiResponse<GoMmtBookingPullResponse>
            {
                Success = true,
                Message = "Pulled",
                Data = new GoMmtBookingPullResponse { Status = "Pulled", ProcessedCount = 1 }
            });
        }

        public Task<GoMmtConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, GoMmtConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtTokenValidationResponse>> ValidateTokenAsync(Guid connectionId, GoMmtTokenValidationRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtProductFetchResponse>> FetchProductsAsync(Guid connectionId, GoMmtProductFetchRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtAriSyncResponse>> QueueAriSyncAsync(Guid connectionId, GoMmtAriSyncRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtPaymentPullResponse>> PullPaymentsAsync(Guid connectionId, GoMmtPaymentPullRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GoMmtHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GoMmtSettlementPage> ListSettlementsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtSettlementRecordDto>> ReconcileSettlementAsync(Guid settlementRecordId, GoMmtSettlementReconcileRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GoMmtInvoiceUploadPage> ListInvoiceUploadsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OtaApiResponse<GoMmtInvoiceUploadRecordDto>> UploadInvoiceAsync(Guid invoiceUploadRecordId, GoMmtInvoiceUploadRequest request, Guid actorId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
