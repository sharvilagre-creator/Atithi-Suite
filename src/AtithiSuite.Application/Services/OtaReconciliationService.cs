using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaReconciliationService
{
    Task<OtaApiResponse<OtaReconciliationRunDto>> CreateRunAsync(OtaReconciliationRunRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaReconciliationRunDto>> ListRunsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OtaAriMatrixRowDto>> ListAriMatrixRowsAsync(OtaAriMatrixQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaReconciliationRunDto>> CreateAriRunAsync(OtaAriReconciliationRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class OtaReconciliationService : IOtaReconciliationService
{
    private readonly IOtaRepository _repository;
    private readonly IAuditLogService? _auditLogService;

    public OtaReconciliationService(IOtaRepository repository, IAuditLogService? auditLogService = null)
    {
        _repository = repository;
        _auditLogService = auditLogService;
    }

    public async Task<OtaApiResponse<OtaReconciliationRunDto>> CreateRunAsync(OtaReconciliationRunRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _repository.GetConnectionAsync(request.OtaConnectionId, cancellationToken);
        if (connection is null || connection.HotelId != request.HotelId)
        {
            return new OtaApiResponse<OtaReconciliationRunDto>
            {
                Success = false,
                Message = "OTA connection was not found for the selected hotel."
            };
        }

        var summary = JsonSerializer.Serialize(BuildSummary(connection));

        var run = await _repository.CreateReconciliationRunAsync(new CreateOtaReconciliationRunCommand
        {
            HotelId = request.HotelId,
            OtaConnectionId = request.OtaConnectionId,
            RunType = Normalize(request.RunType) ?? "BookingReference",
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            SummaryJson = summary,
            ActorId = actorId
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaReconciliationRun", AuditLogWriter.Create, actorId, request.HotelId, run.OtaReconciliationRunId, newValue: request, cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaReconciliationRunDto>
        {
            Success = true,
            Message = "OTA reconciliation run queued.",
            Data = Map(run)
        };
    }

    public async Task<OtaPagedResult<OtaReconciliationRunDto>> ListRunsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListReconciliationRunsAsync(new OtaReconciliationQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            RunStatus = Normalize(query.Status),
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaReconciliationRunDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<IReadOnlyList<OtaAriMatrixRowDto>> ListAriMatrixRowsAsync(OtaAriMatrixQueryDto query, CancellationToken cancellationToken = default)
    {
        var rows = await _repository.ListAriMatrixRowsAsync(new OtaAriMatrixQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            RoomTypeId = query.RoomTypeId,
            RatePlanId = query.RatePlanId,
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            MismatchOnly = query.MismatchOnly
        }, cancellationToken);

        return rows.Select(Map).ToList();
    }

    public Task<OtaApiResponse<OtaReconciliationRunDto>> CreateAriRunAsync(OtaAriReconciliationRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        CreateRunAsync(new OtaReconciliationRunRequest
        {
            HotelId = request.HotelId,
            OtaConnectionId = request.ConnectionId,
            RunType = request.AutoQueueFixes ? "AriAutoFix" : "AriMatrix",
            FromDate = request.FromDate,
            ToDate = request.ToDate
        }, actorId, cancellationToken);

    private static OtaReconciliationRunDto Map(OtaReconciliationRunRecord record) => new()
    {
        OtaReconciliationRunId = record.OtaReconciliationRunId,
        HotelId = record.HotelId,
        OtaConnectionId = record.OtaConnectionId,
        RunType = record.RunType,
        FromDate = record.FromDate,
        ToDate = record.ToDate,
        RunStatus = record.RunStatus,
        StartedOnUtc = record.StartedOnUtc,
        CompletedOnUtc = record.CompletedOnUtc,
        SummaryJson = record.SummaryJson,
        CreatedBy = record.CreatedBy,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static OtaAriMatrixRowDto Map(OtaAriMatrixRowRecord record) => new()
    {
        Date = record.Date,
        RoomTypeId = record.RoomTypeId,
        RoomTypeName = record.RoomTypeName,
        RatePlanId = record.RatePlanId,
        RatePlanName = record.RatePlanName,
        PmsRoomsToSell = record.PmsRoomsToSell,
        LastPushedRoomsToSell = record.LastPushedRoomsToSell,
        PmsRateAmount = record.PmsRateAmount,
        LastPushedRateAmount = record.LastPushedRateAmount,
        StopSell = record.StopSell,
        LastPushedStopSell = record.LastPushedStopSell,
        LastSyncStatus = record.LastSyncStatus,
        LastSyncTimeUtc = record.LastSyncTimeUtc,
        HasMismatch = record.HasMismatch
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static object BuildSummary(OtaHotelConnectionRecord connection)
    {
        if (connection.ChannelCode.Equals("EXPEDIA", StringComparison.OrdinalIgnoreCase))
        {
            return new
            {
                status = "planned",
                provider = "EXPEDIA",
                mismatchTypes = new[]
                {
                    "PmsMissingBooking",
                    "UnconfirmedImport",
                    "PmsStillConfirmedAfterCancellation",
                    "StaleAriState",
                    "UnresolvedModification"
                },
                message = "Expedia reconciliation queued for reservation, cancellation, ARI, confirmation, and modification mismatches."
            };
        }

        if (connection.ChannelCode.Equals("GO_MMT", StringComparison.OrdinalIgnoreCase))
        {
            return new
            {
                status = "planned",
                provider = "GO_MMT",
                mismatchTypes = new[]
                {
                    "PmsMissingBooking",
                    "PmsStillConfirmedAfterGoMmtCancellation",
                    "FailedAriState",
                    "MappingMissing",
                    "PaymentMismatch",
                    "SettlementMismatch",
                    "InvoicePending"
                },
                relatedEntities = new[]
                {
                    "OtaReservationImport",
                    "OtaSyncQueue",
                    "OtaAriMatrix",
                    "GoMmtSettlement",
                    "GoMmtInvoiceUpload"
                },
                message = "Go-MMT reconciliation queued for booking references, cancellation status, ARI state, mappings, payment/settlement mismatches, and pending GST invoices."
            };
        }

        return new
        {
            status = "planned",
            mismatches = Array.Empty<object>(),
            message = "Reconciliation run shell created. Provider-side comparison can attach mismatch rows to this run."
        };
    }

    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
}
