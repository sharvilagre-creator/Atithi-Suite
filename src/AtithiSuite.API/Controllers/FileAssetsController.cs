using System.Security.Claims;
using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class FileAssetsController : ControllerBase
{
    private readonly IFileAssetService _fileAssets;

    public FileAssetsController(IFileAssetService fileAssets) => _fileAssets = fileAssets;

    [AllowAnonymous]
    [HttpGet("public/file-assets")]
    [EnableRateLimiting(ProductionRatePolicies.PublicApi)]
    [ProducesResponseType(typeof(PagedResponse<FileAssetDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<FileAssetDto>>> ListPublicAssets(
        [FromQuery] FileAssetListQueryDto query,
        CancellationToken cancellationToken) =>
        Ok(await _fileAssets.ListPublicAssetsAsync(query, cancellationToken));

    [Authorize(Roles = "Admin,Owner,Manager,Staff,Accounts")]
    [RequirePermission(ProductionPermissions.AdminManage)]
    [HttpGet("system/file-assets")]
    [EnableRateLimiting(ProductionRatePolicies.Search)]
    [ProducesResponseType(typeof(PagedResponse<FileAssetDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<FileAssetDto>>> ListPrivateAssets(
        [FromQuery] FileAssetListQueryDto query,
        CancellationToken cancellationToken) =>
        Ok(await _fileAssets.ListPrivateAssetsAsync(query, cancellationToken));

    [Authorize]
    [HttpGet("file-assets/{id:guid}/download")]
    [EnableRateLimiting(ProductionRatePolicies.CustomerApi)]
    [ProducesResponseType(typeof(FileAssetDownloadDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FileAssetDownloadDto>> Download(Guid id, [FromQuery] Guid? hotelId, CancellationToken cancellationToken) =>
        Ok(await _fileAssets.GetDownloadAsync(id, CurrentUserId(), hotelId, IsAdminCaller(), cancellationToken));

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }

    private bool IsAdminCaller() =>
        User.IsInRole("Admin") || User.IsInRole("Owner") || User.HasClaim("permission", ProductionPermissions.AdminManage);
}
