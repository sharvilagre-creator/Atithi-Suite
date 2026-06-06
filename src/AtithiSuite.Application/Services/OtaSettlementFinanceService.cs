using System.Globalization;
using System.Text.RegularExpressions;
using System.Text.Json;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.DTOs.Finance;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AtithiSuite.Application.Services;

public interface IOtaSettlementFinanceService
{
    Task<OtaSettlementDashboardDto> GetDashboardAsync(OtaSettlementDashboardQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaSettlementBatchDto>> ListBatchesAsync(OtaSettlementBatchQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaSettlementBatchDetailDto?> GetBatchAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementBatchDetailDto>> CreateBatchAsync(OtaSettlementBatchRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementBatchDetailDto>> UpdateBatchAsync(Guid batchId, OtaSettlementBatchRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementValidationResultDto>> ValidateBatchAsync(Guid batchId, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementImportResultDto>> ImportFileAsync(OtaSettlementImportRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaSettlementLineDto>> ListLinesAsync(OtaSettlementLineQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaSettlementLineDetailDto?> GetLineAsync(Guid lineId, bool includeRawPayload = false, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementAutoMatchResultDto>> AutoMatchBatchAsync(Guid batchId, OtaSettlementActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementLineDetailDto>> MatchLineAsync(Guid lineId, OtaSettlementManualMatchRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementLineDetailDto>> UnmatchLineAsync(Guid lineId, OtaSettlementUnmatchRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementLineDetailDto>> AcceptDifferenceAsync(Guid lineId, OtaSettlementAcceptDifferenceRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaSettlementDisputeDto>> ListDisputesAsync(OtaSettlementDisputeQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementDisputeDto>> CreateDisputeAsync(OtaSettlementDisputeRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementDisputeDto>> UpdateDisputeAsync(Guid disputeId, OtaSettlementDisputeUpdateRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementBankMatchDto>> BankMatchAsync(Guid batchId, OtaSettlementBankMatchRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementBankMatchDto>> ManualBankMatchAsync(Guid batchId, OtaSettlementManualBankMatchRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementBatchDetailDto>> MarkReadyAsync(Guid batchId, OtaSettlementActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementAccountingPostingDto>> PostAccountingAsync(Guid batchId, OtaSettlementPostAccountingRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaSettlementBatchDetailDto>> CloseBatchAsync(Guid batchId, OtaSettlementActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaSettlementSummaryReportDto> GetSummaryReportAsync(OtaSettlementReportQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaSettlementLineDto>> GetUnmatchedReportAsync(OtaSettlementReportQueryDto query, CancellationToken cancellationToken = default);
}

public sealed class OtaSettlementFinanceService : IOtaSettlementFinanceService
{
    private const decimal MatchTolerance = 1.00m;
    private const int BankDateToleranceDays = 3;
    private readonly IOtaSettlementRepository _settlements;
    private readonly IOtaRepository _otaRepository;
    private readonly IAccountingPostingService _postingService;
    private readonly IFinanceRepository _financeRepository;
    private readonly ILogger<OtaSettlementFinanceService> _logger;
    private readonly IAuditLogService? _auditLogService;

    public OtaSettlementFinanceService(
        IOtaSettlementRepository settlements,
        IOtaRepository otaRepository,
        IAccountingPostingService postingService,
        IFinanceRepository financeRepository,
        ILogger<OtaSettlementFinanceService>? logger = null,
        IAuditLogService? auditLogService = null)
    {
        _settlements = settlements;
        _otaRepository = otaRepository;
        _postingService = postingService;
        _financeRepository = financeRepository;
        _logger = logger ?? NullLogger<OtaSettlementFinanceService>.Instance;
        _auditLogService = auditLogService;
    }

    public async Task<OtaSettlementDashboardDto> GetDashboardAsync(OtaSettlementDashboardQueryDto query, CancellationToken cancellationToken = default)
    {
        var repositoryQuery = new OtaSettlementDashboardQuery
        {
            HotelId = query.HotelId,
            OtaChannelId = query.OtaChannelId,
            FromDate = query.DateFrom,
            ToDate = query.DateTo
        };
        var totals = await _settlements.GetDashboardAsync(repositoryQuery, cancellationToken);
        var channels = await _settlements.ListChannelSummariesAsync(repositoryQuery, cancellationToken);
        return new OtaSettlementDashboardDto
        {
            ExpectedAmount = totals.ExpectedAmount,
            SettledAmount = totals.SettledAmount,
            OpenAmount = totals.OpenAmount,
            DisputedAmount = totals.DisputedAmount,
            OpenBatchCount = totals.OpenBatchCount,
            UnmatchedLineCount = totals.UnmatchedLineCount,
            PostingPendingCount = totals.PostingPendingCount,
            ChannelSummaries = channels.Select(Map).ToList()
        };
    }

    public async Task<OtaPagedResult<OtaSettlementBatchDto>> ListBatchesAsync(OtaSettlementBatchQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _settlements.ListBatchesAsync(new OtaSettlementBatchQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.OtaConnectionId ?? query.ConnectionId,
            OtaChannelId = query.OtaChannelId,
            BatchStatus = Normalize(query.Status),
            BatchNumber = Normalize(query.BatchNumber),
            Search = Normalize(query.Search),
            FromDate = query.DateFrom,
            ToDate = query.DateTo,
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaSettlementBatchDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<OtaSettlementBatchDetailDto?> GetBatchAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        var batch = await _settlements.GetBatchAsync(batchId, cancellationToken);
        return batch is null ? null : await DetailAsync(batch, cancellationToken);
    }

    public async Task<OtaApiResponse<OtaSettlementBatchDetailDto>> CreateBatchAsync(OtaSettlementBatchRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var connection = await _otaRepository.GetConnectionAsync(request.OtaConnectionId, cancellationToken);
        if (connection is null || connection.HotelId != request.HotelId)
        {
            return Failure<OtaSettlementBatchDetailDto>("OTA connection was not found for the selected hotel.", "OTA_SETTLEMENT_CONNECTION_NOT_FOUND");
        }

        var externalSettlementId = Normalize(request.ExternalSettlementId);
        var existing = await _settlements.GetBatchByNaturalKeyAsync(request.HotelId, request.OtaConnectionId, request.BatchNumber.Trim(), cancellationToken);
        if (existing is not null)
        {
            _logger.LogWarning(
                "{MetricName} duplicate settlement batch rejected for hotel {HotelId}, connection {OtaConnectionId}, batch {BatchNumber}",
                OtaSettlementOperationalSignals.DuplicateImport,
                request.HotelId,
                request.OtaConnectionId,
                request.BatchNumber);
            return Failure<OtaSettlementBatchDetailDto>("Settlement batch already exists for this OTA connection and batch number.", "OTA_SETTLEMENT_BATCH_DUPLICATE");
        }

        if (externalSettlementId is not null &&
            await _settlements.IsExternalSettlementIdUsedAsync(request.HotelId, request.OtaConnectionId, externalSettlementId, null, cancellationToken))
        {
            _logger.LogWarning(
                "{MetricName} duplicate settlement external id rejected for hotel {HotelId}, connection {OtaConnectionId}, external id {ExternalSettlementId}",
                OtaSettlementOperationalSignals.DuplicateImport,
                request.HotelId,
                request.OtaConnectionId,
                externalSettlementId);
            return Failure<OtaSettlementBatchDetailDto>("External settlement id is already linked to this OTA connection.", "OTA_SETTLEMENT_EXTERNAL_SETTLEMENT_DUPLICATE");
        }

        var batch = await _settlements.CreateBatchAsync(new OtaSettlementBatchRecord
        {
            HotelId = request.HotelId,
            OtaConnectionId = request.OtaConnectionId,
            OtaChannelId = request.OtaChannelId ?? connection.OtaChannelId,
            BatchNumber = request.BatchNumber.Trim(),
            ExternalSettlementId = externalSettlementId,
            SettlementPeriodFrom = request.SettlementPeriodFrom,
            SettlementPeriodTo = request.SettlementPeriodTo,
            SettlementDate = request.SettlementDate,
            CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant(),
            GrossAmount = request.GrossAmount,
            CommissionAmount = request.CommissionAmount,
            TaxAmount = request.TaxAmount,
            TdsAmount = request.TdsAmount,
            NetAmount = request.NetAmount,
            BatchStatus = "Draft",
            PostingStatus = "NotReady"
        }, actorId, cancellationToken);

        await AddHistoryAsync(batch.BatchId, null, null, "Batch", null, batch.BatchStatus, "Create", request.Note, actorId, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "OtaSettlementBatch", AuditLogWriter.Create, actorId, batch.HotelId, batch.BatchId, newValue: request, cancellationToken: cancellationToken);
        return Success("Settlement batch created.", await DetailAsync(batch, cancellationToken));
    }

    public async Task<OtaApiResponse<OtaSettlementBatchDetailDto>> UpdateBatchAsync(Guid batchId, OtaSettlementBatchRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var batch = await _settlements.GetBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return Failure<OtaSettlementBatchDetailDto>("Settlement batch was not found.", "OTA_SETTLEMENT_BATCH_NOT_FOUND");
        }

        if (batch.BatchStatus is "Posted" or "Closed")
        {
            return Failure<OtaSettlementBatchDetailDto>("Posted or closed settlement batches cannot be edited.", "OTA_SETTLEMENT_BATCH_LOCKED");
        }

        if (!RowVersionMatches(batch.RowVersion, request.RowVersion))
        {
            return RowVersionConflict<OtaSettlementBatchDetailDto>();
        }

        var externalSettlementId = Normalize(request.ExternalSettlementId);
        if (externalSettlementId is not null &&
            await _settlements.IsExternalSettlementIdUsedAsync(batch.HotelId, batch.OtaConnectionId, externalSettlementId, batch.BatchId, cancellationToken))
        {
            return Failure<OtaSettlementBatchDetailDto>("External settlement id is already linked to this OTA connection.", "OTA_SETTLEMENT_EXTERNAL_SETTLEMENT_DUPLICATE");
        }

        batch.BatchNumber = request.BatchNumber.Trim();
        batch.ExternalSettlementId = externalSettlementId;
        batch.SettlementPeriodFrom = request.SettlementPeriodFrom;
        batch.SettlementPeriodTo = request.SettlementPeriodTo;
        batch.SettlementDate = request.SettlementDate;
        batch.CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant();
        batch.GrossAmount = request.GrossAmount;
        batch.CommissionAmount = request.CommissionAmount;
        batch.TaxAmount = request.TaxAmount;
        batch.TdsAmount = request.TdsAmount;
        batch.NetAmount = request.NetAmount;
        batch.RowVersion = Normalize(request.RowVersion);

        var updated = await _settlements.UpdateBatchAsync(batch, actorId, cancellationToken);
        if (updated is null)
        {
            if (HasRowVersion(request.RowVersion))
            {
                return RowVersionConflict<OtaSettlementBatchDetailDto>();
            }

            return Failure<OtaSettlementBatchDetailDto>("Settlement batch could not be updated.", "OTA_SETTLEMENT_BATCH_UPDATE_FAILED");
        }

        await AddHistoryAsync(batchId, null, null, "Batch", batch.BatchStatus, batch.BatchStatus, "Update", request.Note, actorId, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "OtaSettlementBatch", AuditLogWriter.Update, actorId, batch.HotelId, batch.BatchId, oldValue: batch, newValue: request, cancellationToken: cancellationToken);
        return Success("Settlement batch updated.", await DetailAsync(updated, cancellationToken));
    }

    public async Task<OtaApiResponse<OtaSettlementValidationResultDto>> ValidateBatchAsync(Guid batchId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var batch = await _settlements.GetBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return Failure<OtaSettlementValidationResultDto>("Settlement batch was not found.", "OTA_SETTLEMENT_BATCH_NOT_FOUND");
        }

        var validation = await ValidateBatchInternalAsync(batch, cancellationToken);
        var nextStatus = validation.IsValid ? "Validated" : "Failed";
        await _settlements.UpdateBatchStatusAsync(batchId, nextStatus, null, actorId, cancellationToken);
        await AddHistoryAsync(batchId, null, null, "Batch", batch.BatchStatus, nextStatus, "Validate", JsonSerializer.Serialize(validation.Issues), actorId, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "OtaSettlementBatch", "Validate", actorId, batch.HotelId, batch.BatchId, oldValue: new { batch.BatchStatus }, newValue: validation, cancellationToken: cancellationToken);
        return Success(validation.IsValid ? "Settlement batch validated." : "Settlement batch has validation issues.", validation);
    }

    public async Task<OtaApiResponse<OtaSettlementImportResultDto>> ImportFileAsync(OtaSettlementImportRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (await _settlements.IsImportFileHashUsedAsync(request.HotelId, request.FileHash.Trim(), null, cancellationToken))
        {
            _logger.LogWarning(
                "{MetricName} duplicate settlement import file rejected for hotel {HotelId}, connection {OtaConnectionId}, hash {FileHash}",
                OtaSettlementOperationalSignals.DuplicateImport,
                request.HotelId,
                request.OtaConnectionId,
                request.FileHash);
            return Failure<OtaSettlementImportResultDto>("Settlement import file was already processed.", "OTA_SETTLEMENT_IMPORT_DUPLICATE_FILE");
        }

        var create = await CreateBatchAsync(request, actorId, cancellationToken);
        if (!create.Success || create.Data is null)
        {
            return Failure<OtaSettlementImportResultDto>(create.Message, "OTA_SETTLEMENT_IMPORT_BATCH_FAILED");
        }

        var batch = create.Data;
        var parsed = ParseLines(request, batch.BatchId);
        if (parsed.Issues.Any(issue => issue.Severity.Equals("Error", StringComparison.OrdinalIgnoreCase)))
        {
            _logger.LogWarning(
                "{MetricName} settlement import parsed with {ErrorCount} errors for batch {BatchId}",
                OtaSettlementOperationalSignals.ImportFailure,
                parsed.Issues.Count(issue => issue.Severity.Equals("Error", StringComparison.OrdinalIgnoreCase)),
                batch.BatchId);
        }

        var import = await _settlements.AddImportFileAsync(new OtaSettlementImportFileRecord
        {
            BatchId = batch.BatchId,
            HotelId = batch.HotelId,
            FileName = request.FileName.Trim(),
            ContentType = request.ContentType.Trim(),
            FileSizeBytes = request.FileSizeBytes,
            FileHash = request.FileHash.Trim(),
            ImportStatus = parsed.Issues.Any(issue => issue.Severity == "Error") ? "Failed" : "Imported",
            ParsedLineCount = parsed.Lines.Count,
            FailedLineCount = parsed.Issues.Count(issue => issue.Severity == "Error"),
            ErrorMessage = parsed.Issues.FirstOrDefault(issue => issue.Severity == "Error")?.Message
        }, cancellationToken);

        foreach (var line in parsed.Lines)
        {
            await _settlements.AddLineAsync(line, cancellationToken);
        }

        await _settlements.RecalculateBatchTotalsAsync(batch.BatchId, cancellationToken);
        await _settlements.UpdateBatchStatusAsync(batch.BatchId, parsed.Issues.Any(issue => issue.Severity == "Error") ? "Failed" : "Imported", null, actorId, cancellationToken);
        var updated = await _settlements.GetBatchAsync(batch.BatchId, cancellationToken) ?? new OtaSettlementBatchRecord { BatchId = batch.BatchId, HotelId = batch.HotelId };
        var validation = await ValidateBatchInternalAsync(updated, cancellationToken, parsed.Issues);
        await AddHistoryAsync(batch.BatchId, null, null, "Batch", "Draft", updated.BatchStatus, "Import", request.FileName, actorId, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "OtaSettlementBatch", "Import", actorId, batch.HotelId, batch.BatchId, newValue: new { request.FileName, LineCount = parsed.Lines.Count, IssueCount = parsed.Issues.Count }, cancellationToken: cancellationToken);

        return Success("Settlement import processed.", new OtaSettlementImportResultDto
        {
            Batch = await DetailAsync(updated, cancellationToken),
            ImportFile = Map(import),
            Validation = validation
        });
    }

    public async Task<OtaPagedResult<OtaSettlementLineDto>> ListLinesAsync(OtaSettlementLineQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _settlements.ListLinesAsync(new OtaSettlementLineQuery
        {
            HotelId = query.HotelId,
            BatchId = query.BatchId,
            OtaConnectionId = query.ConnectionId,
            OtaChannelId = query.OtaChannelId,
            MatchStatus = Normalize(query.MatchStatus ?? query.Status),
            PaymentCollectType = Normalize(query.PaymentCollectType),
            Search = Normalize(query.Search),
            HasDifference = query.HasDifference,
            FromDate = query.DateFrom,
            ToDate = query.DateTo,
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaSettlementLineDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<OtaSettlementLineDetailDto?> GetLineAsync(Guid lineId, bool includeRawPayload = false, CancellationToken cancellationToken = default)
    {
        var line = await _settlements.GetLineAsync(lineId, cancellationToken);
        if (line is null)
        {
            return null;
        }

        return await LineDetailAsync(line, includeRawPayload, cancellationToken);
    }

    public async Task<OtaApiResponse<OtaSettlementAutoMatchResultDto>> AutoMatchBatchAsync(Guid batchId, OtaSettlementActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var batch = await _settlements.GetBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return Failure<OtaSettlementAutoMatchResultDto>("Settlement batch was not found.", "OTA_SETTLEMENT_BATCH_NOT_FOUND");
        }

        var lines = await _settlements.ListBatchLinesAsync(batchId, cancellationToken);
        var updatedLines = new List<OtaSettlementLineDto>();
        var matched = 0;
        var mismatched = 0;
        var unmatched = 0;
        var duplicateLineIds = await MarkDuplicateLinesAsync(batchId, lines, actorId, cancellationToken);
        foreach (var duplicate in lines.Where(line => duplicateLineIds.Contains(line.LineId)))
        {
            var refreshedDuplicate = await _settlements.GetLineAsync(duplicate.LineId, cancellationToken) ?? duplicate;
            updatedLines.Add(Map(refreshedDuplicate));
            unmatched++;
        }

        foreach (var line in lines.Where(item => (item.MatchStatus is "Imported" or "Unmatched" or "Mismatched") && !duplicateLineIds.Contains(item.LineId)))
        {
            var match = await _settlements.FindBookingMatchAsync(line.HotelId, line.OtaConnectionId, line.ExternalReservationId, line.ExternalBookingNumber ?? line.BookingNumber, cancellationToken);
            if (match is null)
            {
                var missing = await UpdateLineAsync(line, null, null, null, "Unmatched", "Review", "None", "No booking match", actorId, cancellationToken);
                updatedLines.Add(Map(missing ?? line));
                unmatched++;
                continue;
            }

            var difference = line.NetAmount - match.ExpectedAmount;
            var status = Math.Abs(difference) <= MatchTolerance ? "Matched" : "Mismatched";
            var action = status == "Matched" ? "Ready" : "ReviewDifference";
            var updated = await UpdateLineAsync(line, match.BookingId, match.BookingNumber, match.ExpectedAmount, status, action, "High", match.MatchMethod, actorId, cancellationToken);
            updatedLines.Add(Map(updated ?? line));
            if (status == "Matched")
            {
                matched++;
            }
            else
            {
                mismatched++;
            }
        }

        await _settlements.RecalculateBatchTotalsAsync(batchId, cancellationToken);
        var refreshed = await _settlements.GetBatchAsync(batchId, cancellationToken);
        if (refreshed is not null && refreshed.UnmatchedLineCount == 0 && refreshed.DisputedLineCount == 0)
        {
            await _settlements.UpdateBatchStatusAsync(batchId, "Matched", null, actorId, cancellationToken);
        }
        else if (refreshed is not null && refreshed.UnmatchedLineCount > 0)
        {
            _logger.LogWarning(
                "{MetricName} settlement batch {BatchId} has {UnmatchedLineCount} unresolved lines after auto-match",
                OtaSettlementOperationalSignals.UnmatchedCriticalLines,
                batchId,
                refreshed.UnmatchedLineCount);
        }

        await AddHistoryAsync(batchId, null, null, "Batch", batch.BatchStatus, refreshed?.BatchStatus ?? batch.BatchStatus, "AutoMatch", request.Reason ?? request.Note, actorId, cancellationToken);
        return Success("Settlement auto-match completed.", new OtaSettlementAutoMatchResultDto
        {
            BatchId = batchId,
            ScannedCount = lines.Count,
            MatchedCount = matched,
            MismatchedCount = mismatched,
            UnmatchedCount = unmatched,
            UpdatedLines = updatedLines
        });
    }

    public async Task<OtaApiResponse<OtaSettlementLineDetailDto>> MatchLineAsync(Guid lineId, OtaSettlementManualMatchRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var line = await _settlements.GetLineAsync(lineId, cancellationToken);
        if (line is null)
        {
            return Failure<OtaSettlementLineDetailDto>("Settlement line was not found.", "OTA_SETTLEMENT_LINE_NOT_FOUND");
        }

        if (!RowVersionMatches(line.RowVersion, request.RowVersion))
        {
            return RowVersionConflict<OtaSettlementLineDetailDto>();
        }

        var booking = await _settlements.GetBookingMatchByBookingIdAsync(line.HotelId, line.OtaConnectionId, request.BookingId, cancellationToken);
        if (booking is null)
        {
            return Failure<OtaSettlementLineDetailDto>("Selected booking was not found for this settlement hotel and OTA connection.", "OTA_SETTLEMENT_BOOKING_SCOPE_MISMATCH");
        }

        var expected = request.PmsExpectedAmount ?? booking.ExpectedAmount;
        var status = Math.Abs(line.NetAmount - expected) <= MatchTolerance ? "Matched" : "Mismatched";
        var updated = await UpdateLineAsync(line, booking.BookingId, booking.BookingNumber, expected, status, status == "Matched" ? "Ready" : "ReviewDifference", "Manual", booking.MatchMethod, actorId, cancellationToken, request.RowVersion);
        await _settlements.RecalculateBatchTotalsAsync(line.BatchId, cancellationToken);
        await AddHistoryAsync(line.BatchId, line.LineId, null, "Line", line.MatchStatus, status, "ManualMatch", request.Reason, actorId, cancellationToken);
        return updated is null
            ? HasRowVersion(request.RowVersion)
                ? RowVersionConflict<OtaSettlementLineDetailDto>()
                : Failure<OtaSettlementLineDetailDto>("Settlement line could not be matched.", "OTA_SETTLEMENT_LINE_MATCH_FAILED")
            : Success("Settlement line matched.", await LineDetailAsync(updated, true, cancellationToken));
    }

    public async Task<OtaApiResponse<OtaSettlementLineDetailDto>> UnmatchLineAsync(Guid lineId, OtaSettlementUnmatchRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var line = await _settlements.GetLineAsync(lineId, cancellationToken);
        if (line is null)
        {
            return Failure<OtaSettlementLineDetailDto>("Settlement line was not found.", "OTA_SETTLEMENT_LINE_NOT_FOUND");
        }

        if (!RowVersionMatches(line.RowVersion, request.RowVersion))
        {
            return RowVersionConflict<OtaSettlementLineDetailDto>();
        }

        var updated = await UpdateLineAsync(line, null, null, 0, "Unmatched", "Review", null, "ManualUnmatch", actorId, cancellationToken, request.RowVersion);
        await _settlements.RecalculateBatchTotalsAsync(line.BatchId, cancellationToken);
        await AddHistoryAsync(line.BatchId, line.LineId, null, "Line", line.MatchStatus, "Unmatched", "Unmatch", request.Reason, actorId, cancellationToken);
        return updated is null
            ? HasRowVersion(request.RowVersion)
                ? RowVersionConflict<OtaSettlementLineDetailDto>()
                : Failure<OtaSettlementLineDetailDto>("Settlement line could not be unmatched.", "OTA_SETTLEMENT_LINE_UNMATCH_FAILED")
            : Success("Settlement line unmatched.", await LineDetailAsync(updated, true, cancellationToken));
    }

    public async Task<OtaApiResponse<OtaSettlementLineDetailDto>> AcceptDifferenceAsync(Guid lineId, OtaSettlementAcceptDifferenceRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var line = await _settlements.GetLineAsync(lineId, cancellationToken);
        if (line is null)
        {
            return Failure<OtaSettlementLineDetailDto>("Settlement line was not found.", "OTA_SETTLEMENT_LINE_NOT_FOUND");
        }

        if (!RowVersionMatches(line.RowVersion, request.RowVersion))
        {
            return RowVersionConflict<OtaSettlementLineDetailDto>();
        }

        if (Math.Abs(request.AcceptedDifferenceAmount) > Math.Abs(line.DifferenceAmount) + MatchTolerance)
        {
            return Failure<OtaSettlementLineDetailDto>("Accepted difference exceeds the current line difference.", "OTA_SETTLEMENT_DIFFERENCE_INVALID");
        }

        var updated = await UpdateLineAsync(line, line.BookingId, line.BookingNumber, line.PmsExpectedAmount, "DifferenceAccepted", "Accepted", line.MatchConfidence, line.MatchMethod, actorId, cancellationToken, request.RowVersion);
        await _settlements.RecalculateBatchTotalsAsync(line.BatchId, cancellationToken);
        await AddHistoryAsync(line.BatchId, line.LineId, null, "Line", line.MatchStatus, "DifferenceAccepted", "AcceptDifference", request.Reason, actorId, cancellationToken);
        return updated is null
            ? HasRowVersion(request.RowVersion)
                ? RowVersionConflict<OtaSettlementLineDetailDto>()
                : Failure<OtaSettlementLineDetailDto>("Settlement difference could not be accepted.", "OTA_SETTLEMENT_ACCEPT_DIFFERENCE_FAILED")
            : Success("Settlement difference accepted.", await LineDetailAsync(updated, true, cancellationToken));
    }

    public async Task<OtaPagedResult<OtaSettlementDisputeDto>> ListDisputesAsync(OtaSettlementDisputeQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _settlements.ListDisputesAsync(new OtaSettlementDisputeQuery
        {
            HotelId = query.HotelId,
            BatchId = query.BatchId,
            LineId = query.LineId,
            DisputeStatus = Normalize(query.DisputeStatus ?? query.Status),
            Search = Normalize(query.Search),
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaSettlementDisputeDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<OtaApiResponse<OtaSettlementDisputeDto>> CreateDisputeAsync(OtaSettlementDisputeRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var line = await _settlements.GetLineAsync(request.LineId, cancellationToken);
        if (line is null)
        {
            return Failure<OtaSettlementDisputeDto>("Settlement line was not found.", "OTA_SETTLEMENT_LINE_NOT_FOUND");
        }

        if (!RowVersionMatches(line.RowVersion, request.RowVersion))
        {
            return RowVersionConflict<OtaSettlementDisputeDto>();
        }

        var dispute = await _settlements.CreateDisputeAsync(new OtaSettlementDisputeRecord
        {
            LineId = line.LineId,
            BatchId = line.BatchId,
            HotelId = line.HotelId,
            DisputeType = request.DisputeType.Trim(),
            DisputeAmount = request.DisputeAmount,
            DisputeStatus = "Open",
            Reason = request.Reason.Trim(),
            OtaTicketReference = Normalize(request.OtaTicketReference)
        }, actorId, cancellationToken);

        await _settlements.RecalculateBatchTotalsAsync(line.BatchId, cancellationToken);
        await _settlements.UpdateBatchStatusAsync(line.BatchId, "Disputed", null, actorId, cancellationToken);
        await AddHistoryAsync(line.BatchId, line.LineId, dispute.DisputeId, "Dispute", null, "Open", "CreateDispute", request.Reason, actorId, cancellationToken);
        return Success("Settlement dispute created.", Map(dispute));
    }

    public async Task<OtaApiResponse<OtaSettlementDisputeDto>> UpdateDisputeAsync(Guid disputeId, OtaSettlementDisputeUpdateRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var updated = await _settlements.UpdateDisputeAsync(new UpdateOtaSettlementDisputeCommand
        {
            DisputeId = disputeId,
            DisputeStatus = request.DisputeStatus.Trim(),
            OtaTicketReference = Normalize(request.OtaTicketReference),
            ResolutionNote = Normalize(request.ResolutionNote),
            ActorId = actorId,
            ExpectedRowVersion = Normalize(request.RowVersion)
        }, cancellationToken);

        if (updated is null)
        {
            if (HasRowVersion(request.RowVersion))
            {
                return RowVersionConflict<OtaSettlementDisputeDto>();
            }

            return Failure<OtaSettlementDisputeDto>("Settlement dispute was not found.", "OTA_SETTLEMENT_DISPUTE_NOT_FOUND");
        }

        if (updated.DisputeStatus is "Resolved" or "Rejected" or "Cancelled")
        {
            var line = await _settlements.GetLineAsync(updated.LineId, cancellationToken);
            if (line is not null)
            {
                var lineStatus = updated.DisputeStatus == "Resolved" ? "DifferenceAccepted" : "Mismatched";
                var action = updated.DisputeStatus == "Resolved" ? "DisputeResolved" : "DisputeClosed";
                var suggestedAction = updated.DisputeStatus == "Resolved" ? "Accepted" : "ReviewDifference";
                await UpdateLineAsync(line, line.BookingId, line.BookingNumber, line.PmsExpectedAmount, lineStatus, suggestedAction, line.MatchConfidence, action, actorId, cancellationToken);
            }
        }

        await _settlements.RecalculateBatchTotalsAsync(updated.BatchId, cancellationToken);
        await AddHistoryAsync(updated.BatchId, updated.LineId, updated.DisputeId, "Dispute", null, updated.DisputeStatus, "UpdateDispute", request.ResolutionNote, actorId, cancellationToken);
        return Success("Settlement dispute updated.", Map(updated));
    }

    public Task<OtaApiResponse<OtaSettlementBankMatchDto>> BankMatchAsync(Guid batchId, OtaSettlementBankMatchRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        BankMatchInternalAsync(batchId, request, manual: false, actorId, cancellationToken);

    public Task<OtaApiResponse<OtaSettlementBankMatchDto>> ManualBankMatchAsync(Guid batchId, OtaSettlementManualBankMatchRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        BankMatchInternalAsync(batchId, request, manual: true, actorId, cancellationToken);

    public async Task<OtaApiResponse<OtaSettlementBatchDetailDto>> MarkReadyAsync(Guid batchId, OtaSettlementActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var batch = await _settlements.GetBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return Failure<OtaSettlementBatchDetailDto>("Settlement batch was not found.", "OTA_SETTLEMENT_BATCH_NOT_FOUND");
        }

        if (batch.UnmatchedLineCount > 0)
        {
            _logger.LogWarning(
                "{MetricName} settlement batch {BatchId} blocked from posting with {UnmatchedLineCount} unresolved lines",
                OtaSettlementOperationalSignals.UnmatchedCriticalLines,
                batchId,
                batch.UnmatchedLineCount);
            return Failure<OtaSettlementBatchDetailDto>("Resolve unmatched and mismatched settlement lines before posting.", "OTA_SETTLEMENT_READY_UNMATCHED_LINES");
        }

        if (batch.DisputedLineCount > 0)
        {
            _logger.LogWarning(
                "{MetricName} settlement batch {BatchId} blocked from posting with {DisputedLineCount} open disputes",
                OtaSettlementOperationalSignals.OpenDisputes,
                batchId,
                batch.DisputedLineCount);
            return Failure<OtaSettlementBatchDetailDto>("Resolve open settlement disputes before posting.", "OTA_SETTLEMENT_READY_OPEN_DISPUTES");
        }

        var bankMatches = await _settlements.ListBankMatchesAsync(batchId, cancellationToken);
        if (bankMatches.Count == 0)
        {
            return Failure<OtaSettlementBatchDetailDto>("Bank match is required before posting.", "OTA_SETTLEMENT_READY_BANK_MATCH_REQUIRED");
        }

        if (!RowVersionMatches(batch.RowVersion, request.RowVersion))
        {
            return RowVersionConflict<OtaSettlementBatchDetailDto>();
        }

        var updated = await _settlements.UpdateBatchStatusAsync(batchId, "ReadyForPosting", "Ready", actorId, cancellationToken, Normalize(request.RowVersion));
        await AddHistoryAsync(batchId, null, null, "Batch", batch.BatchStatus, "ReadyForPosting", "MarkReady", request.Reason ?? request.Note, actorId, cancellationToken);
        return updated is null
            ? HasRowVersion(request.RowVersion)
                ? RowVersionConflict<OtaSettlementBatchDetailDto>()
                : Failure<OtaSettlementBatchDetailDto>("Settlement batch could not be marked ready.", "OTA_SETTLEMENT_READY_FAILED")
            : Success("Settlement batch marked ready for posting.", await DetailAsync(updated, cancellationToken));
    }

    public async Task<OtaApiResponse<OtaSettlementAccountingPostingDto>> PostAccountingAsync(Guid batchId, OtaSettlementPostAccountingRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var batch = await _settlements.GetBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return Failure<OtaSettlementAccountingPostingDto>("Settlement batch was not found.", "OTA_SETTLEMENT_BATCH_NOT_FOUND");
        }

        if (!RowVersionMatches(batch.RowVersion, request.RowVersion))
        {
            return RowVersionConflict<OtaSettlementAccountingPostingDto>();
        }

        var latest = await _settlements.GetLatestPostingAsync(batchId, cancellationToken);
        if (latest is not null && latest.PostingStatus is "Posted" or "Queued")
        {
            return Success("Settlement accounting was already queued or posted.", Map(latest));
        }

        if (batch.PostingStatus is not ("Ready" or "Failed") && batch.BatchStatus != "ReadyForPosting")
        {
            return Failure<OtaSettlementAccountingPostingDto>("Settlement batch must be ready for posting.", "OTA_SETTLEMENT_POSTING_NOT_READY");
        }

        var posting = await _settlements.CreateAccountingPostingAsync(new OtaSettlementAccountingPostingRecord
        {
            BatchId = batch.BatchId,
            HotelId = batch.HotelId,
            PostingDate = request.PostingDate,
            PostingStatus = "Queued"
        }, actorId, cancellationToken);

        try
        {
            var queue = await _postingService.QueueSourceAsync(new SourcePostingRequest
            {
                HotelId = batch.HotelId,
                SourceId = batch.BatchId,
                SourceType = "OtaSettlementBatch",
                EventCode = "OTA_SETTLEMENT_POSTED",
                SourceDocumentNumber = batch.BatchNumber,
                PostingDate = request.PostingDate,
                Amount = batch.NetAmount,
                TaxableAmount = Math.Max(0, batch.GrossAmount - batch.TaxAmount),
                TaxAmount = batch.TaxAmount,
                CashBankAmount = batch.BankMatchedAmount > 0 ? batch.BankMatchedAmount : batch.NetAmount,
                PartyType = "OTA",
                PaymentMethod = "BankTransfer",
                ReferenceNumber = batch.ExternalSettlementId ?? batch.BatchNumber
            }, actorId, request.ProcessNow, cancellationToken);

            var status = queue.JournalEntryId.HasValue ? "Posted" : queue.QueueStatus == "Failed" ? "Failed" : "Queued";
            var updated = await _settlements.UpdateAccountingPostingStatusAsync(posting.AccountingPostingId, status, queue.AccountingPostingQueueId, queue.JournalEntryId, queue.LastErrorMessage, cancellationToken)
                ?? posting;
            await _settlements.UpdateBatchStatusAsync(batchId, status == "Posted" ? "Posted" : batch.BatchStatus, status, actorId, cancellationToken);
            await AddHistoryAsync(batchId, null, null, "Batch", batch.BatchStatus, status == "Posted" ? "Posted" : batch.BatchStatus, "PostAccounting", request.Reason ?? request.Note, actorId, cancellationToken);
            return Success(status == "Posted" ? "Settlement accounting posted." : "Settlement accounting queued.", Map(updated));
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "{MetricName} settlement accounting failed for batch {BatchId}",
                OtaSettlementOperationalSignals.PostingFailure,
                batchId);
            var failed = await _settlements.UpdateAccountingPostingStatusAsync(posting.AccountingPostingId, "Failed", null, null, ex.Message, cancellationToken) ?? posting;
            await _settlements.UpdateBatchStatusAsync(batchId, batch.BatchStatus, "Failed", actorId, cancellationToken);
            return Failure<OtaSettlementAccountingPostingDto>($"Settlement accounting failed: {ex.Message}", "OTA_SETTLEMENT_POSTING_FAILED", Map(failed));
        }
    }

    public async Task<OtaApiResponse<OtaSettlementBatchDetailDto>> CloseBatchAsync(Guid batchId, OtaSettlementActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var batch = await _settlements.GetBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return Failure<OtaSettlementBatchDetailDto>("Settlement batch was not found.", "OTA_SETTLEMENT_BATCH_NOT_FOUND");
        }

        if (batch.PostingStatus != "Posted")
        {
            return Failure<OtaSettlementBatchDetailDto>("Post settlement accounting before closing the batch.", "OTA_SETTLEMENT_CLOSE_POSTING_REQUIRED");
        }

        if (!RowVersionMatches(batch.RowVersion, request.RowVersion))
        {
            return RowVersionConflict<OtaSettlementBatchDetailDto>();
        }

        var updated = await _settlements.UpdateBatchStatusAsync(batchId, "Closed", "Posted", actorId, cancellationToken, Normalize(request.RowVersion));
        await AddHistoryAsync(batchId, null, null, "Batch", batch.BatchStatus, "Closed", "Close", request.Reason ?? request.Note, actorId, cancellationToken);
        return updated is null
            ? HasRowVersion(request.RowVersion)
                ? RowVersionConflict<OtaSettlementBatchDetailDto>()
                : Failure<OtaSettlementBatchDetailDto>("Settlement batch could not be closed.", "OTA_SETTLEMENT_CLOSE_FAILED")
            : Success("Settlement batch closed.", await DetailAsync(updated, cancellationToken));
    }

    public async Task<OtaSettlementSummaryReportDto> GetSummaryReportAsync(OtaSettlementReportQueryDto query, CancellationToken cancellationToken = default)
    {
        var totals = await GetDashboardAsync(new OtaSettlementDashboardQueryDto
        {
            HotelId = query.HotelId,
            ConnectionId = query.ConnectionId,
            OtaChannelId = query.OtaChannelId,
            Status = query.Status,
            Search = query.Search,
            DateFrom = query.DateFrom,
            DateTo = query.DateTo,
            Page = query.Page,
            PageSize = query.PageSize
        }, cancellationToken);
        var batches = await ListBatchesAsync(new OtaSettlementBatchQueryDto
        {
            HotelId = query.HotelId,
            ConnectionId = query.ConnectionId,
            OtaChannelId = query.OtaChannelId,
            Status = query.Status,
            Search = query.Search,
            DateFrom = query.DateFrom,
            DateTo = query.DateTo,
            Page = 1,
            PageSize = 200
        }, cancellationToken);

        return new OtaSettlementSummaryReportDto
        {
            Totals = totals,
            Batches = batches.Items
        };
    }

    public async Task<OtaPagedResult<OtaSettlementLineDto>> GetUnmatchedReportAsync(OtaSettlementReportQueryDto query, CancellationToken cancellationToken = default)
    {
        var matchStatus = Normalize(query.MatchStatus ?? query.Status);
        var result = await _settlements.ListLinesAsync(new OtaSettlementLineQuery
        {
            HotelId = query.HotelId,
            BatchId = query.BatchId,
            OtaConnectionId = query.ConnectionId,
            OtaChannelId = query.OtaChannelId,
            MatchStatus = matchStatus,
            UnresolvedOnly = matchStatus is null,
            Search = query.Search,
            FromDate = query.DateFrom,
            ToDate = query.DateTo,
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaSettlementLineDto>
        {
            Items = result.Items.Select(Map).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    private async Task<OtaApiResponse<OtaSettlementBankMatchDto>> BankMatchInternalAsync(Guid batchId, OtaSettlementBankMatchRequest request, bool manual, Guid actorId, CancellationToken cancellationToken)
    {
        var batch = await _settlements.GetBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return Failure<OtaSettlementBankMatchDto>("Settlement batch was not found.", "OTA_SETTLEMENT_BATCH_NOT_FOUND");
        }

        if (!RowVersionMatches(batch.RowVersion, request.RowVersion))
        {
            return RowVersionConflict<OtaSettlementBankMatchDto>();
        }

        if (!request.CashBankLedgerEntryId.HasValue)
        {
            _logger.LogWarning(
                "{MetricName} settlement bank match rejected for batch {BatchId}: missing ledger entry",
                OtaSettlementOperationalSignals.BankMatchFailure,
                batchId);
            return Failure<OtaSettlementBankMatchDto>("Cash/bank ledger entry is required for settlement bank matching.", "OTA_SETTLEMENT_BANK_LEDGER_REQUIRED");
        }

        var ledger = await _financeRepository.GetCashBankLedgerEntryAsync(request.CashBankLedgerEntryId.Value, cancellationToken);
        if (ledger is null || ledger.HotelId != batch.HotelId)
        {
            _logger.LogWarning(
                "{MetricName} settlement bank match rejected for batch {BatchId}: ledger entry {CashBankLedgerEntryId} was not found for hotel {HotelId}",
                OtaSettlementOperationalSignals.BankMatchFailure,
                batchId,
                request.CashBankLedgerEntryId,
                batch.HotelId);
            return Failure<OtaSettlementBankMatchDto>("Selected cash/bank ledger entry was not found for this hotel.", "OTA_SETTLEMENT_BANK_LEDGER_NOT_FOUND");
        }

        if (await _settlements.IsBankReferenceUsedAsync(batch.HotelId, request.BankReferenceNumber.Trim(), batchId, cancellationToken))
        {
            _logger.LogWarning(
                "{MetricName} duplicate bank reference {BankReferenceNumber} rejected for batch {BatchId}",
                OtaSettlementOperationalSignals.BankMatchFailure,
                request.BankReferenceNumber,
                batchId);
            return Failure<OtaSettlementBankMatchDto>("Bank reference is already linked to another settlement batch.", "OTA_SETTLEMENT_BANK_REFERENCE_DUPLICATE");
        }

        var ledgerAmount = CashBankLedgerAmount(ledger);
        if (Math.Abs(ledgerAmount - request.BankAmount) > MatchTolerance)
        {
            _logger.LogWarning(
                "{MetricName} settlement bank amount {BankAmount} does not match ledger amount {LedgerAmount} for batch {BatchId}",
                OtaSettlementOperationalSignals.BankMatchFailure,
                request.BankAmount,
                ledgerAmount,
                batchId);
            return Failure<OtaSettlementBankMatchDto>("Bank amount does not match the selected cash/bank ledger entry.", "OTA_SETTLEMENT_BANK_LEDGER_AMOUNT_MISMATCH");
        }

        if (!string.IsNullOrWhiteSpace(ledger.ReferenceNumber) &&
            !ledger.ReferenceNumber.Equals(request.BankReferenceNumber.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                "{MetricName} settlement bank reference {BankReferenceNumber} does not match ledger reference {LedgerReferenceNumber} for batch {BatchId}",
                OtaSettlementOperationalSignals.BankMatchFailure,
                request.BankReferenceNumber,
                ledger.ReferenceNumber,
                batchId);
            return Failure<OtaSettlementBankMatchDto>("Bank reference does not match the selected cash/bank ledger entry.", "OTA_SETTLEMENT_BANK_LEDGER_REFERENCE_MISMATCH");
        }

        if (Math.Abs(ledger.TransactionDate.DayNumber - request.BankDate.DayNumber) > BankDateToleranceDays)
        {
            _logger.LogWarning(
                "{MetricName} settlement bank date {BankDate} is outside tolerance for ledger date {LedgerDate} on batch {BatchId}",
                OtaSettlementOperationalSignals.BankMatchFailure,
                request.BankDate,
                ledger.TransactionDate,
                batchId);
            return Failure<OtaSettlementBankMatchDto>("Bank date is outside the cash/bank ledger entry date tolerance.", "OTA_SETTLEMENT_BANK_LEDGER_DATE_MISMATCH");
        }

        var difference = request is OtaSettlementManualBankMatchRequest manualRequest
            ? manualRequest.DifferenceAmount
            : batch.NetAmount - request.BankAmount;
        if (request is OtaSettlementManualBankMatchRequest && Math.Abs(difference - (batch.NetAmount - request.BankAmount)) > MatchTolerance)
        {
            _logger.LogWarning(
                "{MetricName} manual bank difference {DifferenceAmount} does not match batch {BatchId} calculated difference {CalculatedDifference}",
                OtaSettlementOperationalSignals.BankMatchFailure,
                difference,
                batchId,
                batch.NetAmount - request.BankAmount);
            return Failure<OtaSettlementBankMatchDto>("Manual bank difference does not match the settlement and bank amounts.", "OTA_SETTLEMENT_BANK_MANUAL_DIFFERENCE_INVALID");
        }

        if (!manual && Math.Abs(difference) > MatchTolerance)
        {
            _logger.LogWarning(
                "{MetricName} settlement bank amount mismatch for batch {BatchId}: difference {DifferenceAmount}",
                OtaSettlementOperationalSignals.BankMatchFailure,
                batchId,
                difference);
            return Failure<OtaSettlementBankMatchDto>("Bank amount does not match settlement net amount. Use manual bank match with a reason for controlled differences.", "OTA_SETTLEMENT_BANK_AMOUNT_MISMATCH");
        }

        var record = await _settlements.CreateBankMatchAsync(new OtaSettlementBankMatchRecord
        {
            BatchId = batchId,
            HotelId = batch.HotelId,
            CashBankLedgerEntryId = request.CashBankLedgerEntryId,
            BankDate = request.BankDate,
            BankAmount = request.BankAmount,
            DifferenceAmount = difference,
            BankReferenceNumber = request.BankReferenceNumber.Trim(),
            MatchStatus = manual ? "ManualDifference" : "Matched",
            Reason = Normalize(request.Reason)
        }, actorId, cancellationToken);

        await AddHistoryAsync(batchId, null, null, "Batch", batch.BatchStatus, batch.BatchStatus, manual ? "ManualBankMatch" : "BankMatch", request.Reason, actorId, cancellationToken);
        return Success(manual ? "Manual bank match recorded." : "Bank match recorded.", Map(record));
    }

    private async Task<OtaSettlementBatchDetailDto> DetailAsync(OtaSettlementBatchRecord batch, CancellationToken cancellationToken)
    {
        var detail = MapDetail(batch);
        detail.ImportFiles = (await _settlements.ListImportFilesAsync(batch.BatchId, cancellationToken)).Select(Map).ToList();
        detail.Lines = (await _settlements.ListBatchLinesAsync(batch.BatchId, cancellationToken)).Select(Map).ToList();
        detail.BankMatches = (await _settlements.ListBankMatchesAsync(batch.BatchId, cancellationToken)).Select(Map).ToList();
        detail.AccountingPostings = (await _settlements.ListAccountingPostingsAsync(batch.BatchId, cancellationToken)).Select(Map).ToList();
        detail.StatusHistory = (await _settlements.ListStatusHistoryAsync(batch.BatchId, null, null, cancellationToken)).Select(Map).ToList();
        return detail;
    }

    private async Task<OtaSettlementLineDetailDto> LineDetailAsync(OtaSettlementLineRecord line, bool includeRawPayload, CancellationToken cancellationToken)
    {
        var detail = MapDetail(line);
        if (!includeRawPayload)
        {
            detail.RawSourceJson = null;
        }

        detail.Deductions = (await _settlements.ListDeductionsAsync(line.LineId, cancellationToken)).Select(Map).ToList();
        detail.Disputes = (await _settlements.ListLineDisputesAsync(line.LineId, cancellationToken)).Select(Map).ToList();
        detail.StatusHistory = (await _settlements.ListStatusHistoryAsync(null, line.LineId, null, cancellationToken)).Select(Map).ToList();
        return detail;
    }

    private async Task<OtaSettlementLineRecord?> UpdateLineAsync(
        OtaSettlementLineRecord line,
        Guid? bookingId,
        string? bookingNumber,
        decimal? pmsExpectedAmount,
        string status,
        string? suggestedAction,
        string? confidence,
        string? method,
        Guid actorId,
        CancellationToken cancellationToken,
        string? expectedRowVersion = null)
    {
        var updated = await _settlements.UpdateLineMatchAsync(new UpdateOtaSettlementLineMatchCommand
        {
            LineId = line.LineId,
            BookingId = bookingId,
            BookingNumber = bookingNumber,
            PmsExpectedAmount = pmsExpectedAmount,
            MatchStatus = status,
            SuggestedAction = suggestedAction,
            MatchConfidence = confidence,
            MatchMethod = method,
            ActorId = actorId,
            ExpectedRowVersion = Normalize(expectedRowVersion)
        }, cancellationToken);
        if (updated is not null)
        {
            await AddHistoryAsync(line.BatchId, line.LineId, null, "Line", line.MatchStatus, status, method ?? "UpdateLine", null, actorId, cancellationToken);
        }

        return updated;
    }

    private async Task<HashSet<Guid>> MarkDuplicateLinesAsync(Guid batchId, IReadOnlyList<OtaSettlementLineRecord> lines, Guid actorId, CancellationToken cancellationToken)
    {
        var duplicateIds = new HashSet<Guid>();
        foreach (var group in DuplicateGroups(lines))
        {
            foreach (var line in group)
            {
                duplicateIds.Add(line.LineId);
                if (line.MatchStatus == "Duplicate")
                {
                    continue;
                }

                await UpdateLineAsync(line, line.BookingId, line.BookingNumber, line.PmsExpectedAmount, "Duplicate", "ReviewDuplicate", "Low", "DuplicateLine", actorId, cancellationToken);
            }

            _logger.LogWarning(
                "{MetricName} settlement batch {BatchId} has duplicate line key {DuplicateKey} across {DuplicateCount} lines",
                OtaSettlementOperationalSignals.UnmatchedCriticalLines,
                batchId,
                DuplicateKey(group.First()) ?? "unknown",
                group.Count());
        }

        return duplicateIds;
    }

    private async Task<OtaSettlementValidationResultDto> ValidateBatchInternalAsync(OtaSettlementBatchRecord batch, CancellationToken cancellationToken, IReadOnlyList<OtaSettlementValidationIssueDto>? existingIssues = null)
    {
        var lines = await _settlements.ListBatchLinesAsync(batch.BatchId, cancellationToken);
        var issues = new List<OtaSettlementValidationIssueDto>();
        if (existingIssues is not null)
        {
            issues.AddRange(existingIssues);
        }

        if (lines.Count == 0)
        {
            issues.Add(new OtaSettlementValidationIssueDto { Code = "NO_LINES", Message = "Settlement batch has no lines." });
        }

        var calculatedNet = lines.Sum(line => line.NetAmount);
        var difference = batch.NetAmount - calculatedNet;
        if (Math.Abs(difference) > MatchTolerance)
        {
            issues.Add(new OtaSettlementValidationIssueDto
            {
                Code = "NET_TOTAL_MISMATCH",
                Message = $"Header net amount {batch.NetAmount} differs from line total {calculatedNet}.",
                Severity = "Error"
            });
        }

        foreach (var line in lines.Where(line => line.NetAmount < 0 || line.GrossAmount < 0))
        {
            issues.Add(new OtaSettlementValidationIssueDto
            {
                LineNumber = line.LineNumber,
                Code = "NEGATIVE_AMOUNT",
                Message = "Settlement line amount cannot be negative."
            });
        }

        foreach (var group in DuplicateGroups(lines))
        {
            issues.Add(new OtaSettlementValidationIssueDto
            {
                LineNumber = group.Min(line => line.LineNumber),
                Code = "DUPLICATE_SETTLEMENT_LINE",
                Message = $"Settlement lines share duplicate reservation key {DuplicateKey(group.First())}.",
                Severity = "Error"
            });
        }

        return new OtaSettlementValidationResultDto
        {
            IsValid = issues.All(issue => !issue.Severity.Equals("Error", StringComparison.OrdinalIgnoreCase)),
            HeaderNetAmount = batch.NetAmount,
            CalculatedNetAmount = calculatedNet,
            DifferenceAmount = difference,
            LineCount = lines.Count,
            ErrorCount = issues.Count(issue => issue.Severity.Equals("Error", StringComparison.OrdinalIgnoreCase)),
            Issues = issues
        };
    }

    private ParsedSettlementLines ParseLines(OtaSettlementImportRequest request, Guid batchId)
    {
        var lines = new List<OtaSettlementLineRecord>();
        var issues = new List<OtaSettlementValidationIssueDto>();
        var rows = request.FileContent.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var start = request.HasHeaderRow && rows.Length > 0 ? 1 : 0;
        for (var index = start; index < rows.Length; index++)
        {
            var columns = SplitCsv(rows[index]);
            if (columns.Count < 8)
            {
                issues.Add(new OtaSettlementValidationIssueDto { LineNumber = index + 1, Code = "IMPORT_ROW_TOO_SHORT", Message = "Settlement row does not have the required columns." });
                continue;
            }

            try
            {
                var gross = Money(columns.ElementAtOrDefault(7));
                var commission = Money(columns.ElementAtOrDefault(8));
                var tax = Money(columns.ElementAtOrDefault(9));
                var tds = Money(columns.ElementAtOrDefault(10));
                var net = columns.Count > 11 ? Money(columns.ElementAtOrDefault(11)) : gross - commission - tds;
                lines.Add(new OtaSettlementLineRecord
                {
                    BatchId = batchId,
                    HotelId = request.HotelId,
                    OtaConnectionId = request.OtaConnectionId,
                    LineNumber = lines.Count + 1,
                    ExternalReservationId = Normalize(columns.ElementAtOrDefault(0)),
                    ExternalBookingNumber = Normalize(columns.ElementAtOrDefault(1)),
                    BookingNumber = Normalize(columns.ElementAtOrDefault(2)),
                    GuestName = MaskGuestName(columns.ElementAtOrDefault(3)),
                    CheckInDate = Date(columns.ElementAtOrDefault(4)),
                    CheckOutDate = Date(columns.ElementAtOrDefault(5)),
                    PaymentCollectType = Normalize(columns.ElementAtOrDefault(6)),
                    GrossAmount = gross,
                    CommissionAmount = commission,
                    TaxAmount = tax,
                    TdsAmount = tds,
                    NetAmount = net,
                    PmsExpectedAmount = 0,
                    DifferenceAmount = net,
                    MatchStatus = "Imported",
                    SuggestedAction = "AutoMatch",
                    RawSourceJson = JsonSerializer.Serialize(new
                    {
                        externalReservationId = MaskSensitiveText(columns.ElementAtOrDefault(0)),
                        externalBookingNumber = MaskSensitiveText(columns.ElementAtOrDefault(1)),
                        bookingNumber = MaskSensitiveText(columns.ElementAtOrDefault(2)),
                        guestName = MaskGuestName(columns.ElementAtOrDefault(3)),
                        paymentCollectType = MaskSensitiveText(columns.ElementAtOrDefault(6)),
                        gross,
                        commission,
                        tax,
                        tds,
                        net
                    })
                });
            }
            catch (FormatException ex)
            {
                issues.Add(new OtaSettlementValidationIssueDto { LineNumber = index + 1, Code = "IMPORT_ROW_PARSE_FAILED", Message = ex.Message });
            }
        }

        foreach (var group in DuplicateGroups(lines))
        {
            foreach (var line in group)
            {
                line.MatchStatus = "Duplicate";
                line.SuggestedAction = "ReviewDuplicate";
                line.MatchConfidence = "Low";
                line.MatchMethod = "DuplicateLine";
            }

            issues.Add(new OtaSettlementValidationIssueDto
            {
                LineNumber = group.Min(line => line.LineNumber),
                Code = "DUPLICATE_SETTLEMENT_LINE",
                Message = $"Settlement import contains duplicate reservation key {DuplicateKey(group.First())}.",
                Severity = "Error"
            });
        }

        return new ParsedSettlementLines(lines, issues);
    }

    private static IReadOnlyList<IGrouping<string, OtaSettlementLineRecord>> DuplicateGroups(IEnumerable<OtaSettlementLineRecord> lines) =>
        lines.Select(line => new { Line = line, Key = DuplicateKey(line) })
            .Where(item => item.Key is not null)
            .GroupBy(item => item.Key!, item => item.Line)
            .Where(group => group.Count() > 1)
            .ToList();

    private static string? DuplicateKey(OtaSettlementLineRecord line)
    {
        if (!string.IsNullOrWhiteSpace(line.ExternalReservationId))
        {
            return $"reservation:{line.OtaConnectionId}:{line.ExternalReservationId.Trim().ToUpperInvariant()}";
        }

        if (!string.IsNullOrWhiteSpace(line.ExternalBookingNumber))
        {
            return $"external-booking:{line.OtaConnectionId}:{line.ExternalBookingNumber.Trim().ToUpperInvariant()}";
        }

        if (!string.IsNullOrWhiteSpace(line.BookingNumber))
        {
            return $"booking:{line.OtaConnectionId}:{line.BookingNumber.Trim().ToUpperInvariant()}";
        }

        return null;
    }

    private static decimal CashBankLedgerAmount(CashBankLedgerEntryRecord record) =>
        Math.Round(record.CreditAmount > 0 ? record.CreditAmount : record.DebitAmount, 2);

    private async Task AddHistoryAsync(Guid? batchId, Guid? lineId, Guid? disputeId, string entityType, string? fromStatus, string toStatus, string action, string? note, Guid actorId, CancellationToken cancellationToken) =>
        await _settlements.AddStatusHistoryAsync(new OtaSettlementStatusHistoryRecord
        {
            BatchId = batchId,
            LineId = lineId,
            DisputeId = disputeId,
            EntityType = entityType,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            Action = action,
            Note = Normalize(note),
            CreatedBy = actorId
        }, cancellationToken);

    private static OtaSettlementBatchDto Map(OtaSettlementBatchRecord record) => new()
    {
        BatchId = record.BatchId,
        HotelId = record.HotelId,
        OtaConnectionId = record.OtaConnectionId,
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        ChannelName = record.ChannelName,
        BatchNumber = record.BatchNumber,
        ExternalSettlementId = record.ExternalSettlementId,
        SettlementPeriodFrom = record.SettlementPeriodFrom,
        SettlementPeriodTo = record.SettlementPeriodTo,
        SettlementDate = record.SettlementDate,
        CurrencyCode = record.CurrencyCode,
        GrossAmount = record.GrossAmount,
        CommissionAmount = record.CommissionAmount,
        TaxAmount = record.TaxAmount,
        TdsAmount = record.TdsAmount,
        NetAmount = record.NetAmount,
        BankMatchedAmount = record.BankMatchedAmount,
        DifferenceAmount = record.DifferenceAmount,
        LineCount = record.LineCount,
        MatchedLineCount = record.MatchedLineCount,
        UnmatchedLineCount = record.UnmatchedLineCount,
        DisputedLineCount = record.DisputedLineCount,
        BatchStatus = record.BatchStatus,
        PostingStatus = record.PostingStatus,
        AccountingPostingQueueId = record.AccountingPostingQueueId,
        JournalEntryId = record.JournalEntryId,
        RowVersion = record.RowVersion,
        CreatedOnUtc = record.CreatedOnUtc,
        UpdatedOnUtc = record.UpdatedOnUtc
    };

    private static OtaSettlementBatchDetailDto MapDetail(OtaSettlementBatchRecord record)
    {
        var dto = new OtaSettlementBatchDetailDto();
        var mapped = Map(record);
        foreach (var property in typeof(OtaSettlementBatchDto).GetProperties())
        {
            property.SetValue(dto, property.GetValue(mapped));
        }
        return dto;
    }

    private static OtaSettlementImportFileDto Map(OtaSettlementImportFileRecord record) => new()
    {
        ImportFileId = record.ImportFileId,
        BatchId = record.BatchId,
        HotelId = record.HotelId,
        FileName = record.FileName,
        ContentType = record.ContentType,
        FileSizeBytes = record.FileSizeBytes,
        FileHash = record.FileHash,
        ImportStatus = record.ImportStatus,
        ParsedLineCount = record.ParsedLineCount,
        FailedLineCount = record.FailedLineCount,
        ErrorMessage = record.ErrorMessage,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static OtaSettlementLineDto Map(OtaSettlementLineRecord record) => new()
    {
        LineId = record.LineId,
        BatchId = record.BatchId,
        HotelId = record.HotelId,
        OtaConnectionId = record.OtaConnectionId,
        LineNumber = record.LineNumber,
        ExternalReservationId = record.ExternalReservationId,
        ExternalBookingNumber = record.ExternalBookingNumber,
        BookingNumber = record.BookingNumber,
        BookingId = record.BookingId,
        GuestName = record.GuestName,
        CheckInDate = record.CheckInDate,
        CheckOutDate = record.CheckOutDate,
        PaymentCollectType = record.PaymentCollectType,
        GrossAmount = record.GrossAmount,
        CommissionAmount = record.CommissionAmount,
        TaxAmount = record.TaxAmount,
        TdsAmount = record.TdsAmount,
        NetAmount = record.NetAmount,
        PmsExpectedAmount = record.PmsExpectedAmount,
        DifferenceAmount = record.DifferenceAmount,
        MatchStatus = record.MatchStatus,
        SuggestedAction = record.SuggestedAction,
        MatchConfidence = record.MatchConfidence,
        MatchMethod = record.MatchMethod,
        RawSourceJson = record.RawSourceJson,
        RowVersion = record.RowVersion,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static OtaSettlementLineDetailDto MapDetail(OtaSettlementLineRecord record)
    {
        var dto = new OtaSettlementLineDetailDto();
        var mapped = Map(record);
        foreach (var property in typeof(OtaSettlementLineDto).GetProperties())
        {
            property.SetValue(dto, property.GetValue(mapped));
        }
        return dto;
    }

    private static OtaSettlementDeductionDto Map(OtaSettlementDeductionRecord record) => new()
    {
        DeductionId = record.DeductionId,
        LineId = record.LineId,
        BatchId = record.BatchId,
        DeductionType = record.DeductionType,
        DeductionLabel = record.DeductionLabel,
        Amount = record.Amount,
        TaxTreatment = record.TaxTreatment,
        AccountMappingKey = record.AccountMappingKey
    };

    private static OtaSettlementDisputeDto Map(OtaSettlementDisputeRecord record) => new()
    {
        DisputeId = record.DisputeId,
        LineId = record.LineId,
        BatchId = record.BatchId,
        HotelId = record.HotelId,
        DisputeType = record.DisputeType,
        DisputeAmount = record.DisputeAmount,
        DisputeStatus = record.DisputeStatus,
        Reason = record.Reason,
        OtaTicketReference = record.OtaTicketReference,
        ResolutionNote = record.ResolutionNote,
        CreatedBy = record.CreatedBy,
        CreatedOnUtc = record.CreatedOnUtc,
        ResolvedBy = record.ResolvedBy,
        ResolvedOnUtc = record.ResolvedOnUtc,
        RowVersion = record.RowVersion
    };

    private static OtaSettlementBankMatchDto Map(OtaSettlementBankMatchRecord record) => new()
    {
        BankMatchId = record.BankMatchId,
        BatchId = record.BatchId,
        HotelId = record.HotelId,
        CashBankLedgerEntryId = record.CashBankLedgerEntryId,
        BankDate = record.BankDate,
        BankAmount = record.BankAmount,
        DifferenceAmount = record.DifferenceAmount,
        BankReferenceNumber = record.BankReferenceNumber,
        MatchStatus = record.MatchStatus,
        Reason = record.Reason,
        CreatedBy = record.CreatedBy,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static OtaSettlementAccountingPostingDto Map(OtaSettlementAccountingPostingRecord record) => new()
    {
        AccountingPostingId = record.AccountingPostingId,
        BatchId = record.BatchId,
        HotelId = record.HotelId,
        AccountingPostingQueueId = record.AccountingPostingQueueId,
        JournalEntryId = record.JournalEntryId,
        PostingDate = record.PostingDate,
        PostingStatus = record.PostingStatus,
        ErrorMessage = record.ErrorMessage,
        CreatedBy = record.CreatedBy,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static OtaSettlementStatusHistoryDto Map(OtaSettlementStatusHistoryRecord record) => new()
    {
        StatusHistoryId = record.StatusHistoryId,
        BatchId = record.BatchId,
        LineId = record.LineId,
        DisputeId = record.DisputeId,
        EntityType = record.EntityType,
        FromStatus = record.FromStatus,
        ToStatus = record.ToStatus,
        Action = record.Action,
        Note = record.Note,
        CreatedBy = record.CreatedBy,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static OtaSettlementChannelSummaryDto Map(OtaSettlementChannelSummaryRecord record) => new()
    {
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        ChannelName = record.ChannelName,
        ExpectedAmount = record.ExpectedAmount,
        SettledAmount = record.SettledAmount,
        DisputedAmount = record.DisputedAmount,
        BatchCount = record.BatchCount,
        UnmatchedLineCount = record.UnmatchedLineCount
    };

    private static OtaApiResponse<T> Success<T>(string message, T data) => new()
    {
        Success = true,
        Message = message,
        Data = data
    };

    private static OtaApiResponse<T> Failure<T>(string message, string code, T? data = default) => new()
    {
        Success = false,
        Message = $"{code}: {message}",
        Data = data
    };

    private static OtaApiResponse<T> RowVersionConflict<T>() =>
        Failure<T>("Settlement record changed. Reload and try again.", "OTA_SETTLEMENT_ROW_VERSION_CONFLICT");

    private static bool HasRowVersion(string? rowVersion) =>
        !string.IsNullOrWhiteSpace(rowVersion);

    private static bool RowVersionMatches(string? current, string? expected) =>
        string.IsNullOrWhiteSpace(expected) ||
        string.Equals(current, expected.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;

    private static decimal Money(string? value)
    {
        if (decimal.TryParse(value?.Replace(",", string.Empty), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
        {
            return Math.Round(parsed, 2);
        }

        throw new FormatException($"Amount '{value}' is invalid.");
    }

    private static DateOnly? Date(string? value) =>
        DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : null;

    private static string? MaskGuestName(string? value)
    {
        var normalized = Normalize(value);
        if (normalized is null)
        {
            return null;
        }

        return normalized.Length <= 2 ? "**" : $"{normalized[0]}***{normalized[^1]}";
    }

    private static string? MaskSensitiveText(string? value)
    {
        var normalized = Normalize(value);
        if (normalized is null)
        {
            return null;
        }

        var masked = Regex.Replace(normalized, @"\b\d{9,19}\b", "***MASKED_NUMBER***");
        masked = Regex.Replace(masked, @"(?i)(token|secret|credential|password|api[_-]?key)\s*[:=]\s*[^,\s;]+", "$1=***MASKED***");
        masked = Regex.Replace(masked, @"(?i)(bank|account)\s*[:=]\s*[^,\s;]+", "$1=***MASKED***");
        return masked.Contains("vault://", StringComparison.OrdinalIgnoreCase) ? "***MASKED_CREDENTIAL_REF***" : masked;
    }

    private static IReadOnlyList<string> SplitCsv(string row)
    {
        var result = new List<string>();
        var current = new List<char>();
        var quoted = false;
        for (var i = 0; i < row.Length; i++)
        {
            var c = row[i];
            if (c == '"')
            {
                if (quoted && i + 1 < row.Length && row[i + 1] == '"')
                {
                    current.Add('"');
                    i++;
                }
                else
                {
                    quoted = !quoted;
                }
                continue;
            }

            if (c == ',' && !quoted)
            {
                result.Add(new string(current.ToArray()).Trim());
                current.Clear();
                continue;
            }

            current.Add(c);
        }

        result.Add(new string(current.ToArray()).Trim());
        return result;
    }

    private sealed record ParsedSettlementLines(IReadOnlyList<OtaSettlementLineRecord> Lines, IReadOnlyList<OtaSettlementValidationIssueDto> Issues);
}

internal static class OtaSettlementOperationalSignals
{
    public const string ImportFailure = "ota_settlement_import_failure";
    public const string UnmatchedCriticalLines = "ota_settlement_unmatched_critical_lines";
    public const string OpenDisputes = "ota_settlement_open_disputes";
    public const string BankMatchFailure = "ota_settlement_bank_match_failure";
    public const string PostingFailure = "ota_settlement_posting_failure";
    public const string DuplicateImport = "ota_settlement_duplicate_import";
}
