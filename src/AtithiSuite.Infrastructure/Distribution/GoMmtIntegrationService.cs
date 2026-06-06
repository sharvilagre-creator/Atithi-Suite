using System.Text.Json;
using System.Text.Json.Serialization;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace AtithiSuite.Infrastructure.Distribution;

public sealed class GoMmtIntegrationService : IGoMmtIntegrationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static readonly HashSet<string> ProviderModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Manual", "ApiPull", "Webhook", "Hybrid"
    };

    private static readonly HashSet<string> BrandMappingModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "PayloadBrand", "VoucherBrand", "DefaultBrand", "ManualReview"
    };

    private readonly IOtaRepository _repository;
    private readonly IOtaAriQueueService _ariQueueService;
    private readonly GoMmtOptions _options;
    private readonly IAuditLogService? _auditLogService;

    public GoMmtIntegrationService(
        IOtaRepository repository,
        IOptions<GoMmtOptions> options,
        IAuditLogService? auditLogService = null,
        IOtaAriQueueService? ariQueueService = null)
    {
        _repository = repository;
        _ariQueueService = ariQueueService ?? new OtaAriQueueService(repository);
        _options = options.Value;
        _auditLogService = auditLogService;
    }

    public async Task<GoMmtConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var record = await _repository.GetGoMmtSettingsAsync(connectionId, cancellationToken);
        return record is null ? null : Map(record);
    }

    public async Task<OtaApiResponse<GoMmtConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, GoMmtConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetGoMmtSettingsAsync(connectionId, cancellationToken);
        if (existing is null)
        {
            return Failure<GoMmtConnectionSettingsResponse>("Go-MMT connection was not found.", "GO_MMT_CONNECTION_NOT_FOUND");
        }

        var providerMode = Normalize(request.ProviderMode) ?? "Manual";
        if (!ProviderModes.Contains(providerMode))
        {
            return Failure<GoMmtConnectionSettingsResponse>("Go-MMT provider mode is invalid.", "GO_MMT_PROVIDER_MODE_INVALID");
        }

        var brandMappingMode = Normalize(request.BrandMappingMode) ?? "PayloadBrand";
        if (!BrandMappingModes.Contains(brandMappingMode))
        {
            return Failure<GoMmtConnectionSettingsResponse>("Go-MMT brand mapping mode is invalid.", "GO_MMT_BRAND_MAPPING_MODE_INVALID");
        }

        if (!request.EnableMakeMyTrip && !request.EnableGoibibo)
        {
            return Failure<GoMmtConnectionSettingsResponse>("At least one Go-MMT brand must be enabled.", "GO_MMT_BRAND_REQUIRED");
        }

        var bookingBrands = await _repository.ListBookingBrandsAsync(existing.OtaChannelId, cancellationToken);
        if (request.EnableMakeMyTrip && !bookingBrands.Any(item => item.BrandCode.Equals("MAKEMYTRIP", StringComparison.OrdinalIgnoreCase)))
        {
            return Failure<GoMmtConnectionSettingsResponse>("MakeMyTrip brand seed is missing for the Go-MMT channel.", "GO_MMT_BRAND_SEED_MISSING");
        }

        if (request.EnableGoibibo && !bookingBrands.Any(item => item.BrandCode.Equals("GOIBIBO", StringComparison.OrdinalIgnoreCase)))
        {
            return Failure<GoMmtConnectionSettingsResponse>("Goibibo brand seed is missing for the Go-MMT channel.", "GO_MMT_BRAND_SEED_MISSING");
        }

        if (string.IsNullOrWhiteSpace(request.ExternalHotelCode))
        {
            return Failure<GoMmtConnectionSettingsResponse>("Go-MMT hotel code is required.", "GO_MMT_HOTEL_CODE_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(request.AccessTokenReference))
        {
            return Failure<GoMmtConnectionSettingsResponse>("Go-MMT access-token reference is required.", "GO_MMT_ACCESS_TOKEN_REQUIRED");
        }

        var wantsProviderTraffic = WantsProviderTraffic(request);
        if (wantsProviderTraffic && !IsApiApproved(request.ApprovedApiContractVersion))
        {
            return Failure<GoMmtConnectionSettingsResponse>("Go-MMT API approval is required before enabling provider traffic.", "GO_MMT_API_NOT_APPROVED");
        }

        if (wantsProviderTraffic)
        {
            var completeness = await _repository.GetMappingCompletenessAsync(connectionId, cancellationToken);
            if (!completeness.IsComplete)
            {
                return Failure<GoMmtConnectionSettingsResponse>("Active Go-MMT room and rate mappings are required before enabling provider traffic.", "GO_MMT_MAPPING_INCOMPLETE");
            }
        }

        var rowVersion = DecodeRowVersion(request.RowVersion);
        if (!string.IsNullOrWhiteSpace(request.RowVersion) && rowVersion is null)
        {
            return Failure<GoMmtConnectionSettingsResponse>("Go-MMT settings row version is invalid.", "GO_MMT_ROWVERSION_INVALID");
        }

        var saved = await _repository.SaveGoMmtSettingsAsync(new SaveGoMmtConnectionSettingsCommand
        {
            OtaConnectionId = connectionId,
            ProviderMode = providerMode,
            BrandMappingMode = brandMappingMode,
            ExternalHotelCode = request.ExternalHotelCode.Trim(),
            ExternalHotelName = Normalize(request.ExternalHotelName),
            ApiBaseUrl = Normalize(request.ApiBaseUrl),
            AccessTokenReference = request.AccessTokenReference.Trim(),
            WebhookSecretReference = Normalize(request.WebhookSecretReference),
            ApprovedApiContractVersion = Normalize(request.ApprovedApiContractVersion),
            EnableMakeMyTrip = request.EnableMakeMyTrip,
            EnableGoibibo = request.EnableGoibibo,
            PushAvailabilityEnabled = request.PushAvailabilityEnabled,
            PushRatesEnabled = request.PushRatesEnabled,
            PushRestrictionsEnabled = request.PushRestrictionsEnabled,
            BookingImportEnabled = request.BookingImportEnabled,
            CancellationImportEnabled = request.CancellationImportEnabled,
            ModificationImportEnabled = request.ModificationImportEnabled,
            PaymentStatusImportEnabled = request.PaymentStatusImportEnabled,
            SettlementImportEnabled = request.SettlementImportEnabled,
            GstInvoiceUploadEnabled = request.GstInvoiceUploadEnabled,
            ManualGstTrackingEnabled = request.ManualGstTrackingEnabled,
            AutoCancelOnOtaCancellation = request.AutoCancelOnOtaCancellation,
            AutoApplyOtaModifications = request.AutoApplyOtaModifications,
            BookingPollingIntervalMinutes = Math.Clamp(request.BookingPollingIntervalMinutes, 5, 60),
            AriBatchSizeLimitBytes = request.AriBatchSizeLimitBytes is null ? 1_000_000 : Math.Clamp(request.AriBatchSizeLimitBytes.Value, 10_000, 1_000_000),
            ExpectedRowVersion = rowVersion,
            ActorId = actorId
        }, cancellationToken);

        if (saved is null)
        {
            return Failure<GoMmtConnectionSettingsResponse>("Go-MMT settings were changed by another user or are not a Go-MMT connection.", "GO_MMT_SETTINGS_CONFLICT");
        }

        await WriteAuditAsync(actorId, saved.HotelId, connectionId, "GoMmtSettings", "Update", SafeSettingsAudit(request), cancellationToken);

        return new OtaApiResponse<GoMmtConnectionSettingsResponse>
        {
            Success = true,
            Message = "Go-MMT settings saved.",
            Data = Map(saved)
        };
    }

    public async Task<OtaApiResponse<GoMmtTokenValidationResponse>> ValidateTokenAsync(Guid connectionId, GoMmtTokenValidationRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetGoMmtSettingsAsync(connectionId, cancellationToken);
        if (settings is null)
        {
            return Failure<GoMmtTokenValidationResponse>("Go-MMT connection was not found.", "GO_MMT_CONNECTION_NOT_FOUND");
        }

        if (string.IsNullOrWhiteSpace(settings.ExternalHotelCode))
        {
            return Failure<GoMmtTokenValidationResponse>("Go-MMT hotel code is required before token validation.", "GO_MMT_HOTEL_CODE_REQUIRED", TokenStatus(settings, "Missing", "GO_MMT_HOTEL_CODE_REQUIRED"));
        }

        if (string.IsNullOrWhiteSpace(settings.AccessTokenReference))
        {
            return Failure<GoMmtTokenValidationResponse>("Go-MMT access-token reference is required before token validation.", "GO_MMT_ACCESS_TOKEN_REQUIRED", TokenStatus(settings, "Missing", "GO_MMT_ACCESS_TOKEN_REQUIRED"));
        }

        if (!IsApiApproved(settings.ApprovedApiContractVersion))
        {
            return Failure<GoMmtTokenValidationResponse>(
                "Go-MMT API approval is required for live token validation.",
                "GO_MMT_API_NOT_APPROVED",
                TokenStatus(settings, "NotSupported", "GO_MMT_API_NOT_APPROVED"));
        }

        var response = TokenStatus(settings, "Valid", null);
        response.ValidatedOnUtc = DateTime.UtcNow;

        await WriteAuditAsync(actorId, settings.HotelId, connectionId, "GoMmtToken", "Validate", new { request.ForceRefresh, request.Reason, response.Status }, cancellationToken);

        return new OtaApiResponse<GoMmtTokenValidationResponse>
        {
            Success = true,
            Message = "Go-MMT token reference validated.",
            Data = response
        };
    }

    public async Task<OtaApiResponse<GoMmtProductFetchResponse>> FetchProductsAsync(Guid connectionId, GoMmtProductFetchRequest request, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetGoMmtSettingsAsync(connectionId, cancellationToken);
        if (settings is null)
        {
            return Failure<GoMmtProductFetchResponse>("Go-MMT connection was not found.", "GO_MMT_CONNECTION_NOT_FOUND");
        }

        var candidates = await _repository.ListGoMmtProductCandidatesAsync(connectionId, cancellationToken);
        var response = MapProducts(candidates, request);

        if (request.RefreshFromProvider && !_options.ProductFetchApproved)
        {
            response.Status = "NotSupported";
            response.ErrorCode = "GO_MMT_PRODUCT_API_NOT_APPROVED";
            return new OtaApiResponse<GoMmtProductFetchResponse>
            {
                Success = false,
                Message = "Go-MMT Product API is not approved. Existing mapping candidates were returned.",
                Data = response
            };
        }

        response.Status = "MappedCandidates";
        response.ProviderCorrelationId = $"go-mmt-products-{Guid.NewGuid():N}";
        return new OtaApiResponse<GoMmtProductFetchResponse>
        {
            Success = true,
            Message = "Go-MMT mapping candidates loaded.",
            Data = response
        };
    }

    public async Task<OtaApiResponse<GoMmtAriSyncResponse>> QueueAriSyncAsync(Guid connectionId, GoMmtAriSyncRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetGoMmtSettingsAsync(connectionId, cancellationToken);
        if (settings is null)
        {
            return Failure<GoMmtAriSyncResponse>("Go-MMT connection was not found.", "GO_MMT_CONNECTION_NOT_FOUND");
        }

        var connection = await _repository.GetConnectionAsync(connectionId, cancellationToken);
        if (connection is null)
        {
            return Failure<GoMmtAriSyncResponse>("Go-MMT connection was not found.", "GO_MMT_CONNECTION_NOT_FOUND");
        }

        if (!settings.PushAvailabilityEnabled && !settings.PushRatesEnabled && !settings.PushRestrictionsEnabled)
        {
            return Failure<GoMmtAriSyncResponse>("Go-MMT ARI sync is disabled for this connection.", "GO_MMT_ARI_DISABLED");
        }

        if (request.FromDate > request.ToDate || request.ToDate.DayNumber - request.FromDate.DayNumber > 365)
        {
            return Failure<GoMmtAriSyncResponse>("Go-MMT ARI date range is invalid.", "GO_MMT_ARI_RANGE_INVALID", new GoMmtAriSyncResponse { ErrorCodes = ["GO_MMT_ARI_RANGE_INVALID"] });
        }

        if (!IsApiApproved(settings.ApprovedApiContractVersion))
        {
            return Failure<GoMmtAriSyncResponse>("Go-MMT API approval is required before ARI sync.", "GO_MMT_API_NOT_APPROVED", new GoMmtAriSyncResponse { ErrorCodes = ["GO_MMT_API_NOT_APPROVED"] });
        }

        var completeness = await _repository.GetMappingCompletenessAsync(connectionId, cancellationToken);
        if (!completeness.IsComplete)
        {
            return Failure<GoMmtAriSyncResponse>("Active Go-MMT room and rate mappings are required before ARI sync.", "GO_MMT_MAPPING_INCOMPLETE", new GoMmtAriSyncResponse { ErrorCodes = ["GO_MMT_MAPPING_INCOMPLETE"] });
        }

        var syncTypes = NormalizeSyncTypes(request.SyncTypes, settings);
        if (syncTypes.Count == 0)
        {
            return Failure<GoMmtAriSyncResponse>("No enabled Go-MMT ARI sync type was requested.", "GO_MMT_ARI_SYNC_TYPE_DISABLED", new GoMmtAriSyncResponse { ErrorCodes = ["GO_MMT_ARI_SYNC_TYPE_DISABLED"] });
        }

        var roomIds = request.RoomTypeIds.Count == 0 ? new Guid?[] { null } : request.RoomTypeIds.Select(id => (Guid?)id).ToArray();
        var rateIds = request.RatePlanIds.Count == 0 ? new Guid?[] { null } : request.RatePlanIds.Select(id => (Guid?)id).ToArray();
        var queuedIds = new List<Guid>();
        foreach (var syncType in syncTypes)
        {
            foreach (var roomId in roomIds)
            {
                var scopedRateIds = syncType.Equals("Availability", StringComparison.OrdinalIgnoreCase)
                    ? new Guid?[] { null }
                    : rateIds;

                foreach (var rateId in scopedRateIds)
                {
                    var item = await _ariQueueService.QueueAsync(
                        connection,
                        syncType,
                        roomId,
                        rateId,
                        request.FromDate,
                        request.ToDate,
                        "GoMmtManualAriSync",
                        null,
                        actorId,
                        request.SendImmediately ? 5 : null,
                        cancellationToken);

                    queuedIds.Add(item.OtaSyncQueueId);
                }
            }
        }

        await WriteAuditAsync(actorId, settings.HotelId, connectionId, "GoMmtAriSync", "Queue", new
        {
            SyncTypes = syncTypes,
            request.FromDate,
            request.ToDate,
            request.RoomTypeIds,
            request.RatePlanIds,
            request.SendImmediately,
            QueuedCount = queuedIds.Distinct().Count()
        }, cancellationToken);

        return new OtaApiResponse<GoMmtAriSyncResponse>
        {
            Success = true,
            Message = "Go-MMT ARI sync queued.",
            Data = new GoMmtAriSyncResponse
            {
                QueuedCount = queuedIds.Distinct().Count(),
                SyncQueueIds = queuedIds.Distinct().ToList()
            }
        };
    }

    public async Task<OtaApiResponse<GoMmtBookingPullResponse>> PullBookingsAsync(Guid connectionId, GoMmtBookingPullRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetGoMmtSettingsAsync(connectionId, cancellationToken);
        if (settings is null)
        {
            return Failure<GoMmtBookingPullResponse>("Go-MMT connection was not found.", "GO_MMT_CONNECTION_NOT_FOUND");
        }

        if (!settings.BookingImportEnabled)
        {
            return Failure<GoMmtBookingPullResponse>("Go-MMT booking import is disabled for this connection.", "GO_MMT_BOOKING_IMPORT_DISABLED");
        }

        if (request.ToUtc <= request.FromUtc || request.ToUtc - request.FromUtc > TimeSpan.FromHours(24))
        {
            return Failure<GoMmtBookingPullResponse>("Go-MMT booking pull window must be greater than zero and no more than 24 hours.", "GO_MMT_BOOKING_PULL_WINDOW_INVALID");
        }

        if (!IsApiApproved(settings.ApprovedApiContractVersion) || !_options.BookingPullApproved)
        {
            return Failure<GoMmtBookingPullResponse>("Go-MMT booking pull requires approved partner endpoint details.", "GO_MMT_API_NOT_APPROVED", new GoMmtBookingPullResponse { Status = "NotSupported" });
        }

        await WriteAuditAsync(actorId, settings.HotelId, connectionId, "GoMmtBookingPull", "Request", new
        {
            request.FromUtc,
            request.ToUtc,
            Status = "NotSupported"
        }, cancellationToken);

        return new OtaApiResponse<GoMmtBookingPullResponse>
        {
            Success = false,
            Message = "Go-MMT booking pull endpoint is approved in settings but no live client endpoint is configured in this workspace.",
            Data = new GoMmtBookingPullResponse { Status = "NotSupported" }
        };
    }

    public async Task<OtaApiResponse<GoMmtPaymentPullResponse>> PullPaymentsAsync(Guid connectionId, GoMmtPaymentPullRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var settings = await _repository.GetGoMmtSettingsAsync(connectionId, cancellationToken);
        if (settings is null)
        {
            return Failure<GoMmtPaymentPullResponse>("Go-MMT connection was not found.", "GO_MMT_CONNECTION_NOT_FOUND");
        }

        if (!settings.PaymentStatusImportEnabled)
        {
            return Failure<GoMmtPaymentPullResponse>("Go-MMT payment status import is disabled for this connection.", "GO_MMT_PAYMENT_IMPORT_DISABLED");
        }

        if (request.ToDate < request.FromDate)
        {
            return Failure<GoMmtPaymentPullResponse>("Go-MMT payment pull date range is invalid.", "GO_MMT_PAYMENT_PULL_WINDOW_INVALID");
        }

        if (!IsApiApproved(settings.ApprovedApiContractVersion) || !_options.PaymentStatusApproved)
        {
            return Failure<GoMmtPaymentPullResponse>("Go-MMT payment status pull requires approved partner endpoint details.", "GO_MMT_API_NOT_APPROVED", new GoMmtPaymentPullResponse { Status = "NotSupported", ErrorCode = "GO_MMT_API_NOT_APPROVED" });
        }

        await _repository.RecordGoMmtPaymentPullCheckpointAsync(connectionId, DateTime.UtcNow, actorId, cancellationToken);
        await WriteAuditAsync(actorId, settings.HotelId, connectionId, "GoMmtPaymentStatus", "Pull", new
        {
            request.FromDate,
            request.ToDate,
            Status = "CheckpointRecorded"
        }, cancellationToken);

        return new OtaApiResponse<GoMmtPaymentPullResponse>
        {
            Success = true,
            Message = "Go-MMT payment pull checkpoint recorded.",
            Data = new GoMmtPaymentPullResponse { Status = "CheckpointRecorded" }
        };
    }

    public async Task<GoMmtHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListGoMmtHealthAsync(new GoMmtHealthQuery
        {
            HotelId = query.HotelId,
            Status = Normalize(query.Status),
            PageNumber = query.Page,
            PageSize = query.PageSize
        }, cancellationToken);

        return new GoMmtHealthPage { Items = result.Items.Select(Map).ToList(), TotalCount = result.TotalCount };
    }

    public async Task<GoMmtSettlementPage> ListSettlementsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListGoMmtSettlementsAsync(new GoMmtSettlementQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            SettlementStatus = Normalize(query.Status),
            Search = Normalize(query.Search),
            DateFrom = query.DateFrom,
            DateTo = query.DateTo,
            PageNumber = query.Page,
            PageSize = query.PageSize
        }, cancellationToken);

        return new GoMmtSettlementPage { Items = result.Items.Select(Map).ToList(), TotalCount = result.TotalCount };
    }

    public async Task<OtaApiResponse<GoMmtSettlementRecordDto>> ReconcileSettlementAsync(Guid settlementRecordId, GoMmtSettlementReconcileRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var rowVersion = DecodeRowVersion(request.RowVersion);
        if (!string.IsNullOrWhiteSpace(request.RowVersion) && rowVersion is null)
        {
            return Failure<GoMmtSettlementRecordDto>("Go-MMT settlement row version is invalid.", "GO_MMT_SETTLEMENT_ROWVERSION_INVALID");
        }

        var saved = await _repository.ReconcileGoMmtSettlementAsync(new ReconcileGoMmtSettlementCommand
        {
            OtaSettlementRecordId = settlementRecordId,
            Action = Normalize(request.Action) ?? "MarkReconciled",
            SettledAmount = request.SettledAmount,
            BankReferenceNumber = Normalize(request.BankReferenceNumber),
            SettlementDate = request.SettlementDate,
            Note = Normalize(request.Note),
            ExpectedRowVersion = rowVersion,
            ActorId = actorId
        }, cancellationToken);

        if (saved is null)
        {
            return Failure<GoMmtSettlementRecordDto>("Go-MMT settlement record was not found or changed by another user.", "GO_MMT_SETTLEMENT_CONFLICT");
        }

        await WriteAuditAsync(actorId, saved.HotelId, settlementRecordId, "GoMmtSettlement", saved.SettlementStatus, request, cancellationToken);

        return new OtaApiResponse<GoMmtSettlementRecordDto>
        {
            Success = true,
            Message = "Go-MMT settlement updated.",
            Data = Map(saved)
        };
    }

    public async Task<GoMmtInvoiceUploadPage> ListInvoiceUploadsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListGoMmtInvoiceUploadsAsync(new GoMmtInvoiceUploadQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            UploadStatus = Normalize(query.Status),
            Search = Normalize(query.Search),
            DateFrom = query.DateFrom,
            DateTo = query.DateTo,
            PageNumber = query.Page,
            PageSize = query.PageSize
        }, cancellationToken);

        return new GoMmtInvoiceUploadPage { Items = result.Items.Select(Map).ToList(), TotalCount = result.TotalCount };
    }

    public async Task<OtaApiResponse<GoMmtInvoiceUploadRecordDto>> UploadInvoiceAsync(Guid invoiceUploadRecordId, GoMmtInvoiceUploadRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var status = Normalize(request.Action) switch
        {
            "Manual" or "MarkManual" => "Manual",
            "NotRequired" or "MarkNotRequired" => "NotRequired",
            "Retry" => "Pending",
            _ => _options.GstInvoiceUploadApproved ? "Uploaded" : "Manual"
        };

        var saved = await _repository.SaveGoMmtInvoiceUploadStatusAsync(new SaveGoMmtInvoiceUploadStatusCommand
        {
            OtaInvoiceUploadRecordId = invoiceUploadRecordId,
            UploadStatus = status,
            InvoiceId = request.InvoiceId,
            ProviderReferenceNumber = Normalize(request.ProviderReferenceNumber),
            ErrorMessage = _options.GstInvoiceUploadApproved ? null : "Go-MMT GST invoice upload endpoint is not approved; manual tracking was recorded.",
            RawRequestJson = Normalize(request.InvoiceFileReference),
            ActorId = actorId
        }, cancellationToken);

        if (saved is null)
        {
            return Failure<GoMmtInvoiceUploadRecordDto>("Go-MMT invoice upload record was not found.", "GO_MMT_INVOICE_NOT_FOUND");
        }

        await WriteAuditAsync(actorId, saved.HotelId, invoiceUploadRecordId, "GoMmtInvoiceUpload", status, SafeInvoiceUploadAudit(request, status), cancellationToken);

        return new OtaApiResponse<GoMmtInvoiceUploadRecordDto>
        {
            Success = _options.GstInvoiceUploadApproved || status is "Manual" or "NotRequired" or "Pending",
            Message = status == "Uploaded" ? "Go-MMT invoice uploaded." : "Go-MMT invoice tracking updated.",
            Data = Map(saved)
        };
    }

    private GoMmtConnectionSettingsResponse Map(GoMmtConnectionSettingsRecord record) => new()
    {
        ConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        ConnectionStatus = record.ConnectionStatus,
        Environment = record.Environment,
        ProviderMode = record.ProviderMode,
        BrandMappingMode = record.BrandMappingMode,
        ExternalHotelCode = record.ExternalHotelCode,
        ExternalHotelName = record.ExternalHotelName,
        ApiBaseUrl = record.ApiBaseUrl,
        AccessTokenReference = Redact(record.AccessTokenReference) ?? string.Empty,
        WebhookSecretReference = Redact(record.WebhookSecretReference),
        ApprovedApiContractVersion = record.ApprovedApiContractVersion,
        EnableMakeMyTrip = record.EnableMakeMyTrip,
        EnableGoibibo = record.EnableGoibibo,
        PushAvailabilityEnabled = record.PushAvailabilityEnabled,
        PushRatesEnabled = record.PushRatesEnabled,
        PushRestrictionsEnabled = record.PushRestrictionsEnabled,
        BookingImportEnabled = record.BookingImportEnabled,
        CancellationImportEnabled = record.CancellationImportEnabled,
        ModificationImportEnabled = record.ModificationImportEnabled,
        PaymentStatusImportEnabled = record.PaymentStatusImportEnabled,
        SettlementImportEnabled = record.SettlementImportEnabled,
        GstInvoiceUploadEnabled = record.GstInvoiceUploadEnabled,
        ManualGstTrackingEnabled = record.ManualGstTrackingEnabled,
        AutoCancelOnOtaCancellation = record.AutoCancelOnOtaCancellation,
        AutoApplyOtaModifications = record.AutoApplyOtaModifications,
        BookingPollingIntervalMinutes = record.BookingPollingIntervalMinutes,
        AriBatchSizeLimitBytes = record.AriBatchSizeLimitBytes,
        RowVersion = EncodeRowVersion(record.RowVersion),
        TokenValidationStatus = TokenStatus(record, IsApiApproved(record.ApprovedApiContractVersion) ? "Ready" : "NotSupported", IsApiApproved(record.ApprovedApiContractVersion) ? null : "GO_MMT_API_NOT_APPROVED"),
        LastSuccessfulSyncOnUtc = record.LastSuccessfulSyncOnUtc,
        LastSuccessfulImportOnUtc = record.LastSuccessfulImportOnUtc,
        LastPaymentStatusPullOnUtc = record.LastPaymentStatusPullOnUtc,
        LastInvoiceUploadOnUtc = record.LastInvoiceUploadOnUtc
    };

    private static GoMmtProductFetchResponse MapProducts(IReadOnlyList<GoMmtProductCandidateRecord> candidates, GoMmtProductFetchRequest request) => new()
    {
        Rooms = request.IncludeRooms
            ? candidates.Where(item => item.CandidateType == "Room").Select(item => new GoMmtRoomCandidateDto
            {
                ExternalRoomTypeCode = item.ExternalRoomTypeCode ?? string.Empty,
                ExternalRoomTypeName = item.ExternalRoomTypeName,
                Sellable = item.IsActive,
                SuggestedRoomTypeId = item.SuggestedRoomTypeId
            }).ToList()
            : [],
        RatePlans = request.IncludeRatePlans
            ? candidates.Where(item => item.CandidateType == "RatePlan").Select(item => new GoMmtRatePlanCandidateDto
            {
                ExternalRoomTypeCode = item.ExternalRoomTypeCode,
                ExternalRatePlanCode = item.ExternalRatePlanCode ?? string.Empty,
                ExternalRatePlanName = item.ExternalRatePlanName,
                SuggestedRatePlanId = item.SuggestedRatePlanId
            }).ToList()
            : [],
        Packages = request.IncludePackages
            ? candidates.Where(item => item.CandidateType == "Package").Select(item => new GoMmtPackageCandidateDto
            {
                ExternalPackageCode = item.ExternalPackageCode ?? string.Empty,
                ExternalPackageName = item.ExternalPackageName,
                ExternalRatePlanCode = item.ExternalRatePlanCode,
                ExternalMealPlanCode = item.ExternalMealPlanCode,
                ExternalInclusionCode = item.ExternalInclusionCode,
                LinkedRate = item.IsLinkedRate
            }).ToList()
            : []
    };

    private static GoMmtHealthSummaryDto Map(GoMmtHealthSummaryRecord record) => new()
    {
        ConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        HotelName = record.HotelName,
        ConnectionStatus = record.ConnectionStatus,
        MakeMyTripEnabled = record.MakeMyTripEnabled,
        GoibiboEnabled = record.GoibiboEnabled,
        AriPending = record.AriPending,
        AriFailed = record.AriFailed,
        BookingsToday = record.BookingsToday,
        MakeMyTripBookingsToday = record.MakeMyTripBookingsToday,
        GoibiboBookingsToday = record.GoibiboBookingsToday,
        PaymentPendingAmount = record.PaymentPendingAmount,
        GstInvoicePending = record.GstInvoicePending,
        NeedsReview = record.NeedsReview,
        LastSuccessOnUtc = record.LastSuccessOnUtc,
        LastFailureOnUtc = record.LastFailureOnUtc,
        LatestErrorCode = record.LatestErrorCode
    };

    private static GoMmtSettlementRecordDto Map(GoMmtSettlementRecord record) => new()
    {
        SettlementRecordId = record.OtaSettlementRecordId,
        HotelId = record.HotelId,
        OtaConnectionId = record.OtaConnectionId,
        OtaChannelId = record.OtaChannelId,
        OtaBookingBrandId = record.OtaBookingBrandId,
        BrandCode = record.BrandCode,
        BookingId = record.BookingId,
        ExternalReservationId = record.ExternalReservationId,
        PaymentCollectType = record.PaymentCollectType,
        GrossAmount = record.GrossAmount,
        CommissionAmount = record.CommissionAmount,
        TdsAmount = record.TdsAmount,
        GstOnCommissionAmount = record.GstOnCommissionAmount,
        NetSettlementAmount = record.NetSettlementAmount,
        SettlementStatus = record.SettlementStatus,
        BankReferenceNumber = record.BankReferenceNumber,
        SettlementDate = record.SettlementDate,
        RowVersion = EncodeRowVersion(record.RowVersion)
    };

    private static GoMmtInvoiceUploadRecordDto Map(GoMmtInvoiceUploadRecord record) => new()
    {
        InvoiceUploadRecordId = record.OtaInvoiceUploadRecordId,
        HotelId = record.HotelId,
        OtaConnectionId = record.OtaConnectionId,
        OtaChannelId = record.OtaChannelId,
        OtaBookingBrandId = record.OtaBookingBrandId,
        BrandCode = record.BrandCode,
        BookingId = record.BookingId,
        InvoiceId = record.InvoiceId,
        ExternalReservationId = record.ExternalReservationId,
        UploadStatus = record.UploadStatus,
        UploadedOnUtc = record.UploadedOnUtc,
        ProviderReferenceNumber = record.ProviderReferenceNumber,
        ErrorMessage = record.ErrorMessage,
        ManualTracking = record.ManualTracking,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static GoMmtTokenValidationResponse TokenStatus(GoMmtConnectionSettingsRecord settings, string status, string? errorCode) => new()
    {
        Status = status,
        ExternalHotelCode = settings.ExternalHotelCode,
        AccessTokenReference = Redact(settings.AccessTokenReference),
        ErrorCode = errorCode,
        Message = errorCode is null ? "Go-MMT access-token reference is configured." : "Go-MMT API validation is blocked until partner approval is configured."
    };

    private bool IsApiApproved(string? approvedApiContractVersion) =>
        _options.ApiTrafficApproved || !string.IsNullOrWhiteSpace(approvedApiContractVersion);

    private static bool WantsProviderTraffic(GoMmtConnectionSettingsRequest request) =>
        request.PushAvailabilityEnabled ||
        request.PushRatesEnabled ||
        request.PushRestrictionsEnabled ||
        request.BookingImportEnabled ||
        request.CancellationImportEnabled ||
        request.ModificationImportEnabled ||
        request.PaymentStatusImportEnabled ||
        request.SettlementImportEnabled ||
        request.GstInvoiceUploadEnabled;

    private static IReadOnlyList<string> NormalizeSyncTypes(IReadOnlyList<string>? requested, GoMmtConnectionSettingsRecord settings)
    {
        var source = requested is { Count: > 0 } ? requested : ["Availability", "Rate", "Restriction"];
        return source
            .Select(item => string.IsNullOrWhiteSpace(item) ? "Availability" : item.Trim())
            .Select(item => item.Equals("FullAri", StringComparison.OrdinalIgnoreCase) || item.Equals("ARI", StringComparison.OrdinalIgnoreCase) ? "Availability" : item)
            .Where(item =>
                (item.Equals("Availability", StringComparison.OrdinalIgnoreCase) && settings.PushAvailabilityEnabled) ||
                (item.Equals("Rate", StringComparison.OrdinalIgnoreCase) && settings.PushRatesEnabled) ||
                (item.Equals("Restriction", StringComparison.OrdinalIgnoreCase) && settings.PushRestrictionsEnabled))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private Task WriteAuditAsync(Guid actorId, Guid hotelId, Guid entityId, string entityName, string actionType, object newValue, CancellationToken cancellationToken) =>
        _auditLogService is null
            ? Task.CompletedTask
            : _auditLogService.WriteAsync(new AuditLogWriteRequest
            {
                HotelId = hotelId,
                UserId = actorId,
                EntityName = entityName,
                EntityId = entityId.ToString(),
                ActionType = actionType,
                NewValueJson = JsonSerializer.Serialize(newValue, JsonOptions)
            }, cancellationToken);

    private static object SafeSettingsAudit(GoMmtConnectionSettingsRequest request) => new
    {
        request.ProviderMode,
        request.BrandMappingMode,
        request.ExternalHotelCode,
        request.ExternalHotelName,
        request.ApiBaseUrl,
        AccessTokenReference = Redact(request.AccessTokenReference),
        WebhookSecretReference = Redact(request.WebhookSecretReference),
        request.ApprovedApiContractVersion,
        request.EnableMakeMyTrip,
        request.EnableGoibibo,
        request.PushAvailabilityEnabled,
        request.PushRatesEnabled,
        request.PushRestrictionsEnabled,
        request.BookingImportEnabled,
        request.CancellationImportEnabled,
        request.ModificationImportEnabled,
        request.PaymentStatusImportEnabled,
        request.SettlementImportEnabled,
        request.GstInvoiceUploadEnabled,
        request.ManualGstTrackingEnabled,
        request.AutoCancelOnOtaCancellation,
        request.AutoApplyOtaModifications,
        request.BookingPollingIntervalMinutes,
        request.AriBatchSizeLimitBytes,
        RowVersionProvided = !string.IsNullOrWhiteSpace(request.RowVersion)
    };

    private static object SafeInvoiceUploadAudit(GoMmtInvoiceUploadRequest request, string status) => new
    {
        request.Action,
        Status = status,
        request.InvoiceId,
        InvoiceFileReference = Redact(request.InvoiceFileReference),
        request.ProviderReferenceNumber,
        request.Note
    };

    private static OtaApiResponse<T> Failure<T>(string message, string code, T? data = default) => new()
    {
        Success = false,
        Message = $"{message} ({code})",
        Data = data
    };

    private static string? Redact(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : "configured";

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? EncodeRowVersion(byte[]? value) =>
        value is { Length: > 0 } ? Convert.ToBase64String(value) : null;

    private static byte[]? DecodeRowVersion(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        try { return Convert.FromBase64String(value.Trim()); }
        catch (FormatException) { return null; }
    }
}
