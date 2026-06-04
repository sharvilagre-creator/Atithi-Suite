using AtithiSuite.API.Auth;
using AtithiSuite.Application.DTOs.ThemeMaster;
using AtithiSuite.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
[RequirePermission(ProductionPermissions.AdminManage)]
public sealed class ThemeMasterController : ControllerBase
{
    private readonly IThemeMasterService _service;

    public ThemeMasterController(IThemeMasterService service) => _service = service;

    [HttpGet("themes/lookups")]
    public Task<ThemeLookupsDto> GetLookups(CancellationToken cancellationToken) =>
        _service.GetLookupsAsync(cancellationToken);

    [HttpGet("themes")]
    public async Task<IActionResult> GetThemes([FromQuery] ThemeListQuery query, CancellationToken cancellationToken)
    {
        try { return Ok(await _service.GetThemesAsync(query, cancellationToken)); }
        catch (ThemeMasterValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpGet("themes/{id:guid}")]
    public async Task<IActionResult> GetTheme(Guid id, CancellationToken cancellationToken)
    {
        var theme = await _service.GetThemeAsync(id, cancellationToken);
        return theme is null ? NotFound() : Ok(theme);
    }

    [HttpPost("themes")]
    public async Task<IActionResult> CreateTheme([FromBody] UpsertThemeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateThemeAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetTheme), new { id = created.Id }, created);
        }
        catch (ThemeMasterConflictException ex) { return Conflict(ToError(ex)); }
        catch (ThemeMasterValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPut("themes/{id:guid}")]
    public async Task<IActionResult> UpdateTheme(Guid id, [FromBody] UpsertThemeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.UpdateThemeAsync(id, request, cancellationToken) ? NoContent() : NotFound();
        }
        catch (ThemeMasterConflictException ex) { return Conflict(ToError(ex)); }
        catch (ThemeMasterValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpDelete("themes/{id:guid}")]
    public async Task<IActionResult> DeleteTheme(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.DeleteThemeAsync(id, cancellationToken) ? NoContent() : NotFound();
        }
        catch (ThemeMasterConflictException ex) { return Conflict(ToError(ex)); }
    }

    [HttpPatch("themes/{id:guid}/status")]
    public async Task<IActionResult> ChangeThemeStatus(Guid id, [FromBody] ThemeStatusRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.ChangeThemeStatusAsync(id, request, cancellationToken) ? NoContent() : NotFound();
        }
        catch (ThemeMasterConflictException ex) { return Conflict(ToError(ex)); }
        catch (ThemeMasterValidationException ex) { return BadRequest(ToError(ex)); }
    }

    [HttpPost("themes/{id:guid}/select-current")]
    public async Task<IActionResult> SelectCurrentTheme(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return await _service.SelectCurrentThemeAsync(id, null, cancellationToken) ? NoContent() : NotFound();
        }
        catch (ThemeMasterConflictException ex) { return Conflict(ToError(ex)); }
    }

    [HttpGet("themes/current")]
    [AllowAnonymous]
    public Task<CurrentThemeDto> GetCurrentTheme() =>
        _service.GetCurrentThemeAsync(CancellationToken.None);

    [HttpGet("themes/{id:guid}/preview")]
    public async Task<IActionResult> GetThemePreview(Guid id, CancellationToken cancellationToken)
    {
        var preview = await _service.GetThemePreviewAsync(id, cancellationToken);
        return preview is null ? NotFound() : Ok(preview);
    }

    [HttpPost("themes/{id:guid}/assets/{assetKey}")]
    [RequestSizeLimit(2_200_000)]
    public async Task<IActionResult> UploadThemeAsset(Guid id, string assetKey, [FromForm] IFormFile file, CancellationToken cancellationToken)
    {
        try
        {
            if (file is null || file.Length == 0)
            {
                return BadRequest(new ThemeErrorResponse
                {
                    Message = "File is required.",
                    Errors = new Dictionary<string, string[]> { ["file"] = ["File is required."] }
                });
            }

            await using var stream = file.OpenReadStream();
            return Ok(await _service.UploadAssetAsync(id, assetKey, stream, file.FileName, file.ContentType, file.Length, cancellationToken));
        }
        catch (ThemeMasterValidationException ex) { return BadRequest(ToError(ex)); }
    }

    private static ThemeErrorResponse ToError(ThemeMasterValidationException exception) => new()
    {
        Message = exception.Message,
        Errors = exception.Errors
    };
}
