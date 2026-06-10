using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AtithiSuite.Application.DTOs.Distribution;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IOtaReservationImportService
{
    Task<OtaWebhookReceiveResultDto> ReceiveWebhookAsync(string channelCode, string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken = default);
    Task<OtaPagedResult<OtaReservationImportDto>> ListImportsAsync(OtaListQueryDto query, bool includeRawPayload = false, CancellationToken cancellationToken = default);
    Task<OtaReservationImportDto?> GetImportAsync(Guid importId, bool includeRawPayload, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaReservationImportDto>> RetryImportAsync(Guid importId, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<OtaReservationImportDto>> ResolveImportAsync(Guid importId, OtaNeedsReviewResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class OtaReservationImportService : IOtaReservationImportService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IOtaRepository _repository;
    private readonly IOtaProviderFactory _providerFactory;
    private readonly IOtaAriSyncService? _ariSyncService;
    private readonly IAuditLogService? _auditLogService;
    private readonly IOtaModificationComparisonService? _modificationComparisonService;
    private readonly IOtaModificationRiskService? _modificationRiskService;
    private readonly IOtaModificationValidationService? _modificationValidationService;
    private readonly IOtaModificationApplyService? _modificationApplyService;
    private readonly IOtaModificationMatchingService? _modificationMatchingService;
    private readonly INotificationEventPublisher? _notificationPublisher;
    private readonly IOtaWebhookSignatureValidator _webhookSignatureValidator;
    private readonly IOtaBookingImportApplicationService _bookingImportService;
    private readonly IOtaProviderPolicyService _providerPolicy;

    public OtaReservationImportService(
        IOtaRepository repository,
        IOtaProviderFactory providerFactory,
        IOtaAriSyncService? ariSyncService = null,
        IAuditLogService? auditLogService = null,
        IOtaModificationComparisonService? modificationComparisonService = null,
        IOtaModificationRiskService? modificationRiskService = null,
        IOtaModificationValidationService? modificationValidationService = null,
        IOtaModificationApplyService? modificationApplyService = null,
        IOtaModificationMatchingService? modificationMatchingService = null,
        INotificationEventPublisher? notificationPublisher = null,
        IOtaWebhookSignatureValidator? webhookSignatureValidator = null,
        IOtaBookingImportApplicationService? bookingImportService = null,
        IOtaProviderPolicyService? providerPolicy = null)
    {
        _repository = repository;
        _providerFactory = providerFactory;
        _ariSyncService = ariSyncService;
        _auditLogService = auditLogService;
        _modificationComparisonService = modificationComparisonService;
        _modificationRiskService = modificationRiskService;
        _modificationValidationService = modificationValidationService;
        _modificationApplyService = modificationApplyService;
        _modificationMatchingService = modificationMatchingService;
        _notificationPublisher = notificationPublisher;
        _webhookSignatureValidator = webhookSignatureValidator ?? new OtaWebhookSignatureValidator();
        _bookingImportService = bookingImportService ?? new UnavailableOtaBookingImportApplicationService();
        _providerPolicy = providerPolicy ?? new OtaProviderPolicyService(repository);
    }

    public async Task<OtaWebhookReceiveResultDto> ReceiveWebhookAsync(string channelCode, string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawPayload))
        {
            return new OtaWebhookReceiveResultDto
            {
                Accepted = false,
                Status = "Rejected",
                Message = "Webhook payload is empty."
            };
        }

        var channels = await _repository.ListChannelsAsync(cancellationToken);
        var channel = channels.FirstOrDefault(item => IsSameCode(item.ChannelCode, channelCode));
        if (channel is null)
        {
            return new OtaWebhookReceiveResultDto
            {
                Accepted = false,
                Status = "Rejected",
                Message = $"OTA channel '{channelCode}' is not configured."
            };
        }

        var connection = await FindConnectionAsync(channel, rawPayload, headers, cancellationToken);
        var context = connection is null ? new OtaConnectionContext { OtaChannelId = channel.OtaChannelId, OtaCode = channel.ChannelCode } : ToContext(connection);
        var signatureHeader = _providerPolicy.ResolveWebhookSignatureHeader(channel.ChannelCode, headers);

        var adapterAvailable = _providerFactory.TryGetAdapter(channel.ChannelCode, out var adapter);
        var parse = adapterAvailable
            ? await adapter.ParseWebhookAsync(new OtaWebhookRequest
            {
                Context = context,
                RawPayload = rawPayload,
                Headers = headers,
                SignatureHeader = signatureHeader
            }, cancellationToken)
            : new OtaWebhookParseResult
            {
                Success = false,
                EventType = "Unknown",
                ErrorMessage = $"No adapter registered for {channel.ChannelCode}."
            };

        var payloadHash = Hash(rawPayload);
        var eventId = parse.EventId ?? _providerPolicy.ResolveProviderEventId(channel.ChannelCode, headers) ?? payloadHash;
        var signature = _webhookSignatureValidator.Validate(new OtaWebhookSignatureValidationRequest
        {
            ChannelCode = channel.ChannelCode,
            RawPayload = rawPayload,
            SignatureHeader = signatureHeader,
            SecretReference = connection?.WebhookSecretReference
        });

        var webhook = await _repository.RecordWebhookEventAsync(new RecordOtaWebhookEventCommand
        {
            OtaConnectionId = connection?.OtaConnectionId,
            OtaChannelId = channel.OtaChannelId,
            HotelId = connection?.HotelId,
            EventId = eventId,
            EventType = parse.EventType,
            ExternalReservationId = parse.ExternalReservationId,
            RawPayload = rawPayload,
            HeadersJson = JsonSerializer.Serialize(headers, JsonOptions),
            SignatureHeader = signatureHeader,
            IsSignatureVerified = signature.IsValid,
            PayloadHash = payloadHash,
            CorrelationId = Header(headers, "X-Correlation-Id") ?? eventId
        }, cancellationToken);

        if (connection is null)
        {
            await FailWebhookAsync(webhook, "OTA_CONNECTION_NOT_FOUND", "No active OTA connection matched the webhook.", cancellationToken);
            return new OtaWebhookReceiveResultDto
            {
                Accepted = false,
                Status = "Failed",
                Message = "No active OTA connection matched the webhook.",
                WebhookEventId = webhook.OtaWebhookEventId
            };
        }

        if (!signature.IsValid)
        {
            var errorCode = signature.ErrorCode ?? "OTA_SIGNATURE_INVALID";
            var errorMessage = signature.ErrorMessage ?? "Webhook signature verification failed.";
            await FailWebhookAsync(webhook, errorCode, errorMessage, cancellationToken);
            return new OtaWebhookReceiveResultDto
            {
                Accepted = false,
                Status = "Failed",
                Message = errorMessage,
                WebhookEventId = webhook.OtaWebhookEventId
            };
        }

        if (webhook.IsDuplicate)
        {
            await _repository.MarkWebhookEventAsync(new MarkOtaWebhookEventCommand
            {
                OtaWebhookEventId = webhook.OtaWebhookEventId,
                ProcessingStatus = "Duplicate"
            }, cancellationToken);

            return new OtaWebhookReceiveResultDto
            {
                Accepted = true,
                Duplicate = true,
                Status = "Duplicate",
                Message = "Duplicate OTA event acknowledged.",
                WebhookEventId = webhook.OtaWebhookEventId
            };
        }

        if (!parse.Success)
        {
            await FailWebhookAsync(webhook, "OTA_PARSE_FAILED", parse.ErrorMessage ?? "Webhook payload could not be parsed.", cancellationToken);
            return new OtaWebhookReceiveResultDto
            {
                Accepted = false,
                Status = "Failed",
                Message = parse.ErrorMessage ?? "Webhook payload could not be parsed.",
                WebhookEventId = webhook.OtaWebhookEventId
            };
        }

        var normalized = DeserializeNormalized(parse.NormalizedPayloadJson) ?? new OtaNormalizedReservationDto
        {
            ReservationAction = NormalizeAction(parse.EventType),
            ExternalReservationId = parse.ExternalReservationId ?? payloadHash
        };

        if (string.IsNullOrWhiteSpace(normalized.ExternalReservationId))
        {
            normalized.ExternalReservationId = parse.ExternalReservationId ?? payloadHash;
        }

        var brandResolution = await _providerPolicy.ResolveBookingBrandAsync(connection, normalized, cancellationToken);
        var bookingBrandId = normalized.OtaBookingBrandId ?? brandResolution.BookingBrandId;
        var import = await _repository.UpsertReservationImportAsync(new UpsertOtaReservationImportCommand
        {
            OtaWebhookEventId = webhook.OtaWebhookEventId,
            OtaConnectionId = connection.OtaConnectionId,
            HotelId = connection.HotelId,
            OtaChannelId = connection.OtaChannelId,
            ReservationAction = NormalizeAction(normalized.ReservationAction),
            ExternalReservationId = normalized.ExternalReservationId,
            ExternalReservationCode = normalized.ExternalReservationCode,
            ExternalRoomTypeCode = normalized.ExternalRoomTypeCode,
            ExternalRatePlanCode = normalized.ExternalRatePlanCode,
            CheckInDate = normalized.CheckInDate,
            CheckoutDate = normalized.CheckoutDate,
            GuestName = normalized.GuestName,
            GuestEmail = normalized.GuestEmail,
            GuestMobile = normalized.GuestMobile,
            Adults = normalized.Adults,
            Children = normalized.Children,
            TotalAmount = normalized.TotalAmount,
            CommissionAmount = normalized.CommissionAmount,
            ReferenceSellAmount = normalized.ReferenceSellAmount,
            NetInclusiveAmount = normalized.NetInclusiveAmount,
            AgodaPriceJson = normalized.AgodaPriceJson,
            GrossAmount = normalized.GrossAmount,
            NetAmount = normalized.NetAmount,
            TaxOnCommissionAmount = normalized.TaxOnCommissionAmount,
            ExpediaBusinessModel = normalized.ExpediaBusinessModel,
            VirtualCardStatus = normalized.VirtualCardStatus,
            VirtualCardTokenReference = normalized.VirtualCardTokenReference,
            MaskedCardNumber = normalized.MaskedCardNumber,
            VirtualCardActivationDate = normalized.VirtualCardActivationDate,
            VirtualCardExpiryDate = normalized.VirtualCardExpiryDate,
            ProviderConfirmationStatus = normalized.ProviderConfirmationStatus,
            ProviderConfirmationNumber = normalized.ProviderConfirmationNumber,
            ProviderConfirmedOnUtc = normalized.ProviderConfirmedOnUtc,
            ProviderConfirmationError = normalized.ProviderConfirmationError,
            OtaBookingBrandId = bookingBrandId,
            GoMmtBookingVoucherUrl = normalized.GoMmtBookingVoucherUrl,
            GoMmtPaymentStatus = normalized.GoMmtPaymentStatus,
            GoMmtCustomerPaymentStatus = normalized.GoMmtCustomerPaymentStatus,
            GoMmtInvoiceStatus = normalized.GoMmtInvoiceStatus,
            IsMyBizBooking = normalized.IsMyBizBooking,
            IsMyPartnerBooking = normalized.IsMyPartnerBooking,
            GoMmtRawPaymentJson = normalized.GoMmtRawPaymentJson,
            CurrencyCode = string.IsNullOrWhiteSpace(normalized.CurrencyCode) ? "INR" : normalized.CurrencyCode,
            PaymentCollectType = normalized.PaymentCollectType,
            RawPayloadJson = rawPayload,
            NormalizedPayloadJson = parse.NormalizedPayloadJson,
            ImportStatus = "Received"
        }, cancellationToken);

        if (import.ImportStatus.Equals("Duplicate", StringComparison.OrdinalIgnoreCase))
        {
            await _repository.MarkWebhookEventAsync(new MarkOtaWebhookEventCommand
            {
                OtaWebhookEventId = webhook.OtaWebhookEventId,
                ProcessingStatus = "Duplicate"
            }, cancellationToken);

            return new OtaWebhookReceiveResultDto
            {
                Accepted = true,
                Duplicate = true,
                Status = "Duplicate",
                Message = "Duplicate OTA event acknowledged.",
                WebhookEventId = webhook.OtaWebhookEventId,
                ReservationImportId = import.OtaReservationImportId
            };
        }

        var processed = import;
        if (brandResolution.NeedsReviewReason is not null)
        {
            await MoveToNeedsReviewAsync(import, brandResolution.NeedsReviewReason, brandResolution.SuggestedAction ?? "Enable the brand or map the booking brand, then retry import.", cancellationToken);
            var providerError = _providerPolicy.BuildImportError(import, connection, OtaProviderImportErrorScenario.BookingBrandNeedsReview, brandResolution.ErrorCode, brandResolution.NeedsReviewReason);
            if (providerError is not null)
            {
                await RecordProviderImportErrorAsync(import, providerError, cancellationToken);
            }

            processed = await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
        }
        else
        {
            processed = await ProcessImportAsync(import, connection, Guid.Empty, cancellationToken);
        }
        await _repository.MarkWebhookEventAsync(new MarkOtaWebhookEventCommand
        {
            OtaWebhookEventId = webhook.OtaWebhookEventId,
            ProcessingStatus = processed.ImportStatus is "Failed" ? "Failed" : "Processed",
            ErrorCode = processed.ImportStatus is "Failed" ? "OTA_IMPORT_FAILED" : null,
            ErrorMessage = processed.ErrorMessage
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaWebhookEvent", AuditLogWriter.Create, hotelId: connection.HotelId, entityId: webhook.OtaWebhookEventId, newValue: new
        {
            processed.OtaReservationImportId,
            processed.ImportStatus,
            processed.ExternalReservationId
        }, cancellationToken: cancellationToken);

        await PublishProviderBookingNotificationAsync(processed, Guid.Empty, cancellationToken);

        return new OtaWebhookReceiveResultDto
        {
            Accepted = processed.ImportStatus is not "Failed",
            Duplicate = processed.ImportStatus is "Duplicate",
            Status = processed.ImportStatus,
            Message = StatusMessage(processed.ImportStatus),
            WebhookEventId = webhook.OtaWebhookEventId,
            ReservationImportId = processed.OtaReservationImportId
        };
    }

    public async Task<OtaPagedResult<OtaReservationImportDto>> ListImportsAsync(OtaListQueryDto query, bool includeRawPayload = false, CancellationToken cancellationToken = default)
    {
        var result = await _repository.ListReservationImportsAsync(new OtaReservationImportQuery
        {
            HotelId = query.HotelId,
            OtaConnectionId = query.ConnectionId,
            ImportStatus = Normalize(query.Status),
            Search = Normalize(query.Search),
            DateFrom = query.DateFrom,
            DateTo = query.DateTo,
            PageNumber = NormalizePage(query.Page),
            PageSize = NormalizePageSize(query.PageSize)
        }, cancellationToken);

        return new OtaPagedResult<OtaReservationImportDto>
        {
            Items = result.Items.Select(item => Map(item, includeRawPayload)).ToList(),
            TotalCount = result.TotalCount,
            Page = result.PageNumber,
            PageSize = result.PageSize
        };
    }

    public async Task<OtaReservationImportDto?> GetImportAsync(Guid importId, bool includeRawPayload, CancellationToken cancellationToken = default)
    {
        var record = await _repository.GetReservationImportAsync(importId, cancellationToken);
        return record is null ? null : Map(record, includeRawPayload);
    }

    public async Task<OtaApiResponse<OtaReservationImportDto>> RetryImportAsync(Guid importId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var import = await _repository.GetReservationImportAsync(importId, cancellationToken);
        if (import is null)
        {
            return Failure<OtaReservationImportDto>("OTA reservation import was not found.", "OTA_IMPORT_NOT_FOUND");
        }

        var connection = await _repository.GetConnectionAsync(import.OtaConnectionId, cancellationToken);
        if (connection is null)
        {
            return Failure<OtaReservationImportDto>("OTA connection was not found.", "OTA_CONNECTION_NOT_FOUND");
        }

        await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
        {
            OtaReservationImportId = importId,
            ImportStatus = "Processing"
        }, cancellationToken);

        var processed = await ProcessImportAsync(import, connection, actorId, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "OtaReservationImport", "Retry", actorId, import.HotelId, importId, newValue: new { processed.ImportStatus }, cancellationToken: cancellationToken);

        return new OtaApiResponse<OtaReservationImportDto>
        {
            Success = processed.ImportStatus is not "Failed",
            Message = StatusMessage(processed.ImportStatus),
            Data = Map(processed, includeRawPayload: false)
        };
    }

    public async Task<OtaApiResponse<OtaReservationImportDto>> ResolveImportAsync(Guid importId, OtaNeedsReviewResolutionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var import = await _repository.GetReservationImportAsync(importId, cancellationToken);
        if (import is null)
        {
            return Failure<OtaReservationImportDto>("OTA reservation import was not found.", "OTA_IMPORT_NOT_FOUND");
        }

        var action = Normalize(request.ResolutionAction) ?? "MarkResolved";
        var status = action.Equals("Ignore", StringComparison.OrdinalIgnoreCase) ? "Ignored" : "Processed";
        await _repository.ResolveNeedsReviewAsync(new ResolveOtaNeedsReviewCommand
        {
            NeedsReviewItemId = Guid.Empty,
            OtaReservationImportId = importId,
            ResolutionAction = action,
            ResolutionNote = request.Note,
            BookingId = request.BookingId,
            ActorId = actorId
        }, cancellationToken);

        await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
        {
            OtaReservationImportId = importId,
            ImportStatus = status,
            NeedsReviewReason = null,
            LinkedBookingId = request.BookingId,
            ErrorMessage = null
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaNeedsReview", action, actorId, import.HotelId, importId, newValue: request, cancellationToken: cancellationToken);

        var updated = await _repository.GetReservationImportAsync(importId, cancellationToken) ?? import;
        if (!status.Equals("Ignored", StringComparison.OrdinalIgnoreCase))
        {
            var connection = await _repository.GetConnectionAsync(import.OtaConnectionId, cancellationToken);
            if (connection is not null)
            {
                await QueueImportAvailabilityAsync(updated, connection, actorId, "OtaNeedsReviewResolution", cancellationToken);
            }
        }

        return new OtaApiResponse<OtaReservationImportDto>
        {
            Success = true,
            Message = $"OTA import {status.ToLowerInvariant()}.",
            Data = Map(updated, includeRawPayload: false)
        };
    }

    private async Task<OtaReservationImportRecord> ProcessImportAsync(OtaReservationImportRecord import, OtaHotelConnectionRecord connection, Guid actorId, CancellationToken cancellationToken)
    {
        var existingReference = await _repository.GetBookingReferenceAsync(import.OtaConnectionId, import.ExternalReservationId, cancellationToken);
        if (existingReference is not null && import.ReservationAction.Equals("Create", StringComparison.OrdinalIgnoreCase))
        {
            await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
            {
                OtaReservationImportId = import.OtaReservationImportId,
                ImportStatus = "Duplicate",
                LinkedBookingId = existingReference.BookingId
            }, cancellationToken);
            await RecordImportAriOutcomeAsync(import, connection, "OTA_ARI_DUPLICATE_SKIPPED", "Duplicate OTA delivery acknowledged; ARI availability was not queued again.", "Info", cancellationToken);
            return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
        }

        var action = NormalizeAction(import.ReservationAction);
        if (action.Equals("Modify", StringComparison.OrdinalIgnoreCase))
        {
            return await ProcessModificationImportAsync(import, connection, existingReference, actorId, cancellationToken);
        }

        var mappingReason = await MissingMappingReasonAsync(import, cancellationToken);
        if (mappingReason is not null)
        {
            await MoveToNeedsReviewAsync(import, mappingReason, "Complete OTA room/rate mapping, then retry import.", cancellationToken);
            return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
        }

        if (action.Equals("Cancel", StringComparison.OrdinalIgnoreCase))
        {
            if (existingReference is null)
            {
                await MoveToNeedsReviewAsync(import, "Cancellation could not be matched to an existing OTA booking reference.", "Link the existing booking or ignore the cancellation.", cancellationToken);
                var providerError = _providerPolicy.BuildImportError(import, connection, OtaProviderImportErrorScenario.CancellationBookingReferenceMissing);
                if (providerError is not null)
                {
                    await RecordProviderImportErrorAsync(import, providerError, cancellationToken);
                }

                return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
            }

            if (!connection.AutoCancelOnOtaCancellation)
            {
                await MoveToNeedsReviewAsync(import, "Automatic OTA cancellation is disabled for this connection.", "Review cancellation policy and cancel the booking manually if eligible.", cancellationToken);
                return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
            }

            var cancellationRisk = _providerPolicy.EvaluateCancellation(import, connection);
            if (cancellationRisk.NeedsReviewReason is not null)
            {
                await MoveToNeedsReviewAsync(import, cancellationRisk.NeedsReviewReason, cancellationRisk.SuggestedAction, cancellationToken);
                if (cancellationRisk.ProviderErrorCode is not null)
                {
                    var providerError = _providerPolicy.BuildImportError(import, connection, OtaProviderImportErrorScenario.CancellationLifecycleBlocked, cancellationRisk.ProviderErrorCode, cancellationRisk.NeedsReviewReason);
                    if (providerError is not null)
                    {
                        await RecordProviderImportErrorAsync(import, providerError, cancellationToken);
                    }
                }

                return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
            }

            var cancellation = await _bookingImportService.CancelBookingAsync(import, connection, existingReference.BookingId, actorId, cancellationToken);
            if (!cancellation.Success)
            {
                await MoveToNeedsReviewAsync(
                    import,
                    cancellation.NeedsReviewReason ?? "OTA cancellation could not be applied to the PMS booking.",
                    cancellation.SuggestedAction ?? "Review the booking lifecycle and cancel manually if eligible.",
                    cancellationToken);
                var providerError = _providerPolicy.BuildImportError(import, connection, OtaProviderImportErrorScenario.CancellationLifecycleBlocked, errorMessage: cancellation.NeedsReviewReason);
                if (providerError is not null)
                {
                    await RecordProviderImportErrorAsync(import, providerError, cancellationToken);
                }

                return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
            }

            await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
            {
                OtaReservationImportId = import.OtaReservationImportId,
                ImportStatus = "Processed",
                LinkedBookingId = cancellation.BookingId ?? existingReference.BookingId
            }, cancellationToken);

            await QueueImportAvailabilityAsync(import, connection, actorId, "OtaCancellation", cancellationToken);

            return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
        }

        if (!connection.AutoConfirmOtaBookings)
        {
            await MoveToNeedsReviewAsync(
                import,
                "Automatic OTA booking confirmation is disabled for this connection.",
                "Create or link the internal booking manually.",
                cancellationToken);
            return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
        }

        existingReference ??= await _repository.FindBookingReferenceByBookingSourceAsync(import.OtaConnectionId, import.ExternalReservationId, cancellationToken);
        if (existingReference is not null)
        {
            await _repository.CreateBookingReferenceAsync(new CreateOtaBookingReferenceCommand
            {
                BookingId = existingReference.BookingId,
                HotelId = import.HotelId,
                OtaConnectionId = import.OtaConnectionId,
                OtaChannelId = import.OtaChannelId,
                OtaBookingBrandId = import.OtaBookingBrandId,
                ExternalReservationId = import.ExternalReservationId,
                ExternalReservationCode = import.ExternalReservationCode
            }, cancellationToken);

            await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
            {
                OtaReservationImportId = import.OtaReservationImportId,
                ImportStatus = "Processed",
                LinkedBookingId = existingReference.BookingId
            }, cancellationToken);
            await _providerPolicy.ApplyPostBookingImportAsync(import, connection, existingReference.BookingId, cancellationToken);
            await QueueImportAvailabilityAsync(import, connection, actorId, "OtaReservationCreate", cancellationToken);
            return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
        }

        var createdBooking = await _bookingImportService.CreateBookingAsync(import, connection, actorId, cancellationToken);
        if (!createdBooking.Success || createdBooking.BookingId is null)
        {
            await MoveToNeedsReviewAsync(
                import,
                createdBooking.NeedsReviewReason ?? "OTA booking could not be created in PMS.",
                createdBooking.SuggestedAction ?? "Review the import, PMS setup, and OTA partner mapping, then retry.",
                cancellationToken);
            await RecordImportAriOutcomeAsync(
                import,
                connection,
                "OTA_BOOKING_CREATE_FAILED",
                createdBooking.NeedsReviewReason ?? "OTA booking could not be created in PMS.",
                "Error",
                cancellationToken);
            return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
        }

        var bookingId = createdBooking.BookingId.Value;
        await _repository.CreateBookingReferenceAsync(new CreateOtaBookingReferenceCommand
        {
            BookingId = bookingId,
            HotelId = import.HotelId,
            OtaConnectionId = import.OtaConnectionId,
            OtaChannelId = import.OtaChannelId,
            OtaBookingBrandId = import.OtaBookingBrandId,
            ExternalReservationId = import.ExternalReservationId,
            ExternalReservationCode = import.ExternalReservationCode
        }, cancellationToken);

        await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
        {
            OtaReservationImportId = import.OtaReservationImportId,
            ImportStatus = "Processed",
            LinkedBookingId = bookingId
        }, cancellationToken);

        await _providerPolicy.ApplyPostBookingImportAsync(import, connection, bookingId, cancellationToken);
        await QueueImportAvailabilityAsync(import, connection, actorId, "OtaReservationCreate", cancellationToken);

        return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
    }

    private async Task<OtaReservationImportRecord> ProcessModificationImportAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        OtaBookingReferenceRecord? existingReference,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var bookingReference = existingReference
            ?? (_modificationMatchingService is null
                ? await _repository.FindBookingReferenceByBookingSourceAsync(import.OtaConnectionId, import.ExternalReservationId, cancellationToken)
                : await _modificationMatchingService.MatchAsync(import, cancellationToken));
        var externalMessageId = ExtractString(import.NormalizedPayloadJson ?? string.Empty, "externalMessageId");
        var externalModifiedOnUtc = ExtractDateTime(import.NormalizedPayloadJson ?? string.Empty, "externalModifiedOnUtc");
        var existingReviewForImport = await _repository.GetModificationReviewByImportAsync(import.OtaReservationImportId, cancellationToken);

        var duplicate = string.IsNullOrWhiteSpace(externalMessageId)
            ? null
            : await _repository.GetModificationReviewByMessageAsync(import.OtaConnectionId, externalMessageId, import.ExternalReservationId, cancellationToken);
        if (duplicate is not null && duplicate.OtaModificationReviewId != existingReviewForImport?.OtaModificationReviewId)
        {
            await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
            {
                OtaReservationImportId = import.OtaReservationImportId,
                ImportStatus = "Duplicate",
                LinkedBookingId = duplicate.BookingId
            }, cancellationToken);

            await _repository.AddModificationStatusHistoryAsync(new AddOtaModificationStatusHistoryCommand
            {
                OtaModificationReviewId = duplicate.OtaModificationReviewId,
                OldStatus = duplicate.ReviewStatus,
                NewStatus = "Duplicate",
                Reason = "Duplicate OTA modification message",
                ChangedBy = actorId == Guid.Empty ? null : actorId
            }, cancellationToken);

            await RecordModificationOutcomeAsync(import, duplicate.OtaModificationReviewId, "DUPLICATE_MODIFICATION", "Duplicate OTA modification message acknowledged; no booking or ARI mutation was performed.", "Info", cancellationToken);

            return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
        }

        var isStale = bookingReference?.LastExternalModifiedOnUtc is { } lastModified &&
            externalModifiedOnUtc.HasValue &&
            externalModifiedOnUtc.Value <= lastModified;

        if (_modificationComparisonService is null || _modificationRiskService is null || _modificationValidationService is null)
        {
            if (bookingReference is not null && connection.AutoApplyOtaModifications)
            {
                await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
                {
                    OtaReservationImportId = import.OtaReservationImportId,
                    ImportStatus = "Processed",
                    LinkedBookingId = bookingReference.BookingId
                }, cancellationToken);

                await QueueImportAvailabilityAsync(import, connection, actorId, "OtaModification", cancellationToken);
                return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
            }

            await MoveToNeedsReviewAsync(import, "OTA modification requires manual review.", "Open the booking, compare changed stay details, and apply manually.", cancellationToken);
            return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
        }

        var currentBookingSnapshot = bookingReference is null
            ? null
            : await _repository.GetCurrentBookingSnapshotAsync(import.OtaConnectionId, bookingReference.BookingId, cancellationToken);
        var comparison = _modificationComparisonService.Compare(import, bookingReference, currentBookingSnapshot);
        await EnrichMappingSnapshotsAsync(import, comparison, cancellationToken);
        var risk = _modificationRiskService.Classify(comparison.Changes, connection);
        var validation = await _modificationValidationService.ValidateAsync(import, bookingReference, comparison.Changes, cancellationToken);
        var reviewStatus = isStale
            ? "Ignored"
            : validation.ValidationStatus.Equals("Valid", StringComparison.OrdinalIgnoreCase) && risk.CanAutoApply
                ? "Validated"
                : "NeedsReview";

        var review = await _repository.UpsertModificationReviewAsync(new UpsertOtaModificationReviewCommand
        {
            OtaModificationReviewId = existingReviewForImport?.OtaModificationReviewId,
            OtaReservationImportId = import.OtaReservationImportId,
            OtaConnectionId = import.OtaConnectionId,
            HotelId = import.HotelId,
            OtaChannelId = import.OtaChannelId,
            BookingId = bookingReference?.BookingId,
            ExternalReservationId = import.ExternalReservationId,
            ExternalReservationCode = import.ExternalReservationCode,
            ExternalMessageId = externalMessageId,
            ExternalModifiedOnUtc = externalModifiedOnUtc,
            ModificationType = comparison.ModificationType,
            RiskLevel = risk.RiskLevel,
            ReviewStatus = reviewStatus,
            CanAutoApply = !isStale && risk.CanAutoApply,
            RequiresApproval = isStale || risk.RequiresApproval,
            CurrentBookingSnapshotJson = JsonSerializer.Serialize(comparison.CurrentSnapshot, JsonOptions),
            OtaModifiedSnapshotJson = JsonSerializer.Serialize(comparison.ModifiedSnapshot, JsonOptions),
            ImpactSummaryJson = JsonSerializer.Serialize(comparison.ImpactSummary, JsonOptions),
            ValidationStatus = validation.ValidationStatus,
            ValidationErrorsJson = JsonSerializer.Serialize(validation.Errors, JsonOptions),
            RawPayloadJson = import.RawPayloadJson
        }, cancellationToken);

        await PublishModificationNotificationAsync("OTA_MODIFICATION_RECEIVED", review, comparison, actorId, cancellationToken);

        await _repository.ReplaceModificationChangesAsync(
            review.OtaModificationReviewId,
            comparison.Changes.Select(change => new OtaModificationChangeRecord
            {
                OtaModificationReviewId = review.OtaModificationReviewId,
                ChangeGroup = change.ChangeGroup,
                FieldName = change.FieldName,
                OldValue = change.OldValue,
                NewValue = change.NewValue,
                ChangeSeverity = change.ChangeSeverity,
                RequiresInventoryRecheck = change.RequiresInventoryRecheck,
                RequiresRateRecalculation = change.RequiresRateRecalculation,
                RequiresPaymentUpdate = change.RequiresPaymentUpdate,
                RequiresGuestReview = change.RequiresGuestReview,
                ApplyStatus = change.ApplyStatus,
                ApplyMessage = change.ApplyMessage,
                CreatedOnUtc = DateTime.UtcNow
            }).ToList(),
            cancellationToken);

        await _repository.AddModificationStatusHistoryAsync(new AddOtaModificationStatusHistoryCommand
        {
            OtaModificationReviewId = review.OtaModificationReviewId,
            OldStatus = null,
            NewStatus = reviewStatus,
            Reason = isStale ? "Stale OTA modification message ignored" : "OTA modification compared and validated",
            ChangedBy = actorId == Guid.Empty ? null : actorId
        }, cancellationToken);

        if (isStale)
        {
            await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
            {
                OtaReservationImportId = import.OtaReservationImportId,
                ImportStatus = "Ignored",
                LinkedBookingId = bookingReference?.BookingId
            }, cancellationToken);

            await RecordModificationOutcomeAsync(import, review.OtaModificationReviewId, "OLDER_MODIFICATION_IGNORED", "Older OTA modification message ignored because a newer version is already linked to the booking.", "Info", cancellationToken);

            return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
        }

        if (review.CanAutoApply && _modificationApplyService is not null)
        {
            var apply = await _modificationApplyService.ApplyAsync(review.OtaModificationReviewId, new OtaModificationApplyRequest { Remarks = "Auto-applied by OTA modification policy." }, actorId, cancellationToken);
            if (apply.Success)
            {
                var appliedReview = await _repository.GetModificationReviewAsync(review.OtaModificationReviewId, cancellationToken) ?? review;
                await PublishModificationNotificationAsync("OTA_MODIFICATION_AUTO_APPLIED", appliedReview, comparison, actorId, cancellationToken);
            }
            else
            {
                await _repository.MarkModificationReviewAsync(new MarkOtaModificationReviewCommand
                {
                    OtaModificationReviewId = review.OtaModificationReviewId,
                    ReviewStatus = "Failed",
                    ApplyErrorMessage = apply.Message
                }, cancellationToken);

                await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
                {
                    OtaReservationImportId = import.OtaReservationImportId,
                    ImportStatus = "Failed",
                    LinkedBookingId = bookingReference?.BookingId,
                    ErrorMessage = apply.Message
                }, cancellationToken);

                await RecordModificationOutcomeAsync(import, review.OtaModificationReviewId, "OTA_MODIFICATION_APPLY_FAILED", apply.Message, "Error", cancellationToken);
                await PublishModificationNotificationAsync("OTA_MODIFICATION_FAILED", review, comparison, actorId, cancellationToken, apply.Message);
            }

            return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
        }

        await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
        {
            OtaReservationImportId = import.OtaReservationImportId,
            ImportStatus = "NeedsReview",
            NeedsReviewReason = validation.ValidationStatus.Equals("Valid", StringComparison.OrdinalIgnoreCase)
                ? "OTA modification requires approval before apply."
                : "OTA modification has validation warnings or blockers.",
            LinkedBookingId = bookingReference?.BookingId
        }, cancellationToken);

            await _repository.CreateNeedsReviewAsync(new CreateOtaNeedsReviewCommand
            {
                HotelId = import.HotelId,
                OtaConnectionId = import.OtaConnectionId,
                OtaReservationImportId = import.OtaReservationImportId,
                ReviewReason = "OTA modification requires manual review.",
                SuggestedAction = "Open OTA Modifications to compare, validate, approve, or reject the change."
            }, cancellationToken);

            if (validation.ValidationStatus.Equals("Invalid", StringComparison.OrdinalIgnoreCase))
            {
                await RecordModificationOutcomeAsync(import, review.OtaModificationReviewId, "OTA_MODIFICATION_VALIDATION_FAILED", "OTA modification has blocking validation errors and requires operations review.", "Error", cancellationToken);
                await PublishModificationNotificationAsync("OTA_MODIFICATION_FAILED", review, comparison, actorId, cancellationToken, "Blocking validation errors.");
            }
            else
            {
                var providerError = _providerPolicy.BuildImportError(import, connection, OtaProviderImportErrorScenario.ModificationNeedsReview);
                if (providerError is not null)
                {
                    await RecordModificationOutcomeAsync(import, review.OtaModificationReviewId, providerError.ErrorCode, providerError.ErrorMessage, providerError.Severity, cancellationToken);
                }

                await PublishModificationNotificationAsync("OTA_MODIFICATION_NEEDS_REVIEW", review, comparison, actorId, cancellationToken);
            }

        return await _repository.GetReservationImportAsync(import.OtaReservationImportId, cancellationToken) ?? import;
    }

    private async Task EnrichMappingSnapshotsAsync(OtaReservationImportRecord import, OtaModificationComparisonResult comparison, CancellationToken cancellationToken)
    {
        var roomMappings = await _repository.ListRoomTypeMappingsAsync(import.OtaConnectionId, cancellationToken);
        var rateMappings = await _repository.ListRatePlanMappingsAsync(import.OtaConnectionId, cancellationToken);

        var currentRoom = FindRoomMapping(roomMappings, comparison.CurrentSnapshot.ExternalRoomTypeCode);
        var modifiedRoom = FindRoomMapping(roomMappings, comparison.ModifiedSnapshot.ExternalRoomTypeCode);
        var currentRate = FindRateMapping(rateMappings, comparison.CurrentSnapshot.ExternalRatePlanCode);
        var modifiedRate = FindRateMapping(rateMappings, comparison.ModifiedSnapshot.ExternalRatePlanCode);

        comparison.CurrentSnapshot.RoomTypeId = currentRoom?.RoomTypeId;
        comparison.ModifiedSnapshot.RoomTypeId = modifiedRoom?.RoomTypeId;
        comparison.CurrentSnapshot.RoomTypeName = currentRoom?.RoomTypeName ?? currentRoom?.ExternalRoomTypeName;
        comparison.ModifiedSnapshot.RoomTypeName = modifiedRoom?.RoomTypeName ?? modifiedRoom?.ExternalRoomTypeName;
        comparison.CurrentSnapshot.RatePlanId = currentRate?.RatePlanId;
        comparison.ModifiedSnapshot.RatePlanId = modifiedRate?.RatePlanId;
        comparison.CurrentSnapshot.RatePlanName = currentRate?.RatePlanName ?? currentRate?.ExternalRatePlanName;
        comparison.ModifiedSnapshot.RatePlanName = modifiedRate?.RatePlanName ?? modifiedRate?.ExternalRatePlanName;
        comparison.ImpactSummary.OldRoomTypeId = comparison.CurrentSnapshot.RoomTypeId;
        comparison.ImpactSummary.NewRoomTypeId = comparison.ModifiedSnapshot.RoomTypeId ?? comparison.CurrentSnapshot.RoomTypeId;
    }

    private async Task RecordModificationOutcomeAsync(
        OtaReservationImportRecord import,
        Guid reviewId,
        string code,
        string message,
        string severity,
        CancellationToken cancellationToken)
    {
        await _repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            HotelId = import.HotelId,
            OtaConnectionId = import.OtaConnectionId,
            OtaChannelId = import.OtaChannelId,
            ErrorSource = "Modification",
            Severity = severity,
            ErrorCode = code,
            ErrorMessage = message,
            RelatedEntityType = "OtaModification",
            RelatedEntityId = reviewId
        }, cancellationToken);
    }

    private async Task PublishModificationNotificationAsync(
        string eventCode,
        OtaModificationReviewRecord review,
        OtaModificationComparisonResult comparison,
        Guid actorId,
        CancellationToken cancellationToken,
        string? message = null)
    {
        if (_notificationPublisher is null)
        {
            return;
        }

        var variables = NotificationRenderingData.ForOtaModification(
            review.ExternalReservationId,
            review.BookingNumber,
            review.ReviewStatus,
            review.RiskLevel,
            comparison.ModifiedSnapshot.GuestName,
            comparison.ModifiedSnapshot.CheckInDate,
            comparison.ModifiedSnapshot.CheckoutDate,
            comparison.ImpactSummary.AmountDifference,
            $"/distribution/ota-modifications/{review.OtaModificationReviewId}");
        variables["Message"] = message;

        await _notificationPublisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = eventCode,
            HotelId = review.HotelId,
            Channel = "InApp",
            RecipientType = "Role",
            RecipientName = "OTA operations",
            RecipientAddress = "ota-operations",
            Subject = eventCode.Replace('_', ' '),
            Body = message ?? $"OTA modification {review.ReviewStatus} for reservation {review.ExternalReservationId}.",
            RelatedEntityType = "OtaModification",
            RelatedEntityId = review.OtaModificationReviewId,
            Priority = review.RiskLevel is "High" or "Critical" ? "High" : "Normal",
            ActorId = actorId == Guid.Empty ? null : actorId,
            Variables = variables
        }, cancellationToken);
    }

    private async Task PublishProviderBookingNotificationAsync(OtaReservationImportRecord import, Guid actorId, CancellationToken cancellationToken)
    {
        var notification = _providerPolicy.BuildBookingNotification(import);
        if (_notificationPublisher is null || notification is null)
        {
            return;
        }

        await _notificationPublisher.PublishAsync(new NotificationEventPayload
        {
            EventCode = notification.EventCode,
            HotelId = import.HotelId,
            Channel = "InApp",
            RecipientType = "Role",
            RecipientName = "OTA operations",
            RecipientAddress = "ota-operations",
            RecipientUserId = actorId == Guid.Empty ? null : actorId,
            Subject = notification.Subject,
            Body = notification.Body,
            RelatedEntityType = "OtaReservationImport",
            RelatedEntityId = import.OtaReservationImportId,
            Priority = notification.Priority,
            Severity = import.ImportStatus.Equals("Failed", StringComparison.OrdinalIgnoreCase) ? "Critical" : "Info",
            DeepLink = $"/admin/distribution/ota/imports/{import.OtaReservationImportId:D}",
            ActorId = actorId == Guid.Empty ? null : actorId,
            Variables = notification.Variables
        }, cancellationToken);
    }

    private async Task QueueImportAvailabilityAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        Guid actorId,
        string relatedEntityType,
        CancellationToken cancellationToken)
    {
        if (_ariSyncService is null)
        {
            return;
        }

        if (connection.SkipSourceOtaAfterOtaBookingImport)
        {
            await RecordImportAriOutcomeAsync(import, connection, "OTA_ARI_SOURCE_SKIP_POLICY", "Source OTA skip policy applied; ARI availability was not queued for this import.", "Info", cancellationToken);
            return;
        }

        try
        {
            var queued = await _ariSyncService.QueuePostCommitAriSyncAsync(import.HotelId, relatedEntityType, import.OtaReservationImportId, actorId, cancellationToken);
            await AuditLogWriter.WriteAsync(_auditLogService, "OtaReservationImportAri", queued > 0 ? "Queued" : "Skipped", actorId, import.HotelId, import.OtaReservationImportId, newValue: new
            {
                relatedEntityType,
                QueuedCount = queued,
                import.ExternalReservationId,
                import.CheckInDate,
                import.CheckoutDate
            }, cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            await RecordImportAriOutcomeAsync(import, connection, "OTA_ARI_QUEUE_FAILED", ex.Message, "Warning", cancellationToken);
        }
    }

    private async Task RecordImportAriOutcomeAsync(
        OtaReservationImportRecord import,
        OtaHotelConnectionRecord connection,
        string code,
        string message,
        string severity,
        CancellationToken cancellationToken)
    {
        await _repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            HotelId = import.HotelId,
            OtaConnectionId = import.OtaConnectionId,
            OtaChannelId = import.OtaChannelId,
            ErrorSource = NormalizeAction(import.ReservationAction) switch
            {
                "Cancel" => "Cancellation",
                "Modify" => "Modification",
                _ => "Import"
            },
            Severity = severity,
            ErrorCode = code,
            ErrorMessage = message,
            RelatedEntityType = "OtaReservationImport",
            RelatedEntityId = import.OtaReservationImportId
        }, cancellationToken);

        await AuditLogWriter.WriteAsync(_auditLogService, "OtaReservationImportAri", code, hotelId: connection.HotelId, entityId: import.OtaReservationImportId, newValue: new
        {
            import.ExternalReservationId,
            message
        }, cancellationToken: cancellationToken);
    }

    private Task RecordProviderImportErrorAsync(
        OtaReservationImportRecord import,
        OtaProviderImportError error,
        CancellationToken cancellationToken) =>
        _repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            HotelId = import.HotelId,
            OtaConnectionId = import.OtaConnectionId,
            OtaChannelId = import.OtaChannelId,
            ErrorSource = error.ErrorSource,
            Severity = error.Severity,
            ErrorCode = error.ErrorCode,
            ErrorMessage = error.ErrorMessage,
            RelatedEntityType = "OtaReservationImport",
            RelatedEntityId = import.OtaReservationImportId
        }, cancellationToken);

    private async Task MoveToNeedsReviewAsync(OtaReservationImportRecord import, string reason, string suggestedAction, CancellationToken cancellationToken)
    {
        await _repository.MarkReservationImportAsync(new MarkOtaReservationImportCommand
        {
            OtaReservationImportId = import.OtaReservationImportId,
            ImportStatus = "NeedsReview",
            NeedsReviewReason = reason
        }, cancellationToken);

        await _repository.CreateNeedsReviewAsync(new CreateOtaNeedsReviewCommand
        {
            HotelId = import.HotelId,
            OtaConnectionId = import.OtaConnectionId,
            OtaReservationImportId = import.OtaReservationImportId,
            ReviewReason = reason,
            SuggestedAction = _providerPolicy.BuildNeedsReviewSuggestedAction(import, suggestedAction)
        }, cancellationToken);
    }

    private async Task<string?> MissingMappingReasonAsync(OtaReservationImportRecord import, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(import.ExternalRoomTypeCode))
        {
            var roomMappings = await _repository.ListRoomTypeMappingsAsync(import.OtaConnectionId, cancellationToken);
            if (!roomMappings.Any(item => item.IsActive && item.ExternalRoomTypeCode.Equals(import.ExternalRoomTypeCode, StringComparison.OrdinalIgnoreCase)))
            {
                return $"OTA room type '{import.ExternalRoomTypeCode}' is not mapped.";
            }
        }

        if (!string.IsNullOrWhiteSpace(import.ExternalRatePlanCode))
        {
            var rateMappings = await _repository.ListRatePlanMappingsAsync(import.OtaConnectionId, cancellationToken);
            if (!rateMappings.Any(item => item.IsActive && item.ExternalRatePlanCode.Equals(import.ExternalRatePlanCode, StringComparison.OrdinalIgnoreCase)))
            {
                return $"OTA rate plan '{import.ExternalRatePlanCode}' is not mapped.";
            }
        }

        return null;
    }

    private static OtaRoomTypeMappingRecord? FindRoomMapping(IEnumerable<OtaRoomTypeMappingRecord> mappings, string? externalRoomTypeCode) =>
        string.IsNullOrWhiteSpace(externalRoomTypeCode)
            ? null
            : mappings.FirstOrDefault(mapping => mapping.IsActive && mapping.ExternalRoomTypeCode.Equals(externalRoomTypeCode, StringComparison.OrdinalIgnoreCase));

    private static OtaRatePlanMappingRecord? FindRateMapping(IEnumerable<OtaRatePlanMappingRecord> mappings, string? externalRatePlanCode) =>
        string.IsNullOrWhiteSpace(externalRatePlanCode)
            ? null
            : mappings.FirstOrDefault(mapping => mapping.IsActive && mapping.ExternalRatePlanCode.Equals(externalRatePlanCode, StringComparison.OrdinalIgnoreCase));

    private async Task FailWebhookAsync(OtaWebhookEventRecord webhook, string code, string message, CancellationToken cancellationToken)
    {
        await _repository.MarkWebhookEventAsync(new MarkOtaWebhookEventCommand
        {
            OtaWebhookEventId = webhook.OtaWebhookEventId,
            ProcessingStatus = "Failed",
            ErrorCode = code,
            ErrorMessage = message
        }, cancellationToken);

        await _repository.RecordErrorAsync(new RecordOtaErrorCommand
        {
            HotelId = webhook.HotelId,
            OtaConnectionId = webhook.OtaConnectionId,
            OtaChannelId = webhook.OtaChannelId,
            ErrorSource = "Webhook",
            Severity = "Error",
            ErrorCode = code,
            ErrorMessage = message,
            RelatedEntityType = "OtaWebhookEvent",
            RelatedEntityId = webhook.OtaWebhookEventId
        }, cancellationToken);
    }

    private async Task<OtaHotelConnectionRecord?> FindConnectionAsync(OtaChannelRecord channel, string rawPayload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken)
    {
        var externalHotelCode = _providerPolicy.ResolveProviderHotelCode(channel.ChannelCode, headers)
            ?? ExtractString(rawPayload, "hotel_id")
            ?? ExtractString(rawPayload, "hotelId")
            ?? ExtractString(rawPayload, "hotelCode")
            ?? ExtractString(rawPayload, "hotel_code")
            ?? ExtractString(rawPayload, "HotelCode")
            ?? ExtractString(rawPayload, "hotel_code");

        if (string.IsNullOrWhiteSpace(externalHotelCode))
        {
            return null;
        }

        externalHotelCode = externalHotelCode.Trim();
        var page = 1;
        const int pageSize = 100;
        PagedResult<OtaHotelConnectionRecord> result;
        do
        {
            result = await _repository.ListConnectionsAsync(new OtaConnectionQuery
            {
                OtaChannelId = channel.OtaChannelId,
                Status = "Active",
                Search = externalHotelCode,
                PageNumber = page,
                PageSize = pageSize
            }, cancellationToken);

            var match = result.Items.FirstOrDefault(item =>
                item.IsReservationImportEnabled &&
                item.ExternalHotelCode.Equals(externalHotelCode, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }

            page++;
        }
        while (result.Items.Count == pageSize && (page - 1) * pageSize < result.TotalCount);

        return null;
    }

    private static OtaConnectionContext ToContext(OtaHotelConnectionRecord connection) => new()
    {
        OtaConnectionId = connection.OtaConnectionId,
        HotelId = connection.HotelId,
        OtaChannelId = connection.OtaChannelId,
        OtaCode = connection.ChannelCode,
        ExternalHotelCode = connection.ExternalHotelCode,
        Environment = connection.Environment,
        CredentialReference = connection.CredentialReference,
        WebhookSecretReference = connection.WebhookSecretReference,
        CertificateReference = connection.CertificateReference,
        ProviderMode = connection.ProviderMode,
        ApiBaseUrl = connection.ApiBaseUrl,
        OAuthClientIdReference = connection.OAuthClientIdReference,
        OAuthClientSecretReference = connection.OAuthClientSecretReference,
        AccessTokenCacheKey = connection.AccessTokenCacheKey,
        AccessTokenExpiresOnUtc = connection.AccessTokenExpiresOnUtc,
        AgodaApiVersion = connection.AgodaApiVersion,
        WhitelistedIpNotes = connection.WhitelistedIpNotes
    };

    private static OtaReservationImportDto Map(OtaReservationImportRecord record, bool includeRawPayload) => new()
    {
        OtaReservationImportId = record.OtaReservationImportId,
        OtaWebhookEventId = record.OtaWebhookEventId,
        OtaConnectionId = record.OtaConnectionId,
        HotelId = record.HotelId,
        OtaChannelId = record.OtaChannelId,
        ChannelCode = record.ChannelCode,
        ReservationAction = record.ReservationAction,
        ExternalReservationId = record.ExternalReservationId,
        ExternalReservationCode = record.ExternalReservationCode,
        ExternalRoomTypeCode = record.ExternalRoomTypeCode,
        ExternalRatePlanCode = record.ExternalRatePlanCode,
        CheckInDate = record.CheckInDate,
        CheckoutDate = record.CheckoutDate,
        GuestName = record.GuestName,
        GuestEmail = record.GuestEmail,
        GuestMobile = MaskPhone(record.GuestMobile),
        Adults = record.Adults,
        Children = record.Children,
        TotalAmount = record.TotalAmount,
        CommissionAmount = record.CommissionAmount,
        ReferenceSellAmount = record.ReferenceSellAmount,
        NetInclusiveAmount = record.NetInclusiveAmount,
        AgodaPriceJson = record.AgodaPriceJson,
        GrossAmount = record.GrossAmount,
        NetAmount = record.NetAmount,
        TaxOnCommissionAmount = record.TaxOnCommissionAmount,
        ExpediaBusinessModel = record.ExpediaBusinessModel,
        VirtualCardStatus = record.VirtualCardStatus,
        VirtualCardTokenReference = Redact(record.VirtualCardTokenReference),
        MaskedCardNumber = record.MaskedCardNumber,
        VirtualCardActivationDate = record.VirtualCardActivationDate,
        VirtualCardExpiryDate = record.VirtualCardExpiryDate,
        ProviderConfirmationStatus = record.ProviderConfirmationStatus,
        ProviderConfirmationNumber = record.ProviderConfirmationNumber,
        ProviderConfirmedOnUtc = record.ProviderConfirmedOnUtc,
        ProviderConfirmationError = record.ProviderConfirmationError,
        OtaBookingBrandId = record.OtaBookingBrandId,
        OtaBookingBrandCode = record.BrandCode,
        GoMmtBookingVoucherUrl = record.GoMmtBookingVoucherUrl,
        GoMmtPaymentStatus = record.GoMmtPaymentStatus,
        GoMmtCustomerPaymentStatus = record.GoMmtCustomerPaymentStatus,
        GoMmtInvoiceStatus = record.GoMmtInvoiceStatus,
        IsMyBizBooking = record.IsMyBizBooking,
        IsMyPartnerBooking = record.IsMyPartnerBooking,
        GoMmtRawPaymentJson = includeRawPayload ? MaskPaymentPayload(record.GoMmtRawPaymentJson) : null,
        CurrencyCode = record.CurrencyCode,
        PaymentCollectType = record.PaymentCollectType,
        ImportStatus = record.ImportStatus,
        NeedsReviewReason = record.NeedsReviewReason,
        LinkedBookingId = record.LinkedBookingId,
        ProcessedOnUtc = record.ProcessedOnUtc,
        RawPayloadJson = includeRawPayload ? MaskPaymentPayload(record.RawPayloadJson) : null,
        NormalizedPayloadJson = record.NormalizedPayloadJson,
        ErrorMessage = record.ErrorMessage,
        CreatedOnUtc = record.CreatedOnUtc
    };

    private static OtaNormalizedReservationDto? DeserializeNormalized(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<OtaNormalizedReservationDto>(json, JsonOptions); }
        catch (JsonException) { return null; }
    }

    private static string NormalizeAction(string? value)
    {
        var candidate = Normalize(value) ?? "Create";
        if (candidate.Contains("cancel", StringComparison.OrdinalIgnoreCase)) return "Cancel";
        if (candidate.Contains("modify", StringComparison.OrdinalIgnoreCase) || candidate.Contains("modif", StringComparison.OrdinalIgnoreCase) || candidate.Contains("update", StringComparison.OrdinalIgnoreCase)) return "Modify";
        return candidate.Contains("delete", StringComparison.OrdinalIgnoreCase) ? "Cancel" : "Create";
    }

    private static string StatusMessage(string status) => status switch
    {
        "Processed" => "OTA reservation import processed.",
        "Duplicate" => "Duplicate OTA reservation acknowledged.",
        "NeedsReview" => "OTA reservation import requires review.",
        "Failed" => "OTA reservation import failed.",
        "Ignored" => "OTA reservation import ignored.",
        _ => "OTA reservation import received."
    };

    private static string? ExtractString(string rawPayload, string property)
    {
        if (string.IsNullOrWhiteSpace(rawPayload) || !rawPayload.TrimStart().StartsWith("{", StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(rawPayload);
            return TryGetString(document.RootElement, property);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static DateTime? ExtractDateTime(string rawPayload, string property)
    {
        var value = ExtractString(rawPayload, property);
        return DateTime.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var result)
            ? result
            : null;
    }

    private static string? TryGetString(JsonElement element, string property)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var item in element.EnumerateObject())
            {
                if (item.Name.Equals(property, StringComparison.OrdinalIgnoreCase))
                {
                    return item.Value.ValueKind == JsonValueKind.String ? item.Value.GetString() : item.Value.ToString();
                }

                var nested = TryGetString(item.Value, property);
                if (!string.IsNullOrWhiteSpace(nested)) return nested;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                var nested = TryGetString(item, property);
                if (!string.IsNullOrWhiteSpace(nested)) return nested;
            }
        }

        return null;
    }

    private static string? Header(IReadOnlyDictionary<string, string> headers, string name) =>
        headers.TryGetValue(name, out var value)
            ? value
            : headers.FirstOrDefault(item => item.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;

    private static bool IsSameCode(string left, string right) =>
        NormalizeCode(left).Equals(NormalizeCode(right), StringComparison.OrdinalIgnoreCase);

    private static string NormalizeCode(string value) =>
        (value ?? string.Empty).Trim().Replace("-", "_", StringComparison.Ordinal).ToUpperInvariant();

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private static string? MaskPaymentPayload(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        var masked = value;
        foreach (var key in new[] { "cardNumber", "credit_card", "cvv", "cvc", "paymentToken" })
        {
            masked = System.Text.RegularExpressions.Regex.Replace(masked, $"(\"{key}\"\\s*:\\s*\")([^\"]+)(\")", $"$1***$3", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        return masked;
    }

    private static string? MaskPhone(string? value) =>
        string.IsNullOrWhiteSpace(value) || value.Length < 5 ? value : new string('*', Math.Max(0, value.Length - 4)) + value[^4..];

    private static string? Redact(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : "configured";

    private static OtaApiResponse<T> Failure<T>(string message, string code) => new()
    {
        Success = false,
        Message = $"{message} ({code})"
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;
}
