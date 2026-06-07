namespace AtithiSuite.Core.Interfaces;

public interface ILinenLaundryRepository
{
    Task<LinenDashboardRecord> GetDashboardAsync(LinenDashboardCommand command, CancellationToken cancellationToken = default);
    Task<LinenPagedRecord<LinenCategoryRecord>> ListCategoriesAsync(LinenListCommand command, CancellationToken cancellationToken = default);
    Task<LinenCategoryRecord> SaveCategoryAsync(SaveLinenCategoryCommand command, CancellationToken cancellationToken = default);
    Task<LinenPagedRecord<LinenItemRecord>> ListItemsAsync(LinenItemListCommand command, CancellationToken cancellationToken = default);
    Task<LinenItemRecord> SaveItemAsync(SaveLinenItemCommand command, CancellationToken cancellationToken = default);
    Task<LinenPagedRecord<LinenLocationRecord>> ListLocationsAsync(LinenLocationListCommand command, CancellationToken cancellationToken = default);
    Task<LinenLocationRecord> SaveLocationAsync(SaveLinenLocationCommand command, CancellationToken cancellationToken = default);
    Task<LinenParLevelRecord> SaveParLevelAsync(SaveLinenParLevelCommand command, CancellationToken cancellationToken = default);
    Task<LinenPagedRecord<LinenStockBalanceRecord>> ListStockBalancesAsync(LinenStockBalanceListCommand command, CancellationToken cancellationToken = default);
    Task<LinenPagedRecord<LinenStockLedgerRecord>> ListStockLedgerAsync(LinenStockLedgerListCommand command, CancellationToken cancellationToken = default);
    Task<LinenDocumentRecord> SaveStockAdjustmentAsync(SaveLinenDocumentCommand command, CancellationToken cancellationToken = default);
    Task<LinenDocumentRecord?> PostStockAdjustmentAsync(Guid hotelId, Guid adjustmentId, Guid actorId, DateOnly businessDate, string? remarks, CancellationToken cancellationToken = default);
    Task<LinenPagedRecord<LinenDocumentRecord>> ListDocumentsAsync(string documentType, LinenDocumentListCommand command, CancellationToken cancellationToken = default);
    Task<LinenDocumentRecord?> GetDocumentAsync(Guid hotelId, string documentType, Guid documentId, CancellationToken cancellationToken = default);
    Task<LinenDocumentRecord> SaveDocumentAsync(string documentType, SaveLinenDocumentCommand command, CancellationToken cancellationToken = default);
    Task<LinenDocumentRecord?> PostDocumentAsync(Guid hotelId, string documentType, Guid documentId, Guid actorId, DateOnly businessDate, string? remarks, CancellationToken cancellationToken = default);
    Task<LinenDocumentRecord?> CancelDocumentAsync(Guid hotelId, string documentType, Guid documentId, Guid actorId, string? remarks, CancellationToken cancellationToken = default);
    Task<LinenDocumentRecord?> ApproveDamageLossAsync(Guid hotelId, Guid damageLossId, Guid actorId, bool approved, string? remarks, CancellationToken cancellationToken = default);
    Task<CreateLinenGuestChargeRecord?> CreateGuestChargeAsync(Guid hotelId, Guid damageLossId, Guid? folioId, Guid actorId, string? description, CancellationToken cancellationToken = default);
    Task<LinenPagedRecord<LinenReportRowRecord>> GetReportAsync(string reportType, LinenReportCommand command, CancellationToken cancellationToken = default);
    Task<LinenTaskSummaryRecord> GetTaskSummaryAsync(Guid hotelId, Guid taskId, CancellationToken cancellationToken = default);
}

public sealed class LinenPagedRecord<T>
{
    public Guid HotelId { get; set; }
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class LinenListCommand
{
    public Guid HotelId { get; set; }
    public string? Search { get; set; }
    public string? Status { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class LinenItemListCommand : LinenListCommand
{
    public Guid? CategoryId { get; set; }
}

public sealed class LinenLocationListCommand : LinenListCommand
{
    public string? LocationType { get; set; }
    public bool? StockHoldingOnly { get; set; }
}

public sealed class LinenStockBalanceListCommand : LinenListCommand
{
    public Guid? LinenItemId { get; set; }
    public Guid? LinenLocationId { get; set; }
    public Guid? CategoryId { get; set; }
    public string? ConditionStatus { get; set; }
    public bool LowStockOnly { get; set; }
}

public sealed class LinenStockLedgerListCommand : LinenListCommand
{
    public Guid? LinenItemId { get; set; }
    public Guid? LinenLocationId { get; set; }
    public string? TransactionType { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public sealed class LinenDocumentListCommand : LinenListCommand
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public Guid? RoomId { get; set; }
    public Guid? LocationId { get; set; }
}

public sealed class LinenDashboardCommand
{
    public Guid HotelId { get; set; }
    public Guid? LocationId { get; set; }
    public DateOnly BusinessDate { get; set; }
}

public sealed class SaveLinenCategoryCommand
{
    public Guid? LinenItemCategoryId { get; set; }
    public Guid HotelId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Active";
    public Guid ActorUserId { get; set; }
}

public sealed class SaveLinenItemCommand
{
    public Guid? LinenItemId { get; set; }
    public Guid HotelId { get; set; }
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
    public Guid ActorUserId { get; set; }
}

public sealed class SaveLinenLocationCommand
{
    public Guid? LinenLocationId { get; set; }
    public Guid HotelId { get; set; }
    public string LocationCode { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public string LocationType { get; set; } = "MainStore";
    public Guid? RoomId { get; set; }
    public int? FloorId { get; set; }
    public Guid? VendorId { get; set; }
    public bool IsStockHolding { get; set; } = true;
    public string Status { get; set; } = "Active";
    public Guid ActorUserId { get; set; }
}

public sealed class SaveLinenParLevelCommand
{
    public Guid? LinenParLevelId { get; set; }
    public Guid HotelId { get; set; }
    public Guid LinenLocationId { get; set; }
    public Guid LinenItemId { get; set; }
    public decimal MinimumStockQty { get; set; }
    public decimal? MaximumStockQty { get; set; }
    public decimal? ReorderQty { get; set; }
    public string Status { get; set; } = "Active";
    public Guid ActorUserId { get; set; }
}

public sealed class SaveLinenDocumentCommand
{
    public Guid? DocumentId { get; set; }
    public Guid HotelId { get; set; }
    public Guid ActorUserId { get; set; }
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
    public DateTime DocumentDateTimeUtc { get; set; }
    public DateOnly BusinessDate { get; set; }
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
    public IReadOnlyList<SaveLinenDocumentLineCommand> Lines { get; set; } = Array.Empty<SaveLinenDocumentLineCommand>();
}

public sealed class SaveLinenDocumentLineCommand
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

public sealed class LinenReportCommand : LinenListCommand
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public Guid? LinenItemId { get; set; }
    public Guid? LinenLocationId { get; set; }
}

public sealed class LinenCategoryRecord : LinenCategoryBaseRecord { }

public class LinenCategoryBaseRecord
{
    public Guid LinenItemCategoryId { get; set; }
    public Guid HotelId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedOnUtc { get; set; }
    public DateTime? ModifiedOnUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class LinenItemRecord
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
    public byte[] RowVersion { get; set; } = [];
}

public sealed class LinenLocationRecord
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
    public byte[] RowVersion { get; set; } = [];
}

public sealed class LinenParLevelRecord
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

public sealed class LinenStockBalanceRecord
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

public sealed class LinenStockLedgerRecord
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

public sealed class LinenDashboardRecord
{
    public Guid HotelId { get; set; }
    public DateOnly BusinessDate { get; set; }
    public LinenDashboardSummaryRecord Summary { get; set; } = new();
    public IReadOnlyList<LinenStockBalanceRecord> LowStockItems { get; set; } = Array.Empty<LinenStockBalanceRecord>();
    public IReadOnlyList<LinenDocumentRecord> PendingLaundry { get; set; } = Array.Empty<LinenDocumentRecord>();
}

public sealed class LinenDashboardSummaryRecord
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

public sealed class LinenDocumentRecord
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
    public IReadOnlyList<LinenDocumentLineRecord> Lines { get; set; } = Array.Empty<LinenDocumentLineRecord>();
    public byte[] RowVersion { get; set; } = [];
}

public sealed class LinenDocumentLineRecord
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

public sealed class CreateLinenGuestChargeRecord
{
    public Guid DamageLossId { get; set; }
    public Guid? GuestFolioId { get; set; }
    public Guid? GuestFolioChargeId { get; set; }
    public bool Created { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class LinenReportRowRecord
{
    public Guid HotelId { get; set; }
    public string ReportType { get; set; } = string.Empty;
    public string GroupKey { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Amount { get; set; }
    public int DocumentCount { get; set; }
}

public sealed class LinenTaskSummaryRecord
{
    public Guid HousekeepingTaskId { get; set; }
    public IReadOnlyList<LinenDocumentRecord> DirtyCollections { get; set; } = Array.Empty<LinenDocumentRecord>();
    public IReadOnlyList<LinenDocumentRecord> Issues { get; set; } = Array.Empty<LinenDocumentRecord>();
}

public sealed class LinenLaundryRepositoryException : Exception
{
    public LinenLaundryRepositoryException(string message, bool isConflict = false, Exception? innerException = null)
        : base(message, innerException) => IsConflict = isConflict;

    public bool IsConflict { get; }
}
