using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Application.Validators.Housekeeping;
using AtithiSuite.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AtithiSuite.Application.Services;

public interface ILinenLaundryService
{
    Task<LinenDashboardResponse> GetDashboardAsync(Guid hotelId, LinenDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<LinenPagedResponse<LinenCategoryDto>> ListCategoriesAsync(Guid hotelId, LinenPagedQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<LinenCategoryDto>> SaveCategoryAsync(Guid hotelId, Guid? categoryId, SaveLinenCategoryRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<LinenPagedResponse<LinenItemDto>> ListItemsAsync(Guid hotelId, LinenItemQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<LinenItemDto>> SaveItemAsync(Guid hotelId, Guid? itemId, SaveLinenItemRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<LinenPagedResponse<LinenLocationDto>> ListLocationsAsync(Guid hotelId, LinenLocationQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<LinenLocationDto>> SaveLocationAsync(Guid hotelId, Guid? locationId, SaveLinenLocationRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<LinenParLevelDto>> SaveParLevelAsync(Guid hotelId, Guid? parLevelId, SaveLinenParLevelRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<LinenPagedResponse<LinenStockBalanceDto>> ListStockBalancesAsync(Guid hotelId, LinenStockBalanceQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<LinenPagedResponse<LinenStockLedgerDto>> ListStockLedgerAsync(Guid hotelId, LinenStockLedgerQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<LinenDocumentDto>> SaveStockAdjustmentAsync(Guid hotelId, SaveLinenDocumentRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<LinenDocumentDto>> PostStockAdjustmentAsync(Guid hotelId, Guid adjustmentId, LinenDocumentActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<LinenPagedResponse<LinenDocumentDto>> ListDocumentsAsync(Guid hotelId, string documentType, LinenDocumentQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<LinenDocumentDto> GetDocumentAsync(Guid hotelId, string documentType, Guid documentId, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<LinenDocumentDto>> SaveDocumentAsync(Guid hotelId, string documentType, SaveLinenDocumentRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<LinenDocumentDto>> PostDocumentAsync(Guid hotelId, string documentType, Guid documentId, LinenDocumentActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<LinenDocumentDto>> CancelDocumentAsync(Guid hotelId, string documentType, Guid documentId, LinenDocumentActionRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<LinenDocumentDto>> ApproveDamageLossAsync(Guid hotelId, Guid damageLossId, ApproveLinenDamageLossRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<HousekeepingApiResponse<CreateLinenGuestChargeResponse>> CreateGuestChargeAsync(Guid hotelId, Guid damageLossId, CreateLinenGuestChargeRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<LinenPagedResponse<LinenReportRowDto>> GetReportAsync(Guid hotelId, string reportType, LinenReportQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<LinenTaskSummaryDto> GetTaskSummaryAsync(Guid hotelId, Guid taskId, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class LinenLaundryService : ILinenLaundryService
{
    private readonly ILinenLaundryRepository _repository;
    private readonly ILogger<LinenLaundryService> _logger;

    public LinenLaundryService(ILinenLaundryRepository repository, ILogger<LinenLaundryService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<LinenDashboardResponse> GetDashboardAsync(Guid hotelId, LinenDashboardQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ThrowIfInvalid("Linen dashboard query is invalid.", errors);

        var businessDate = query.BusinessDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        return Map(await _repository.GetDashboardAsync(new LinenDashboardCommand
        {
            HotelId = hotelId,
            LocationId = query.LocationId,
            BusinessDate = businessDate
        }, cancellationToken));
    }

    public async Task<LinenPagedResponse<LinenCategoryDto>> ListCategoriesAsync(Guid hotelId, LinenPagedQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ThrowIfInvalid("Linen category query is invalid.", errors);
        return MapPage(await _repository.ListCategoriesAsync(new LinenListCommand
        {
            HotelId = hotelId,
            Search = Normalize(query.Search),
            Status = Normalize(query.Status),
            PageNumber = Page(query.PageNumber),
            PageSize = PageSize(query.PageSize)
        }, cancellationToken), Map);
    }

    public async Task<HousekeepingApiResponse<LinenCategoryDto>> SaveCategoryAsync(Guid hotelId, Guid? categoryId, SaveLinenCategoryRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ValidateCategory(request, errors);
        LinenLaundryValidators.ThrowIfInvalid("Linen category request is invalid.", errors);

        var result = await _repository.SaveCategoryAsync(new SaveLinenCategoryCommand
        {
            LinenItemCategoryId = categoryId,
            HotelId = hotelId,
            CategoryCode = request.CategoryCode.Trim(),
            CategoryName = request.CategoryName.Trim(),
            Description = Normalize(request.Description),
            Status = Normalize(request.Status) ?? "Active",
            ActorUserId = actorId
        }, cancellationToken);

        return Success(Map(result), "Linen category saved.");
    }

    public async Task<LinenPagedResponse<LinenItemDto>> ListItemsAsync(Guid hotelId, LinenItemQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ThrowIfInvalid("Linen item query is invalid.", errors);
        return MapPage(await _repository.ListItemsAsync(new LinenItemListCommand
        {
            HotelId = hotelId,
            Search = Normalize(query.Search),
            Status = Normalize(query.Status),
            CategoryId = query.CategoryId,
            PageNumber = Page(query.PageNumber),
            PageSize = PageSize(query.PageSize)
        }, cancellationToken), Map);
    }

    public async Task<HousekeepingApiResponse<LinenItemDto>> SaveItemAsync(Guid hotelId, Guid? itemId, SaveLinenItemRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ValidateItem(request, errors);
        LinenLaundryValidators.ThrowIfInvalid("Linen item request is invalid.", errors);

        var result = await _repository.SaveItemAsync(new SaveLinenItemCommand
        {
            LinenItemId = itemId,
            HotelId = hotelId,
            LinenItemCategoryId = request.LinenItemCategoryId,
            ItemCode = request.ItemCode.Trim(),
            ItemName = request.ItemName.Trim(),
            UnitOfMeasure = request.UnitOfMeasure.Trim(),
            StandardIssueQty = request.StandardIssueQty,
            ReplacementCost = request.ReplacementCost,
            ExpectedLifeCycles = request.ExpectedLifeCycles,
            Reusable = request.Reusable,
            TrackSerialNumber = request.TrackSerialNumber,
            Status = Normalize(request.Status) ?? "Active",
            ActorUserId = actorId
        }, cancellationToken);

        return Success(Map(result), "Linen item saved.");
    }

    public async Task<LinenPagedResponse<LinenLocationDto>> ListLocationsAsync(Guid hotelId, LinenLocationQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ThrowIfInvalid("Linen location query is invalid.", errors);
        return MapPage(await _repository.ListLocationsAsync(new LinenLocationListCommand
        {
            HotelId = hotelId,
            Search = Normalize(query.Search),
            Status = Normalize(query.Status),
            LocationType = Normalize(query.LocationType),
            StockHoldingOnly = query.StockHoldingOnly,
            PageNumber = Page(query.PageNumber),
            PageSize = PageSize(query.PageSize)
        }, cancellationToken), Map);
    }

    public async Task<HousekeepingApiResponse<LinenLocationDto>> SaveLocationAsync(Guid hotelId, Guid? locationId, SaveLinenLocationRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ValidateLocation(request, errors);
        LinenLaundryValidators.ThrowIfInvalid("Linen location request is invalid.", errors);

        var result = await _repository.SaveLocationAsync(new SaveLinenLocationCommand
        {
            LinenLocationId = locationId,
            HotelId = hotelId,
            LocationCode = request.LocationCode.Trim(),
            LocationName = request.LocationName.Trim(),
            LocationType = request.LocationType.Trim(),
            RoomId = request.RoomId,
            FloorId = request.FloorId,
            VendorId = request.VendorId,
            IsStockHolding = request.IsStockHolding,
            Status = Normalize(request.Status) ?? "Active",
            ActorUserId = actorId
        }, cancellationToken);

        return Success(Map(result), "Linen location saved.");
    }

    public async Task<HousekeepingApiResponse<LinenParLevelDto>> SaveParLevelAsync(Guid hotelId, Guid? parLevelId, SaveLinenParLevelRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ValidateParLevel(request, errors);
        LinenLaundryValidators.ThrowIfInvalid("Linen par level request is invalid.", errors);

        var result = await _repository.SaveParLevelAsync(new SaveLinenParLevelCommand
        {
            LinenParLevelId = parLevelId,
            HotelId = hotelId,
            LinenLocationId = request.LinenLocationId,
            LinenItemId = request.LinenItemId,
            MinimumStockQty = request.MinimumStockQty,
            MaximumStockQty = request.MaximumStockQty,
            ReorderQty = request.ReorderQty,
            Status = Normalize(request.Status) ?? "Active",
            ActorUserId = actorId
        }, cancellationToken);

        return Success(Map(result), "Linen par level saved.");
    }

    public async Task<LinenPagedResponse<LinenStockBalanceDto>> ListStockBalancesAsync(Guid hotelId, LinenStockBalanceQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ThrowIfInvalid("Linen stock balance query is invalid.", errors);
        return MapPage(await _repository.ListStockBalancesAsync(new LinenStockBalanceListCommand
        {
            HotelId = hotelId,
            Search = Normalize(query.Search),
            Status = Normalize(query.Status),
            CategoryId = query.CategoryId,
            LinenItemId = query.LinenItemId,
            LinenLocationId = query.LinenLocationId,
            ConditionStatus = Normalize(query.ConditionStatus),
            LowStockOnly = query.LowStockOnly,
            PageNumber = Page(query.PageNumber),
            PageSize = PageSize(query.PageSize)
        }, cancellationToken), Map);
    }

    public async Task<LinenPagedResponse<LinenStockLedgerDto>> ListStockLedgerAsync(Guid hotelId, LinenStockLedgerQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ThrowIfInvalid("Linen stock ledger query is invalid.", errors);
        return MapPage(await _repository.ListStockLedgerAsync(new LinenStockLedgerListCommand
        {
            HotelId = hotelId,
            Search = Normalize(query.Search),
            Status = Normalize(query.Status),
            LinenItemId = query.LinenItemId,
            LinenLocationId = query.LinenLocationId,
            TransactionType = Normalize(query.TransactionType),
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            PageNumber = Page(query.PageNumber),
            PageSize = PageSize(query.PageSize)
        }, cancellationToken), Map);
    }

    public Task<HousekeepingApiResponse<LinenDocumentDto>> SaveStockAdjustmentAsync(Guid hotelId, SaveLinenDocumentRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        SaveDocumentCoreAsync(hotelId, "stock-adjustments", request, actorId, cancellationToken);

    public async Task<HousekeepingApiResponse<LinenDocumentDto>> PostStockAdjustmentAsync(Guid hotelId, Guid adjustmentId, LinenDocumentActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        if (adjustmentId == Guid.Empty) errors["adjustmentId"] = ["Linen stock adjustment is required."];
        LinenLaundryValidators.ThrowIfInvalid("Linen stock adjustment post request is invalid.", errors);

        var record = await _repository.PostStockAdjustmentAsync(hotelId, adjustmentId, actorId, request.BusinessDate ?? DateOnly.FromDateTime(DateTime.UtcNow), Normalize(request.Remarks), cancellationToken)
            ?? throw new HousekeepingNotFoundException("Linen stock adjustment was not found.");
        _logger.LogInformation("Linen stock adjustment {AdjustmentId} posted by {ActorUserId} with transaction {TransactionId}", adjustmentId, actorId, record.PostedTransactionId);
        return Success(Map(record), "Linen stock adjustment posted.");
    }

    public async Task<LinenPagedResponse<LinenDocumentDto>> ListDocumentsAsync(Guid hotelId, string documentType, LinenDocumentQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ValidateDocumentType(documentType, errors);
        LinenLaundryValidators.ThrowIfInvalid("Linen document query is invalid.", errors);
        return MapPage(await _repository.ListDocumentsAsync(documentType, new LinenDocumentListCommand
        {
            HotelId = hotelId,
            Search = Normalize(query.Search),
            Status = Normalize(query.Status),
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            RoomId = query.RoomId,
            LocationId = query.LocationId,
            PageNumber = Page(query.PageNumber),
            PageSize = PageSize(query.PageSize)
        }, cancellationToken), Map);
    }

    public async Task<LinenDocumentDto> GetDocumentAsync(Guid hotelId, string documentType, Guid documentId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        if (documentId == Guid.Empty)
        {
            errors["documentId"] = ["Document is required."];
        }
        LinenLaundryValidators.ValidateDocumentType(documentType, errors);
        LinenLaundryValidators.ThrowIfInvalid("Linen document request is invalid.", errors);
        return Map(await _repository.GetDocumentAsync(hotelId, documentType, documentId, cancellationToken)
            ?? throw new HousekeepingNotFoundException("Linen document was not found."));
    }

    public Task<HousekeepingApiResponse<LinenDocumentDto>> SaveDocumentAsync(Guid hotelId, string documentType, SaveLinenDocumentRequest request, Guid actorId, CancellationToken cancellationToken = default) =>
        SaveDocumentCoreAsync(hotelId, documentType, request, actorId, cancellationToken);

    public async Task<HousekeepingApiResponse<LinenDocumentDto>> PostDocumentAsync(Guid hotelId, string documentType, Guid documentId, LinenDocumentActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ValidateDocumentType(documentType, errors);
        if (documentId == Guid.Empty) errors["documentId"] = ["Document is required."];
        LinenLaundryValidators.ThrowIfInvalid("Linen document post request is invalid.", errors);

        var record = await _repository.PostDocumentAsync(hotelId, documentType, documentId, actorId, request.BusinessDate ?? DateOnly.FromDateTime(DateTime.UtcNow), Normalize(request.Remarks), cancellationToken)
            ?? throw new HousekeepingNotFoundException("Linen document was not found.");
        _logger.LogInformation("Linen document {DocumentType}/{DocumentId} posted by {ActorUserId}", documentType, documentId, actorId);
        return Success(Map(record), "Linen document posted.");
    }

    public async Task<HousekeepingApiResponse<LinenDocumentDto>> CancelDocumentAsync(Guid hotelId, string documentType, Guid documentId, LinenDocumentActionRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ValidateDocumentType(documentType, errors);
        if (documentId == Guid.Empty) errors["documentId"] = ["Document is required."];
        LinenLaundryValidators.ThrowIfInvalid("Linen document cancel request is invalid.", errors);

        var record = await _repository.CancelDocumentAsync(hotelId, documentType, documentId, actorId, Normalize(request.Remarks), cancellationToken)
            ?? throw new HousekeepingNotFoundException("Linen document was not found.");
        _logger.LogInformation("Linen document {DocumentType}/{DocumentId} cancelled by {ActorUserId}", documentType, documentId, actorId);
        return Success(Map(record), "Linen document cancelled.");
    }

    public async Task<HousekeepingApiResponse<LinenDocumentDto>> ApproveDamageLossAsync(Guid hotelId, Guid damageLossId, ApproveLinenDamageLossRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        if (damageLossId == Guid.Empty) errors["damageLossId"] = ["Damage/loss document is required."];
        LinenLaundryValidators.ThrowIfInvalid("Linen damage/loss approval request is invalid.", errors);

        var record = await _repository.ApproveDamageLossAsync(hotelId, damageLossId, actorId, request.Approved, Normalize(request.Remarks), cancellationToken)
            ?? throw new HousekeepingNotFoundException("Linen damage/loss document was not found.");
        _logger.LogInformation("Linen damage/loss {DamageLossId} approval set to {Approved} by {ActorUserId}", damageLossId, request.Approved, actorId);
        return Success(Map(record), request.Approved ? "Linen damage/loss approved." : "Linen damage/loss rejected.");
    }

    public async Task<HousekeepingApiResponse<CreateLinenGuestChargeResponse>> CreateGuestChargeAsync(Guid hotelId, Guid damageLossId, CreateLinenGuestChargeRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        if (damageLossId == Guid.Empty) errors["damageLossId"] = ["Damage/loss document is required."];
        LinenLaundryValidators.ThrowIfInvalid("Linen guest charge request is invalid.", errors);

        var record = await _repository.CreateGuestChargeAsync(hotelId, damageLossId, request.FolioId, actorId, Normalize(request.Description), cancellationToken)
            ?? throw new HousekeepingNotFoundException("Linen damage/loss document was not found.");
        _logger.LogInformation("Linen damage/loss {DamageLossId} guest charge result {Created} by {ActorUserId}", damageLossId, record.Created, actorId);
        return Success(new CreateLinenGuestChargeResponse
        {
            DamageLossId = record.DamageLossId,
            GuestFolioId = record.GuestFolioId,
            GuestFolioChargeId = record.GuestFolioChargeId,
            Created = record.Created,
            Message = record.Message
        }, record.Message);
    }

    public async Task<LinenPagedResponse<LinenReportRowDto>> GetReportAsync(Guid hotelId, string reportType, LinenReportQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        LinenLaundryValidators.ThrowIfInvalid("Linen report query is invalid.", errors);
        return MapPage(await _repository.GetReportAsync(reportType, new LinenReportCommand
        {
            HotelId = hotelId,
            Search = Normalize(query.Search),
            Status = Normalize(query.Status),
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            LinenItemId = query.LinenItemId,
            LinenLocationId = query.LinenLocationId,
            PageNumber = Page(query.PageNumber),
            PageSize = PageSize(query.PageSize)
        }, cancellationToken), Map);
    }

    public async Task<LinenTaskSummaryDto> GetTaskSummaryAsync(Guid hotelId, Guid taskId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = CommonErrors(hotelId, actorId);
        if (taskId == Guid.Empty) errors["taskId"] = ["Housekeeping task is required."];
        LinenLaundryValidators.ThrowIfInvalid("Linen task summary query is invalid.", errors);
        var record = await _repository.GetTaskSummaryAsync(hotelId, taskId, cancellationToken);
        return new LinenTaskSummaryDto
        {
            HousekeepingTaskId = record.HousekeepingTaskId,
            DirtyCollections = record.DirtyCollections.Select(Map).ToList(),
            Issues = record.Issues.Select(Map).ToList()
        };
    }

    private async Task<HousekeepingApiResponse<LinenDocumentDto>> SaveDocumentCoreAsync(Guid hotelId, string documentType, SaveLinenDocumentRequest request, Guid actorId, CancellationToken cancellationToken)
    {
        var errors = CommonErrors(hotelId, actorId);
        if (!documentType.Equals("stock-adjustments", StringComparison.OrdinalIgnoreCase))
        {
            LinenLaundryValidators.ValidateDocument(documentType, request, errors);
        }
        else if (request.Lines.Count == 0)
        {
            errors["lines"] = ["At least one adjustment line is required."];
        }
        LinenLaundryValidators.ThrowIfInvalid("Linen document request is invalid.", errors);

        var command = new SaveLinenDocumentCommand
        {
            HotelId = hotelId,
            ActorUserId = actorId,
            RoomId = request.RoomId,
            FloorId = request.FloorId,
            BookingId = request.BookingId,
            SourceLocationId = request.SourceLocationId,
            FromLocationId = request.FromLocationId,
            ToLocationId = request.ToLocationId,
            DirtyDestinationLocationId = request.DirtyDestinationLocationId,
            CleanDestinationLocationId = request.CleanDestinationLocationId,
            DamagedDestinationLocationId = request.DamagedDestinationLocationId,
            LostDestinationLocationId = request.LostDestinationLocationId,
            LaundryProviderId = request.LaundryProviderId,
            LaundryType = Normalize(request.LaundryType),
            LaundryOutwardId = request.LaundryOutwardId,
            DocumentDateTimeUtc = request.DocumentDateTimeUtc ?? DateTime.UtcNow,
            BusinessDate = request.BusinessDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            ExpectedReturnDate = request.ExpectedReturnDate,
            ChallanNumber = Normalize(request.ChallanNumber),
            CleaningChargeAmount = request.CleaningChargeAmount,
            VendorInvoiceNumber = Normalize(request.VendorInvoiceNumber),
            HousekeepingTaskId = request.HousekeepingTaskId,
            IssueToType = Normalize(request.IssueToType),
            RecordType = Normalize(request.RecordType),
            ResponsibleParty = Normalize(request.ResponsibleParty),
            ApprovalRequired = request.ApprovalRequired,
            GuestFolioId = request.GuestFolioId,
            Remarks = Normalize(request.Remarks),
            Lines = request.Lines.Select(line => new SaveLinenDocumentLineCommand
            {
                SourceLineId = line.SourceLineId,
                LinenItemId = line.LinenItemId,
                Quantity = line.Quantity,
                DirtyQuantity = line.DirtyQuantity,
                SentQuantity = line.SentQuantity,
                ReceivedCleanQuantity = line.ReceivedCleanQuantity,
                DamagedQuantity = line.DamagedQuantity,
                LostQuantity = line.LostQuantity,
                RejectedQuantity = line.RejectedQuantity,
                ReplacementCost = line.ReplacementCost,
                RecoveryAmount = line.RecoveryAmount,
                ConditionStatus = Normalize(line.ConditionStatus),
                Direction = Normalize(line.Direction),
                Reason = Normalize(line.Reason),
                Remarks = Normalize(line.Remarks)
            }).ToList()
        };

        var record = documentType.Equals("stock-adjustments", StringComparison.OrdinalIgnoreCase)
            ? await _repository.SaveStockAdjustmentAsync(command, cancellationToken)
            : await _repository.SaveDocumentAsync(documentType, command, cancellationToken);

        _logger.LogInformation("Linen document {DocumentType}/{DocumentId} saved for hotel {HotelId} by {ActorUserId}", documentType, record.DocumentId, hotelId, actorId);
        return Success(Map(record), "Linen document saved.");
    }

    private static Dictionary<string, string[]> CommonErrors(Guid hotelId, Guid actorId)
    {
        var errors = new Dictionary<string, string[]>();
        LinenLaundryValidators.ValidateHotel(hotelId, errors);
        LinenLaundryValidators.ValidateActor(actorId, errors);
        return errors;
    }

    private static int Page(int page) => page <= 0 ? 1 : page;
    private static int PageSize(int pageSize) => pageSize <= 0 ? 50 : Math.Min(pageSize, 200);
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static HousekeepingApiResponse<T> Success<T>(T data, string message) => new()
    {
        Success = true,
        Message = message,
        Data = data
    };

    private static LinenPagedResponse<TDto> MapPage<TRecord, TDto>(LinenPagedRecord<TRecord> page, Func<TRecord, TDto> map) => new()
    {
        HotelId = page.HotelId,
        Items = page.Items.Select(map).ToList(),
        TotalCount = page.TotalCount,
        PageNumber = page.PageNumber,
        PageSize = page.PageSize
    };

    private static string Encode(byte[]? rowVersion) => rowVersion is { Length: > 0 } ? Convert.ToBase64String(rowVersion) : string.Empty;

    private static LinenCategoryDto Map(LinenCategoryRecord record) => new()
    {
        LinenItemCategoryId = record.LinenItemCategoryId,
        HotelId = record.HotelId,
        CategoryCode = record.CategoryCode,
        CategoryName = record.CategoryName,
        Description = record.Description,
        Status = record.Status,
        CreatedOnUtc = record.CreatedOnUtc,
        ModifiedOnUtc = record.ModifiedOnUtc,
        RowVersion = Encode(record.RowVersion)
    };

    private static LinenItemDto Map(LinenItemRecord record) => new()
    {
        LinenItemId = record.LinenItemId,
        HotelId = record.HotelId,
        LinenItemCategoryId = record.LinenItemCategoryId,
        CategoryName = record.CategoryName,
        ItemCode = record.ItemCode,
        ItemName = record.ItemName,
        UnitOfMeasure = record.UnitOfMeasure,
        StandardIssueQty = record.StandardIssueQty,
        ReplacementCost = record.ReplacementCost,
        ExpectedLifeCycles = record.ExpectedLifeCycles,
        Reusable = record.Reusable,
        TrackSerialNumber = record.TrackSerialNumber,
        Status = record.Status,
        CreatedOnUtc = record.CreatedOnUtc,
        ModifiedOnUtc = record.ModifiedOnUtc,
        RowVersion = Encode(record.RowVersion)
    };

    private static LinenLocationDto Map(LinenLocationRecord record) => new()
    {
        LinenLocationId = record.LinenLocationId,
        HotelId = record.HotelId,
        LocationCode = record.LocationCode,
        LocationName = record.LocationName,
        LocationType = record.LocationType,
        RoomId = record.RoomId,
        FloorId = record.FloorId,
        VendorId = record.VendorId,
        IsStockHolding = record.IsStockHolding,
        Status = record.Status,
        CreatedOnUtc = record.CreatedOnUtc,
        ModifiedOnUtc = record.ModifiedOnUtc,
        RowVersion = Encode(record.RowVersion)
    };

    private static LinenParLevelDto Map(LinenParLevelRecord record) => new()
    {
        LinenParLevelId = record.LinenParLevelId,
        HotelId = record.HotelId,
        LinenLocationId = record.LinenLocationId,
        LinenItemId = record.LinenItemId,
        MinimumStockQty = record.MinimumStockQty,
        MaximumStockQty = record.MaximumStockQty,
        ReorderQty = record.ReorderQty,
        Status = record.Status
    };

    private static LinenStockBalanceDto Map(LinenStockBalanceRecord record) => new()
    {
        LinenStockBalanceId = record.LinenStockBalanceId,
        HotelId = record.HotelId,
        LinenItemId = record.LinenItemId,
        ItemCode = record.ItemCode,
        ItemName = record.ItemName,
        LinenLocationId = record.LinenLocationId,
        LocationCode = record.LocationCode,
        LocationName = record.LocationName,
        ConditionStatus = record.ConditionStatus,
        QuantityOnHand = record.QuantityOnHand,
        MinimumStockQty = record.MinimumStockQty,
        IsLowStock = record.IsLowStock,
        LastMovementOnUtc = record.LastMovementOnUtc
    };

    private static LinenStockLedgerDto Map(LinenStockLedgerRecord record) => new()
    {
        LinenStockTransactionLineId = record.LinenStockTransactionLineId,
        LinenStockTransactionHeaderId = record.LinenStockTransactionHeaderId,
        HotelId = record.HotelId,
        TransactionNumber = record.TransactionNumber,
        TransactionType = record.TransactionType,
        SourceDocumentType = record.SourceDocumentType,
        SourceDocumentId = record.SourceDocumentId,
        SourceDocumentNumber = record.SourceDocumentNumber,
        LinenItemId = record.LinenItemId,
        ItemCode = record.ItemCode,
        ItemName = record.ItemName,
        FromLocationName = record.FromLocationName,
        ToLocationName = record.ToLocationName,
        FromConditionStatus = record.FromConditionStatus,
        ToConditionStatus = record.ToConditionStatus,
        Quantity = record.Quantity,
        PostedBy = record.PostedBy,
        PostedByName = record.PostedByName,
        PostedOnUtc = record.PostedOnUtc
    };

    private static LinenDashboardResponse Map(LinenDashboardRecord record) => new()
    {
        HotelId = record.HotelId,
        BusinessDate = record.BusinessDate,
        Summary = new LinenDashboardSummaryDto
        {
            CleanStock = record.Summary.CleanStock,
            DirtyStock = record.Summary.DirtyStock,
            InLaundryStock = record.Summary.InLaundryStock,
            DamagedStock = record.Summary.DamagedStock,
            LostStock = record.Summary.LostStock,
            PendingOutwards = record.Summary.PendingOutwards,
            PendingInwards = record.Summary.PendingInwards,
            ReplacementValue = record.Summary.ReplacementValue,
            LaundryChargesMonthToDate = record.Summary.LaundryChargesMonthToDate
        },
        LowStockItems = record.LowStockItems.Select(Map).ToList(),
        PendingLaundry = record.PendingLaundry.Select(Map).ToList()
    };

    private static LinenDocumentDto Map(LinenDocumentRecord record) => new()
    {
        DocumentId = record.DocumentId,
        DocumentType = record.DocumentType,
        HotelId = record.HotelId,
        DocumentNumber = record.DocumentNumber,
        Status = record.Status,
        DocumentDateTimeUtc = record.DocumentDateTimeUtc,
        BusinessDate = record.BusinessDate,
        RoomId = record.RoomId,
        FloorId = record.FloorId,
        BookingId = record.BookingId,
        RoomNumber = record.RoomNumber,
        SourceLocationId = record.SourceLocationId,
        FromLocationId = record.FromLocationId,
        ToLocationId = record.ToLocationId,
        DirtyDestinationLocationId = record.DirtyDestinationLocationId,
        CleanDestinationLocationId = record.CleanDestinationLocationId,
        DamagedDestinationLocationId = record.DamagedDestinationLocationId,
        LostDestinationLocationId = record.LostDestinationLocationId,
        LaundryProviderId = record.LaundryProviderId,
        LaundryType = record.LaundryType,
        LaundryOutwardId = record.LaundryOutwardId,
        ExpectedReturnDate = record.ExpectedReturnDate,
        ChallanNumber = record.ChallanNumber,
        CleaningChargeAmount = record.CleaningChargeAmount,
        VendorInvoiceNumber = record.VendorInvoiceNumber,
        HousekeepingTaskId = record.HousekeepingTaskId,
        IssueToType = record.IssueToType,
        RecordType = record.RecordType,
        ResponsibleParty = record.ResponsibleParty,
        ApprovalRequired = record.ApprovalRequired,
        ApprovedBy = record.ApprovedBy,
        ApprovedOnUtc = record.ApprovedOnUtc,
        GuestFolioId = record.GuestFolioId,
        GuestFolioChargeId = record.GuestFolioChargeId,
        PostedTransactionId = record.PostedTransactionId,
        Remarks = record.Remarks,
        Lines = record.Lines.Select(Map).ToList(),
        RowVersion = Encode(record.RowVersion)
    };

    private static LinenDocumentLineDto Map(LinenDocumentLineRecord record) => new()
    {
        LineId = record.LineId,
        SourceLineId = record.SourceLineId,
        LinenItemId = record.LinenItemId,
        ItemCode = record.ItemCode,
        ItemName = record.ItemName,
        Quantity = record.Quantity,
        DirtyQuantity = record.DirtyQuantity,
        SentQuantity = record.SentQuantity,
        ReceivedCleanQuantity = record.ReceivedCleanQuantity,
        DamagedQuantity = record.DamagedQuantity,
        LostQuantity = record.LostQuantity,
        RejectedQuantity = record.RejectedQuantity,
        ReplacementCost = record.ReplacementCost,
        RecoveryAmount = record.RecoveryAmount,
        ConditionStatus = record.ConditionStatus,
        Direction = record.Direction,
        Reason = record.Reason,
        Remarks = record.Remarks
    };

    private static LinenReportRowDto Map(LinenReportRowRecord record) => new()
    {
        HotelId = record.HotelId,
        ReportType = record.ReportType,
        GroupKey = record.GroupKey,
        GroupName = record.GroupName,
        Quantity = record.Quantity,
        Amount = record.Amount,
        DocumentCount = record.DocumentCount
    };
}
