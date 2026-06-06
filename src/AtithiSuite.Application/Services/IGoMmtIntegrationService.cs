using AtithiSuite.Application.DTOs.Distribution;

namespace AtithiSuite.Application.Services;

public interface IGoMmtIntegrationService
{
    Task<GoMmtConnectionSettingsResponse?> GetSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<GoMmtConnectionSettingsResponse>> SaveSettingsAsync(Guid connectionId, GoMmtConnectionSettingsRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<GoMmtTokenValidationResponse>> ValidateTokenAsync(Guid connectionId, GoMmtTokenValidationRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<GoMmtProductFetchResponse>> FetchProductsAsync(Guid connectionId, GoMmtProductFetchRequest request, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<GoMmtAriSyncResponse>> QueueAriSyncAsync(Guid connectionId, GoMmtAriSyncRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<GoMmtBookingPullResponse>> PullBookingsAsync(Guid connectionId, GoMmtBookingPullRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<GoMmtPaymentPullResponse>> PullPaymentsAsync(Guid connectionId, GoMmtPaymentPullRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<GoMmtHealthPage> ListHealthAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<GoMmtSettlementPage> ListSettlementsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<GoMmtSettlementRecordDto>> ReconcileSettlementAsync(Guid settlementRecordId, GoMmtSettlementReconcileRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<GoMmtInvoiceUploadPage> ListInvoiceUploadsAsync(OtaListQueryDto query, CancellationToken cancellationToken = default);
    Task<OtaApiResponse<GoMmtInvoiceUploadRecordDto>> UploadInvoiceAsync(Guid invoiceUploadRecordId, GoMmtInvoiceUploadRequest request, Guid actorId, CancellationToken cancellationToken = default);
}
