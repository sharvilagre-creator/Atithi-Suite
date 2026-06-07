namespace AtithiSuite.Application.DTOs.Housekeeping;

public static class LinenValues
{
    public static readonly string[] LocationTypes =
    [
        "MainStore", "FloorPantry", "Room", "DirtyCollection", "InternalLaundry",
        "ExternalLaundry", "Vendor", "DamagedStore", "LostWriteOff"
    ];

    public static readonly string[] ConditionStatuses =
    [
        "Clean", "Dirty", "InLaundry", "Damaged", "Lost", "Discarded", "UnderRepair"
    ];

    public static readonly string[] StockTransactionTypes =
    [
        "OpeningStock", "DirtyCollection", "LaundryOutward", "LaundryInward", "LinenIssue",
        "LinenReturn", "DamageMark", "LostMark", "StockAdjustment", "WriteOff", "VendorRecovery"
    ];
}

public sealed class LinenPagedResponse<T>
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class LinenPagedQuery
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class LinenCategoryDto
{
    public Guid LinenItemCategoryId { get; set; }
    public Guid HotelId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class SaveLinenCategoryRequest
{
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class LinenItemDto
{
    public Guid LinenItemId { get; set; }
    public Guid HotelId { get; set; }
    public Guid LinenItemCategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string ItemCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = "Piece";
    public decimal? StandardIssueQty { get; set; }
    public decimal ReplacementCost { get; set; }
    public int? ExpectedLifeCycles { get; set; }
    public bool Reusable { get; set; } = true;
    public bool TrackSerialNumber { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class LinenItemQuery : LinenPagedQuery
{
    public Guid? CategoryId { get; set; }
}

public sealed class SaveLinenItemRequest
{
    public Guid LinenItemCategoryId { get; set; }
    public string ItemCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = "Piece";
    public decimal? StandardIssueQty { get; set; }
    public decimal ReplacementCost { get; set; }
    public int? ExpectedLifeCycles { get; set; }
    public bool Reusable { get; set; } = true;
    public bool TrackSerialNumber { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class LinenLocationDto
{
    public Guid LinenLocationId { get; set; }
    public Guid HotelId { get; set; }
    public string LocationCode { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public string LocationType { get; set; } = "MainStore";
    public Guid? RoomId { get; set; }
    public int? FloorId { get; set; }
    public Guid? VendorId { get; set; }
    public bool IsStockHolding { get; set; } = true;
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class LinenLocationQuery : LinenPagedQuery
{
    public string? LocationType { get; set; }
    public bool? StockHoldingOnly { get; set; }
}

public sealed class SaveLinenLocationRequest
{
    public string LocationCode { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public string LocationType { get; set; } = "MainStore";
    public Guid? RoomId { get; set; }
    public int? FloorId { get; set; }
    public Guid? VendorId { get; set; }
    public bool IsStockHolding { get; set; } = true;
    public string Status { get; set; } = "Active";
}

public sealed class LinenParLevelDto
{
    public Guid LinenParLevelId { get; set; }
    public Guid HotelId { get; set; }
    public Guid LinenLocationId { get; set; }
    public Guid LinenItemId { get; set; }
    public decimal MinimumStockQty { get; set; }
    public decimal? MaximumStockQty { get; set; }
    public decimal? ReorderQty { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class SaveLinenParLevelRequest
{
    public Guid LinenLocationId { get; set; }
    public Guid LinenItemId { get; set; }
    public decimal MinimumStockQty { get; set; }
    public decimal? MaximumStockQty { get; set; }
    public decimal? ReorderQty { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class LinenStockBalanceQuery : LinenPagedQuery
{
    public Guid? LinenItemId { get; set; }
    public Guid? LinenLocationId { get; set; }
    public Guid? CategoryId { get; set; }
    public string? ConditionStatus { get; set; }
    public bool LowStockOnly { get; set; }
}

public sealed class LinenStockBalanceDto
{
    public Guid LinenStockBalanceId { get; set; }
    public Guid HotelId { get; set; }
    public Guid LinenItemId { get; set; }
    public string ItemCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public Guid LinenLocationId { get; set; }
    public string LocationCode { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public string ConditionStatus { get; set; } = "Clean";
    public decimal QuantityOnHand { get; set; }
    public decimal? MinimumStockQty { get; set; }
    public bool IsLowStock { get; set; }
    public DateTime? LastMovementOnUtc { get; set; }
}

public sealed class LinenStockLedgerQuery : LinenPagedQuery
{
    public Guid? LinenItemId { get; set; }
    public Guid? LinenLocationId { get; set; }
    public string? TransactionType { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public sealed class LinenStockLedgerDto
{
    public Guid LinenStockTransactionLineId { get; set; }
    public Guid LinenStockTransactionHeaderId { get; set; }
    public Guid HotelId { get; set; }
    public string TransactionNumber { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;
    public string SourceDocumentType { get; set; } = string.Empty;
    public Guid SourceDocumentId { get; set; }
    public string SourceDocumentNumber { get; set; } = string.Empty;
    public Guid LinenItemId { get; set; }
    public string ItemCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string? FromLocationName { get; set; }
    public string? ToLocationName { get; set; }
    public string? FromConditionStatus { get; set; }
    public string? ToConditionStatus { get; set; }
    public decimal Quantity { get; set; }
    public Guid PostedBy { get; set; }
    public string? PostedByName { get; set; }
    public DateTime PostedOnUtc { get; set; }
}

public sealed class LinenDashboardQuery
{
    public Guid? LocationId { get; set; }
    public DateOnly? BusinessDate { get; set; }
}

public sealed class LinenDashboardResponse
{
    public Guid HotelId { get; set; }
    public DateOnly BusinessDate { get; set; }
    public LinenDashboardSummaryDto Summary { get; set; } = new();
    public IReadOnlyList<LinenStockBalanceDto> LowStockItems { get; set; } = Array.Empty<LinenStockBalanceDto>();
    public IReadOnlyList<LinenDocumentDto> PendingLaundry { get; set; } = Array.Empty<LinenDocumentDto>();
}

public sealed class LinenDashboardSummaryDto
{
    public decimal CleanStock { get; set; }
    public decimal DirtyStock { get; set; }
    public decimal InLaundryStock { get; set; }
    public decimal DamagedStock { get; set; }
    public decimal LostStock { get; set; }
    public int PendingOutwards { get; set; }
    public int PendingInwards { get; set; }
    public decimal ReplacementValue { get; set; }
    public decimal LaundryChargesMonthToDate { get; set; }
}

public sealed class LinenDocumentQuery : LinenPagedQuery
{
    public string? DocumentType { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public Guid? RoomId { get; set; }
    public Guid? LocationId { get; set; }
}

public sealed class LinenDocumentDto
{
    public Guid DocumentId { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public Guid HotelId { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public DateTime DocumentDateTimeUtc { get; set; }
    public DateOnly? BusinessDate { get; set; }
    public Guid? RoomId { get; set; }
    public int? FloorId { get; set; }
    public Guid? BookingId { get; set; }
    public string? RoomNumber { get; set; }
    public Guid? SourceLocationId { get; set; }
    public Guid? FromLocationId { get; set; }
    public Guid? ToLocationId { get; set; }
    public Guid? DirtyDestinationLocationId { get; set; }
    public Guid? CleanDestinationLocationId { get; set; }
    public Guid? DamagedDestinationLocationId { get; set; }
    public Guid? LostDestinationLocationId { get; set; }
    public Guid? LaundryProviderId { get; set; }
    public string? LaundryType { get; set; }
    public Guid? LaundryOutwardId { get; set; }
    public DateOnly? ExpectedReturnDate { get; set; }
    public string? ChallanNumber { get; set; }
    public decimal CleaningChargeAmount { get; set; }
    public string? VendorInvoiceNumber { get; set; }
    public Guid? HousekeepingTaskId { get; set; }
    public string? IssueToType { get; set; }
    public string? RecordType { get; set; }
    public string? ResponsibleParty { get; set; }
    public bool ApprovalRequired { get; set; }
    public Guid? ApprovedBy { get; set; }
    public DateTime? ApprovedOnUtc { get; set; }
    public Guid? GuestFolioId { get; set; }
    public Guid? GuestFolioChargeId { get; set; }
    public Guid? PostedTransactionId { get; set; }
    public string? Remarks { get; set; }
    public IReadOnlyList<LinenDocumentLineDto> Lines { get; set; } = Array.Empty<LinenDocumentLineDto>();
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class LinenDocumentLineDto
{
    public Guid LineId { get; set; }
    public Guid? SourceLineId { get; set; }
    public Guid LinenItemId { get; set; }
    public string ItemCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal? DirtyQuantity { get; set; }
    public decimal? SentQuantity { get; set; }
    public decimal ReceivedCleanQuantity { get; set; }
    public decimal DamagedQuantity { get; set; }
    public decimal LostQuantity { get; set; }
    public decimal RejectedQuantity { get; set; }
    public decimal ReplacementCost { get; set; }
    public decimal RecoveryAmount { get; set; }
    public string? ConditionStatus { get; set; }
    public string? Direction { get; set; }
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
}

public sealed class SaveLinenDocumentRequest
{
    public Guid? RoomId { get; set; }
    public int? FloorId { get; set; }
    public Guid? BookingId { get; set; }
    public Guid? SourceLocationId { get; set; }
    public Guid? FromLocationId { get; set; }
    public Guid? ToLocationId { get; set; }
    public Guid? DirtyDestinationLocationId { get; set; }
    public Guid? CleanDestinationLocationId { get; set; }
    public Guid? DamagedDestinationLocationId { get; set; }
    public Guid? LostDestinationLocationId { get; set; }
    public Guid? LaundryProviderId { get; set; }
    public string? LaundryType { get; set; }
    public Guid? LaundryOutwardId { get; set; }
    public DateTime? DocumentDateTimeUtc { get; set; }
    public DateOnly? BusinessDate { get; set; }
    public DateOnly? ExpectedReturnDate { get; set; }
    public string? ChallanNumber { get; set; }
    public decimal CleaningChargeAmount { get; set; }
    public string? VendorInvoiceNumber { get; set; }
    public Guid? HousekeepingTaskId { get; set; }
    public string? IssueToType { get; set; }
    public string? RecordType { get; set; }
    public string? ResponsibleParty { get; set; }
    public bool ApprovalRequired { get; set; }
    public Guid? GuestFolioId { get; set; }
    public string? Remarks { get; set; }
    public IReadOnlyList<SaveLinenDocumentLineRequest> Lines { get; set; } = Array.Empty<SaveLinenDocumentLineRequest>();
}

public sealed class SaveLinenDocumentLineRequest
{
    public Guid? SourceLineId { get; set; }
    public Guid LinenItemId { get; set; }
    public decimal Quantity { get; set; }
    public decimal? DirtyQuantity { get; set; }
    public decimal? SentQuantity { get; set; }
    public decimal ReceivedCleanQuantity { get; set; }
    public decimal DamagedQuantity { get; set; }
    public decimal LostQuantity { get; set; }
    public decimal RejectedQuantity { get; set; }
    public decimal ReplacementCost { get; set; }
    public decimal RecoveryAmount { get; set; }
    public string? ConditionStatus { get; set; }
    public string? Direction { get; set; }
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
}

public sealed class LinenDocumentActionRequest
{
    public DateOnly? BusinessDate { get; set; }
    public string? Remarks { get; set; }
}

public sealed class ApproveLinenDamageLossRequest
{
    public bool Approved { get; set; } = true;
    public string? Remarks { get; set; }
}

public sealed class CreateLinenGuestChargeRequest
{
    public Guid? FolioId { get; set; }
    public string? Description { get; set; }
}

public sealed class CreateLinenGuestChargeResponse
{
    public Guid DamageLossId { get; set; }
    public Guid? GuestFolioId { get; set; }
    public Guid? GuestFolioChargeId { get; set; }
    public bool Created { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class LinenReportQuery : LinenPagedQuery
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public Guid? LinenItemId { get; set; }
    public Guid? LinenLocationId { get; set; }
    public string? ReportType { get; set; }
}

public sealed class LinenReportRowDto
{
    public Guid HotelId { get; set; }
    public string ReportType { get; set; } = string.Empty;
    public string GroupKey { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Amount { get; set; }
    public int DocumentCount { get; set; }
}

public sealed class LinenTaskSummaryDto
{
    public Guid HousekeepingTaskId { get; set; }
    public IReadOnlyList<LinenDocumentDto> DirtyCollections { get; set; } = Array.Empty<LinenDocumentDto>();
    public IReadOnlyList<LinenDocumentDto> Issues { get; set; } = Array.Empty<LinenDocumentDto>();
}
