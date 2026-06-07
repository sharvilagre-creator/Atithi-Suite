using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.Booking;
using AtithiSuite.Application.DTOs.Housekeeping;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/hotels/{hotelId:guid}/housekeeping/linen")]
[Authorize]
[RequireHotelAccess]
public sealed class LinenLaundryController : ControllerBase
{
    private readonly ILinenLaundryService _service;

    public LinenLaundryController(ILinenLaundryService service) => _service = service;

    [HttpGet("dashboard")]
    [RequirePermission(LinenPermissions.DashboardView)]
    public async Task<IActionResult> GetDashboard(Guid hotelId, [FromQuery] LinenDashboardQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetDashboardAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpGet("categories")]
    [RequirePermission(LinenPermissions.ItemView)]
    public async Task<IActionResult> GetCategories(Guid hotelId, [FromQuery] LinenPagedQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.ListCategoriesAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpPost("categories")]
    [RequirePermission(LinenPermissions.ItemManage)]
    public async Task<IActionResult> CreateCategory(Guid hotelId, [FromBody] SaveLinenCategoryRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveCategoryAsync(hotelId, null, request, CurrentUserId(), cancellationToken));

    [HttpPut("categories/{categoryId:guid}")]
    [RequirePermission(LinenPermissions.ItemManage)]
    public async Task<IActionResult> UpdateCategory(Guid hotelId, Guid categoryId, [FromBody] SaveLinenCategoryRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveCategoryAsync(hotelId, categoryId, request, CurrentUserId(), cancellationToken));

    [HttpGet("items")]
    [RequirePermission(LinenPermissions.ItemView)]
    public async Task<IActionResult> GetItems(Guid hotelId, [FromQuery] LinenItemQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.ListItemsAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpPost("items")]
    [RequirePermission(LinenPermissions.ItemManage)]
    public async Task<IActionResult> CreateItem(Guid hotelId, [FromBody] SaveLinenItemRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveItemAsync(hotelId, null, request, CurrentUserId(), cancellationToken));

    [HttpPut("items/{itemId:guid}")]
    [RequirePermission(LinenPermissions.ItemManage)]
    public async Task<IActionResult> UpdateItem(Guid hotelId, Guid itemId, [FromBody] SaveLinenItemRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveItemAsync(hotelId, itemId, request, CurrentUserId(), cancellationToken));

    [HttpGet("locations")]
    [RequirePermission(LinenPermissions.LocationView)]
    public async Task<IActionResult> GetLocations(Guid hotelId, [FromQuery] LinenLocationQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.ListLocationsAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpPost("locations")]
    [RequirePermission(LinenPermissions.LocationManage)]
    public async Task<IActionResult> CreateLocation(Guid hotelId, [FromBody] SaveLinenLocationRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveLocationAsync(hotelId, null, request, CurrentUserId(), cancellationToken));

    [HttpPut("locations/{locationId:guid}")]
    [RequirePermission(LinenPermissions.LocationManage)]
    public async Task<IActionResult> UpdateLocation(Guid hotelId, Guid locationId, [FromBody] SaveLinenLocationRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveLocationAsync(hotelId, locationId, request, CurrentUserId(), cancellationToken));

    [HttpPost("par-levels")]
    [RequirePermission(LinenPermissions.StockAdjust)]
    public async Task<IActionResult> SaveParLevel(Guid hotelId, [FromBody] SaveLinenParLevelRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveParLevelAsync(hotelId, null, request, CurrentUserId(), cancellationToken));

    [HttpPut("par-levels/{parLevelId:guid}")]
    [RequirePermission(LinenPermissions.StockAdjust)]
    public async Task<IActionResult> UpdateParLevel(Guid hotelId, Guid parLevelId, [FromBody] SaveLinenParLevelRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveParLevelAsync(hotelId, parLevelId, request, CurrentUserId(), cancellationToken));

    [HttpGet("stock-balances")]
    [RequirePermission(LinenPermissions.StockView)]
    public async Task<IActionResult> GetStockBalances(Guid hotelId, [FromQuery] LinenStockBalanceQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.ListStockBalancesAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpGet("stock-ledger")]
    [RequirePermission(LinenPermissions.StockView)]
    public async Task<IActionResult> GetStockLedger(Guid hotelId, [FromQuery] LinenStockLedgerQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.ListStockLedgerAsync(hotelId, query, CurrentUserId(), cancellationToken));

    [HttpPost("stock-adjustments")]
    [RequirePermission(LinenPermissions.StockAdjust)]
    public async Task<IActionResult> CreateStockAdjustment(Guid hotelId, [FromBody] SaveLinenDocumentRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveStockAdjustmentAsync(hotelId, request, CurrentUserId(), cancellationToken));

    [HttpPost("stock-adjustments/{adjustmentId:guid}/post")]
    [RequirePermission(LinenPermissions.StockAdjust)]
    public async Task<IActionResult> PostStockAdjustment(Guid hotelId, Guid adjustmentId, [FromBody] LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.PostStockAdjustmentAsync(hotelId, adjustmentId, request, CurrentUserId(), cancellationToken));

    [HttpGet("dirty-collections")]
    [RequirePermission(LinenPermissions.DirtyCollectionView)]
    public async Task<IActionResult> GetDirtyCollections(Guid hotelId, [FromQuery] LinenDocumentQuery query, CancellationToken cancellationToken) =>
        await ListDocuments(hotelId, "dirty-collections", query, cancellationToken);

    [HttpPost("dirty-collections")]
    [RequirePermission(LinenPermissions.DirtyCollectionCreate)]
    public async Task<IActionResult> CreateDirtyCollection(Guid hotelId, [FromBody] SaveLinenDocumentRequest request, CancellationToken cancellationToken) =>
        await SaveDocument(hotelId, "dirty-collections", request, cancellationToken);

    [HttpGet("dirty-collections/{documentId:guid}")]
    [RequirePermission(LinenPermissions.DirtyCollectionView)]
    public async Task<IActionResult> GetDirtyCollection(Guid hotelId, Guid documentId, CancellationToken cancellationToken) =>
        await GetDocument(hotelId, "dirty-collections", documentId, cancellationToken);

    [HttpPost("dirty-collections/{documentId:guid}/post")]
    [RequirePermission(LinenPermissions.DirtyCollectionPost)]
    public async Task<IActionResult> PostDirtyCollection(Guid hotelId, Guid documentId, [FromBody] LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await PostDocument(hotelId, "dirty-collections", documentId, request, cancellationToken);

    [HttpPost("dirty-collections/{documentId:guid}/cancel")]
    [RequirePermission(LinenPermissions.DirtyCollectionCreate)]
    public async Task<IActionResult> CancelDirtyCollection(Guid hotelId, Guid documentId, [FromBody] LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await CancelDocument(hotelId, "dirty-collections", documentId, request, cancellationToken);

    [HttpGet("laundry-outwards")]
    [RequirePermission(LinenPermissions.LaundryOutwardView)]
    public async Task<IActionResult> GetLaundryOutwards(Guid hotelId, [FromQuery] LinenDocumentQuery query, CancellationToken cancellationToken) =>
        await ListDocuments(hotelId, "laundry-outwards", query, cancellationToken);

    [HttpPost("laundry-outwards")]
    [RequirePermission(LinenPermissions.LaundryOutwardCreate)]
    public async Task<IActionResult> CreateLaundryOutward(Guid hotelId, [FromBody] SaveLinenDocumentRequest request, CancellationToken cancellationToken) =>
        await SaveDocument(hotelId, "laundry-outwards", request, cancellationToken);

    [HttpGet("laundry-outwards/{documentId:guid}")]
    [RequirePermission(LinenPermissions.LaundryOutwardView)]
    public async Task<IActionResult> GetLaundryOutward(Guid hotelId, Guid documentId, CancellationToken cancellationToken) =>
        await GetDocument(hotelId, "laundry-outwards", documentId, cancellationToken);

    [HttpPost("laundry-outwards/{documentId:guid}/post")]
    [RequirePermission(LinenPermissions.LaundryOutwardPost)]
    public async Task<IActionResult> PostLaundryOutward(Guid hotelId, Guid documentId, [FromBody] LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await PostDocument(hotelId, "laundry-outwards", documentId, request, cancellationToken);

    [HttpPost("laundry-outwards/{documentId:guid}/cancel")]
    [RequirePermission(LinenPermissions.LaundryOutwardCreate)]
    public async Task<IActionResult> CancelLaundryOutward(Guid hotelId, Guid documentId, [FromBody] LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await CancelDocument(hotelId, "laundry-outwards", documentId, request, cancellationToken);

    [HttpGet("laundry-inwards")]
    [RequirePermission(LinenPermissions.LaundryInwardView)]
    public async Task<IActionResult> GetLaundryInwards(Guid hotelId, [FromQuery] LinenDocumentQuery query, CancellationToken cancellationToken) =>
        await ListDocuments(hotelId, "laundry-inwards", query, cancellationToken);

    [HttpPost("laundry-inwards")]
    [RequirePermission(LinenPermissions.LaundryInwardCreate)]
    public async Task<IActionResult> CreateLaundryInward(Guid hotelId, [FromBody] SaveLinenDocumentRequest request, CancellationToken cancellationToken) =>
        await SaveDocument(hotelId, "laundry-inwards", request, cancellationToken);

    [HttpGet("laundry-inwards/{documentId:guid}")]
    [RequirePermission(LinenPermissions.LaundryInwardView)]
    public async Task<IActionResult> GetLaundryInward(Guid hotelId, Guid documentId, CancellationToken cancellationToken) =>
        await GetDocument(hotelId, "laundry-inwards", documentId, cancellationToken);

    [HttpPost("laundry-inwards/{documentId:guid}/post")]
    [RequirePermission(LinenPermissions.LaundryInwardPost)]
    public async Task<IActionResult> PostLaundryInward(Guid hotelId, Guid documentId, [FromBody] LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await PostDocument(hotelId, "laundry-inwards", documentId, request, cancellationToken);

    [HttpPost("laundry-inwards/{documentId:guid}/cancel")]
    [RequirePermission(LinenPermissions.LaundryInwardCreate)]
    public async Task<IActionResult> CancelLaundryInward(Guid hotelId, Guid documentId, [FromBody] LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await CancelDocument(hotelId, "laundry-inwards", documentId, request, cancellationToken);

    [HttpGet("issues")]
    [RequirePermission(LinenPermissions.IssueView)]
    public async Task<IActionResult> GetIssues(Guid hotelId, [FromQuery] LinenDocumentQuery query, CancellationToken cancellationToken) =>
        await ListDocuments(hotelId, "issues", query, cancellationToken);

    [HttpPost("issues")]
    [RequirePermission(LinenPermissions.IssueCreate)]
    public async Task<IActionResult> CreateIssue(Guid hotelId, [FromBody] SaveLinenDocumentRequest request, CancellationToken cancellationToken) =>
        await SaveDocument(hotelId, "issues", request, cancellationToken);

    [HttpGet("issues/{documentId:guid}")]
    [RequirePermission(LinenPermissions.IssueView)]
    public async Task<IActionResult> GetIssue(Guid hotelId, Guid documentId, CancellationToken cancellationToken) =>
        await GetDocument(hotelId, "issues", documentId, cancellationToken);

    [HttpPost("issues/{documentId:guid}/post")]
    [RequirePermission(LinenPermissions.IssuePost)]
    public async Task<IActionResult> PostIssue(Guid hotelId, Guid documentId, [FromBody] LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await PostDocument(hotelId, "issues", documentId, request, cancellationToken);

    [HttpPost("issues/{documentId:guid}/cancel")]
    [RequirePermission(LinenPermissions.IssueCreate)]
    public async Task<IActionResult> CancelIssue(Guid hotelId, Guid documentId, [FromBody] LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await CancelDocument(hotelId, "issues", documentId, request, cancellationToken);

    [HttpGet("damage-loss")]
    [RequirePermission(LinenPermissions.DamageLossView)]
    public async Task<IActionResult> GetDamageLosses(Guid hotelId, [FromQuery] LinenDocumentQuery query, CancellationToken cancellationToken) =>
        await ListDocuments(hotelId, "damage-loss", query, cancellationToken);

    [HttpPost("damage-loss")]
    [RequirePermission(LinenPermissions.DamageLossCreate)]
    public async Task<IActionResult> CreateDamageLoss(Guid hotelId, [FromBody] SaveLinenDocumentRequest request, CancellationToken cancellationToken) =>
        await SaveDocument(hotelId, "damage-loss", request, cancellationToken);

    [HttpGet("damage-loss/{documentId:guid}")]
    [RequirePermission(LinenPermissions.DamageLossView)]
    public async Task<IActionResult> GetDamageLoss(Guid hotelId, Guid documentId, CancellationToken cancellationToken) =>
        await GetDocument(hotelId, "damage-loss", documentId, cancellationToken);

    [HttpPost("damage-loss/{documentId:guid}/approve")]
    [RequirePermission(LinenPermissions.DamageLossApprove)]
    public async Task<IActionResult> ApproveDamageLoss(Guid hotelId, Guid documentId, [FromBody] ApproveLinenDamageLossRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.ApproveDamageLossAsync(hotelId, documentId, request, CurrentUserId(), cancellationToken));

    [HttpPost("damage-loss/{documentId:guid}/post")]
    [RequirePermission(LinenPermissions.DamageLossPost)]
    public async Task<IActionResult> PostDamageLoss(Guid hotelId, Guid documentId, [FromBody] LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await PostDocument(hotelId, "damage-loss", documentId, request, cancellationToken);

    [HttpPost("damage-loss/{documentId:guid}/create-guest-charge")]
    [RequirePermission(LinenPermissions.DamageLossCreateGuestCharge)]
    public async Task<IActionResult> CreateDamageLossGuestCharge(Guid hotelId, Guid documentId, [FromBody] CreateLinenGuestChargeRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CreateGuestChargeAsync(hotelId, documentId, request, CurrentUserId(), cancellationToken));

    [HttpPost("damage-loss/{documentId:guid}/cancel")]
    [RequirePermission(LinenPermissions.DamageLossCreate)]
    public async Task<IActionResult> CancelDamageLoss(Guid hotelId, Guid documentId, [FromBody] LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await CancelDocument(hotelId, "damage-loss", documentId, request, cancellationToken);

    [HttpGet("reports/{reportType}")]
    [RequirePermission(LinenPermissions.ReportView)]
    public async Task<IActionResult> GetReport(Guid hotelId, string reportType, [FromQuery] LinenReportQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetReportAsync(hotelId, reportType, query, CurrentUserId(), cancellationToken));

    [HttpGet("tasks/{taskId:guid}/summary")]
    [RequirePermission(LinenPermissions.IssueView)]
    public async Task<IActionResult> GetTaskSummary(Guid hotelId, Guid taskId, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetTaskSummaryAsync(hotelId, taskId, CurrentUserId(), cancellationToken));

    private async Task<IActionResult> ListDocuments(Guid hotelId, string documentType, LinenDocumentQuery query, CancellationToken cancellationToken) =>
        await Execute(() => _service.ListDocumentsAsync(hotelId, documentType, query, CurrentUserId(), cancellationToken));

    private async Task<IActionResult> GetDocument(Guid hotelId, string documentType, Guid documentId, CancellationToken cancellationToken) =>
        await Execute(() => _service.GetDocumentAsync(hotelId, documentType, documentId, CurrentUserId(), cancellationToken));

    private async Task<IActionResult> SaveDocument(Guid hotelId, string documentType, SaveLinenDocumentRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.SaveDocumentAsync(hotelId, documentType, request, CurrentUserId(), cancellationToken));

    private async Task<IActionResult> PostDocument(Guid hotelId, string documentType, Guid documentId, LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.PostDocumentAsync(hotelId, documentType, documentId, request, CurrentUserId(), cancellationToken));

    private async Task<IActionResult> CancelDocument(Guid hotelId, string documentType, Guid documentId, LinenDocumentActionRequest request, CancellationToken cancellationToken) =>
        await Execute(() => _service.CancelDocumentAsync(hotelId, documentType, documentId, request, CurrentUserId(), cancellationToken));

    private async Task<IActionResult> Execute<T>(Func<Task<T>> action)
    {
        try
        {
            return Ok(await action());
        }
        catch (HousekeepingValidationException ex)
        {
            return BadRequest(new NewReservationErrorResponse { Message = ex.Message, Errors = new Dictionary<string, string[]>(ex.Errors) });
        }
        catch (HousekeepingNotFoundException ex)
        {
            return NotFound(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (HousekeepingConflictException ex)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (LinenLaundryRepositoryException ex) when (ex.IsConflict)
        {
            return Conflict(new NewReservationErrorResponse { Message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    private Guid CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId) ? userId : Guid.Empty;
    }
}
