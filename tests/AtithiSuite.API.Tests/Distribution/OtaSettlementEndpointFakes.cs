using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;

namespace AtithiSuite.API.Tests.Distribution;

internal sealed class FakeOtaSettlementFinanceService : IOtaSettlementFinanceService
{
    public Guid BatchId { get; } = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");
    public Guid LineId { get; } = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    public Guid DisputeId { get; } = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000003");
    public bool FailNext { get; set; }
    public bool NotFound { get; set; }

    public Task<OtaSettlementDashboardDto> GetDashboardAsync(OtaSettlementDashboardQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaSettlementDashboardDto { ExpectedAmount = 900m, OpenBatchCount = 1 });

    public Task<OtaPagedResult<OtaSettlementBatchDto>> ListBatchesAsync(OtaSettlementBatchQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaSettlementBatchDto> { Items = [Batch()], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<OtaSettlementBatchDetailDto?> GetBatchAsync(Guid batchId, CancellationToken cancellationToken = default) =>
        Task.FromResult(NotFound ? null : BatchDetail());

    public Task<OtaApiResponse<OtaSettlementBatchDetailDto>> CreateBatchAsync(OtaSettlementBatchRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(BatchDetail()));

    public Task<OtaApiResponse<OtaSettlementBatchDetailDto>> UpdateBatchAsync(Guid batchId, OtaSettlementBatchRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(BatchDetail()));

    public Task<OtaApiResponse<OtaSettlementValidationResultDto>> ValidateBatchAsync(Guid batchId, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(new OtaSettlementValidationResultDto { IsValid = true, LineCount = 1 }));

    public Task<OtaApiResponse<OtaSettlementImportResultDto>> ImportFileAsync(OtaSettlementImportRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(new OtaSettlementImportResultDto { Batch = BatchDetail(), Validation = new OtaSettlementValidationResultDto { IsValid = true, LineCount = 1 } }));

    public Task<OtaPagedResult<OtaSettlementLineDto>> ListLinesAsync(OtaSettlementLineQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaSettlementLineDto> { Items = [Line()], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<OtaSettlementLineDetailDto?> GetLineAsync(Guid lineId, bool includeRawPayload = false, CancellationToken cancellationToken = default) =>
        Task.FromResult(NotFound ? null : LineDetail(includeRawPayload));

    public Task<OtaApiResponse<OtaSettlementAutoMatchResultDto>> AutoMatchBatchAsync(Guid batchId, OtaSettlementActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(new OtaSettlementAutoMatchResultDto { BatchId = batchId, ScannedCount = 1, MatchedCount = 1, UpdatedLines = [Line()] }));

    public Task<OtaApiResponse<OtaSettlementLineDetailDto>> MatchLineAsync(Guid lineId, OtaSettlementManualMatchRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(LineDetail(true)));

    public Task<OtaApiResponse<OtaSettlementLineDetailDto>> UnmatchLineAsync(Guid lineId, OtaSettlementUnmatchRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(LineDetail(true)));

    public Task<OtaApiResponse<OtaSettlementLineDetailDto>> AcceptDifferenceAsync(Guid lineId, OtaSettlementAcceptDifferenceRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(LineDetail(true)));

    public Task<OtaPagedResult<OtaSettlementDisputeDto>> ListDisputesAsync(OtaSettlementDisputeQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaSettlementDisputeDto> { Items = [Dispute()], TotalCount = 1, Page = 1, PageSize = 25 });

    public Task<OtaApiResponse<OtaSettlementDisputeDto>> CreateDisputeAsync(OtaSettlementDisputeRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(Dispute()));

    public Task<OtaApiResponse<OtaSettlementDisputeDto>> UpdateDisputeAsync(Guid disputeId, OtaSettlementDisputeUpdateRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(Dispute()));

    public Task<OtaApiResponse<OtaSettlementBankMatchDto>> BankMatchAsync(Guid batchId, OtaSettlementBankMatchRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(BankMatch()));

    public Task<OtaApiResponse<OtaSettlementBankMatchDto>> ManualBankMatchAsync(Guid batchId, OtaSettlementManualBankMatchRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(BankMatch()));

    public Task<OtaApiResponse<OtaSettlementBatchDetailDto>> MarkReadyAsync(Guid batchId, OtaSettlementActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(BatchDetail()));

    public Task<OtaApiResponse<OtaSettlementAccountingPostingDto>> PostAccountingAsync(Guid batchId, OtaSettlementPostAccountingRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(new OtaSettlementAccountingPostingDto { AccountingPostingId = Guid.NewGuid(), BatchId = batchId, HotelId = Guid.NewGuid(), PostingDate = request.PostingDate, PostingStatus = "Queued" }));

    public Task<OtaApiResponse<OtaSettlementBatchDetailDto>> CloseBatchAsync(Guid batchId, OtaSettlementActionRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Response(BatchDetail()));

    public Task<OtaSettlementSummaryReportDto> GetSummaryReportAsync(OtaSettlementReportQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaSettlementSummaryReportDto { Totals = new OtaSettlementDashboardDto { ExpectedAmount = 900m }, Batches = [Batch()] });

    public Task<OtaPagedResult<OtaSettlementLineDto>> GetUnmatchedReportAsync(OtaSettlementReportQueryDto query, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OtaPagedResult<OtaSettlementLineDto> { Items = [Line()], TotalCount = 1, Page = 1, PageSize = 25 });

    private OtaApiResponse<T> Response<T>(T data) => FailNext
        ? new OtaApiResponse<T> { Success = false, Message = "OTA_SETTLEMENT_TEST_FAILURE: rejected" }
        : new OtaApiResponse<T> { Success = true, Message = "ok", Data = data };

    private OtaSettlementBatchDto Batch() => new()
    {
        BatchId = BatchId,
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        OtaChannelId = 1,
        BatchNumber = "API-BATCH",
        SettlementPeriodFrom = new DateOnly(2026, 6, 1),
        SettlementPeriodTo = new DateOnly(2026, 6, 7),
        CurrencyCode = "INR",
        NetAmount = 900m,
        BatchStatus = "Imported",
        PostingStatus = "NotReady"
    };

    private OtaSettlementBatchDetailDto BatchDetail()
    {
        var detail = new OtaSettlementBatchDetailDto();
        foreach (var property in typeof(OtaSettlementBatchDto).GetProperties())
        {
            property.SetValue(detail, property.GetValue(Batch()));
        }
        detail.Lines = [Line()];
        return detail;
    }

    private OtaSettlementLineDto Line() => new()
    {
        LineId = LineId,
        BatchId = BatchId,
        HotelId = Guid.NewGuid(),
        OtaConnectionId = Guid.NewGuid(),
        LineNumber = 1,
        ExternalReservationId = "EXT-API",
        NetAmount = 900m,
        PmsExpectedAmount = 900m,
        MatchStatus = "Matched"
    };

    private OtaSettlementLineDetailDto LineDetail(bool includeRawPayload)
    {
        var detail = new OtaSettlementLineDetailDto();
        foreach (var property in typeof(OtaSettlementLineDto).GetProperties())
        {
            property.SetValue(detail, property.GetValue(Line()));
        }
        detail.RawSourceJson = includeRawPayload ? "{}" : null;
        detail.Deductions = [new OtaSettlementDeductionDto { DeductionId = Guid.NewGuid(), LineId = LineId, BatchId = BatchId, DeductionType = "Commission", DeductionLabel = "OTA commission", Amount = 80m }];
        return detail;
    }

    private OtaSettlementDisputeDto Dispute() => new()
    {
        DisputeId = DisputeId,
        LineId = LineId,
        BatchId = BatchId,
        HotelId = Guid.NewGuid(),
        DisputeType = "AmountMismatch",
        DisputeAmount = 25m,
        DisputeStatus = "Open",
        Reason = "test"
    };

    private OtaSettlementBankMatchDto BankMatch() => new()
    {
        BankMatchId = Guid.NewGuid(),
        BatchId = BatchId,
        HotelId = Guid.NewGuid(),
        BankDate = new DateOnly(2026, 6, 8),
        BankAmount = 900m,
        BankReferenceNumber = "UTR-API",
        MatchStatus = "Matched"
    };
}
