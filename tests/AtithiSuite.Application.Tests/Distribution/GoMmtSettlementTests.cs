using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Distribution;
using Microsoft.Extensions.Options;
using Xunit;

namespace AtithiSuite.Application.Tests.Distribution;

public sealed class GoMmtSettlementTests
{
    [Fact]
    public async Task ListSettlements_ReturnsGoMmtPaymentFields()
    {
        var repository = Repository();
        var settlementId = SeedSettlement(repository);
        var service = Service(repository);

        var page = await service.ListSettlementsAsync(new OtaListQueryDto { ConnectionId = repository.Connection.OtaConnectionId, Status = "Pending" });

        var item = Assert.Single(page.Items);
        Assert.Equal(settlementId, item.SettlementRecordId);
        Assert.Equal("MAKEMYTRIP", item.BrandCode);
        Assert.Equal("OtaCollect", item.PaymentCollectType);
        Assert.Equal(5000, item.GrossAmount);
        Assert.Equal(250, item.CommissionAmount);
        Assert.Equal(100, item.TdsAmount);
        Assert.Equal(45, item.GstOnCommissionAmount);
        Assert.Equal(4605, item.NetSettlementAmount);
    }

    [Fact]
    public async Task ReconcileSettlement_UpdatesStatusAndFinanceReference()
    {
        var repository = Repository();
        var settlementId = SeedSettlement(repository);
        var service = Service(repository);

        var result = await service.ReconcileSettlementAsync(settlementId, new GoMmtSettlementReconcileRequest
        {
            Action = "MarkReconciled",
            SettledAmount = 4600,
            BankReferenceNumber = "UTR123",
            SettlementDate = new DateOnly(2026, 6, 2)
        }, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal("Reconciled", result.Data!.SettlementStatus);
        Assert.Equal(4600, result.Data.NetSettlementAmount);
        Assert.Equal("UTR123", result.Data.BankReferenceNumber);
    }

    [Fact]
    public async Task PullPayments_ReturnsNotSupportedWhenPaymentApiIsNotApproved()
    {
        var repository = Repository();
        repository.GoMmtSettings = await repository.GetGoMmtSettingsAsync(repository.Connection.OtaConnectionId);
        repository.GoMmtSettings!.PaymentStatusImportEnabled = true;
        var service = Service(repository);

        var result = await service.PullPaymentsAsync(repository.Connection.OtaConnectionId, new GoMmtPaymentPullRequest
        {
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 2)
        }, Guid.NewGuid());

        Assert.False(result.Success);
        Assert.Equal("NotSupported", result.Data!.Status);
        Assert.Equal("GO_MMT_API_NOT_APPROVED", result.Data.ErrorCode);
    }

    [Fact]
    public async Task PullPayments_AuditsApprovedCheckpointWithoutSecretReferences()
    {
        var repository = Repository();
        repository.GoMmtSettings = await repository.GetGoMmtSettingsAsync(repository.Connection.OtaConnectionId);
        repository.GoMmtSettings!.PaymentStatusImportEnabled = true;
        repository.GoMmtSettings.ApprovedApiContractVersion = "pilot-v1";
        var audit = new RecordingAuditLogService();
        var service = Service(repository, new GoMmtOptions { PaymentStatusApproved = true }, audit);

        var result = await service.PullPaymentsAsync(repository.Connection.OtaConnectionId, new GoMmtPaymentPullRequest
        {
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 2)
        }, Guid.NewGuid());

        Assert.True(result.Success);
        var entry = Assert.Single(audit.Requests);
        Assert.Equal("GoMmtPaymentStatus", entry.EntityName);
        Assert.DoesNotContain("vault://", entry.NewValueJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"status\":\"CheckpointRecorded\"", entry.NewValueJson, StringComparison.OrdinalIgnoreCase);
    }

    private static Guid SeedSettlement(FakeOtaRepository repository)
    {
        var id = Guid.NewGuid();
        repository.GoMmtSettlements.Add(new GoMmtSettlementRecord
        {
            OtaSettlementRecordId = id,
            HotelId = repository.Connection.HotelId,
            OtaConnectionId = repository.Connection.OtaConnectionId,
            OtaChannelId = repository.Connection.OtaChannelId,
            OtaBookingBrandId = 10,
            BrandCode = "MAKEMYTRIP",
            BookingId = Guid.NewGuid(),
            ExternalReservationId = "MMT-100",
            PaymentCollectType = "OtaCollect",
            GrossAmount = 5000,
            CommissionAmount = 250,
            TdsAmount = 100,
            GstOnCommissionAmount = 45,
            NetSettlementAmount = 4605,
            SettlementStatus = "Pending",
            CreatedOnUtc = DateTime.UtcNow,
            RowVersion = BitConverter.GetBytes(1L)
        });
        return id;
    }

    private static GoMmtIntegrationService Service(FakeOtaRepository repository, GoMmtOptions? options = null, RecordingAuditLogService? auditLogService = null) =>
        new(repository, Options.Create(options ?? new GoMmtOptions()), auditLogService);

    private static FakeOtaRepository Repository()
    {
        var repository = new FakeOtaRepository();
        repository.Connection.OtaChannelId = 4;
        repository.Connection.ChannelCode = "GO_MMT";
        repository.Connection.ChannelName = "MakeMyTrip / Goibibo";
        repository.Connection.ExternalHotelCode = "GOMMT100";
        repository.Connection.CredentialReference = "vault://go-mmt/token";
        repository.Connection.ProviderMode = "Manual";
        repository.Connection.Status = "Active";
        return repository;
    }
}
