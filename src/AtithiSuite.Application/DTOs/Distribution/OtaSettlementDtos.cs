namespace AtithiSuite.Application.DTOs.Distribution;

public sealed class GoMmtSettlementPage
{
    public IReadOnlyList<GoMmtSettlementRecordDto> Items { get; set; } = Array.Empty<GoMmtSettlementRecordDto>();
    public int TotalCount { get; set; }
}

public sealed class GoMmtSettlementRecordDto
{
    public Guid SettlementRecordId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public string? BrandCode { get; set; }
    public Guid? BookingId { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string? PaymentCollectType { get; set; }
    public decimal? GrossAmount { get; set; }
    public decimal? CommissionAmount { get; set; }
    public decimal? TdsAmount { get; set; }
    public decimal? GstOnCommissionAmount { get; set; }
    public decimal? NetSettlementAmount { get; set; }
    public string SettlementStatus { get; set; } = "Pending";
    public string? BankReferenceNumber { get; set; }
    public DateOnly? SettlementDate { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class GoMmtSettlementReconcileRequest
{
    public string Action { get; set; } = "MarkReconciled";
    public decimal? SettledAmount { get; set; }
    public string? BankReferenceNumber { get; set; }
    public DateOnly? SettlementDate { get; set; }
    public string? Note { get; set; }
    public string? RowVersion { get; set; }
}

public sealed class GoMmtInvoiceUploadPage
{
    public IReadOnlyList<GoMmtInvoiceUploadRecordDto> Items { get; set; } = Array.Empty<GoMmtInvoiceUploadRecordDto>();
    public int TotalCount { get; set; }
}

public sealed class GoMmtInvoiceUploadRecordDto
{
    public Guid InvoiceUploadRecordId { get; set; }
    public Guid HotelId { get; set; }
    public Guid OtaConnectionId { get; set; }
    public int OtaChannelId { get; set; }
    public int? OtaBookingBrandId { get; set; }
    public string? BrandCode { get; set; }
    public Guid BookingId { get; set; }
    public Guid? InvoiceId { get; set; }
    public string ExternalReservationId { get; set; } = string.Empty;
    public string UploadStatus { get; set; } = "Pending";
    public DateTime? UploadedOnUtc { get; set; }
    public string? ProviderReferenceNumber { get; set; }
    public string? ErrorMessage { get; set; }
    public bool ManualTracking { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public sealed class GoMmtInvoiceUploadRequest
{
    public string Action { get; set; } = "Upload";
    public Guid? InvoiceId { get; set; }
    public string? InvoiceFileReference { get; set; }
    public string? ProviderReferenceNumber { get; set; }
    public string? Note { get; set; }
}
