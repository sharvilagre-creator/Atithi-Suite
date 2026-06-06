using System.Security.Claims;
using AtithiSuite.Application.DTOs.Localization;
using AtithiSuite.Application.Services.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AtithiSuite.API.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize]
public sealed class UsersController : ControllerBase
{
    private readonly ILocalizationService _localization;

    public UsersController(ILocalizationService localization) => _localization = localization;

    [HttpGet("me/language")]
    [ProducesResponseType(typeof(LanguagePreferenceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyLanguage(CancellationToken cancellationToken) =>
        Ok(await _localization.GetUserLanguagePreferenceAsync(CurrentUserId(), cancellationToken));

    [HttpPut("me/language")]
    [ProducesResponseType(typeof(LanguagePreferenceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SaveMyLanguage([FromBody] UpdateLanguagePreferenceRequest request, CancellationToken cancellationToken) =>
        Ok(await _localization.SaveUserLanguagePreferenceAsync(CurrentUserId(), request.LanguageCode, cancellationToken));

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }
}
