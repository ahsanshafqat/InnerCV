using InnerCV.Application.Common.Interfaces;
using InnerCV.Application.Features.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InnerCV.WebApi.Controllers;

[ApiController]
[Route("api/v1/settings")]
public sealed class SettingsController(ISiteSettingsService settingsService) : ControllerBase
{
    [HttpGet("theme")]
    [AllowAnonymous]
    public async Task<ActionResult<PublicThemeSettingsDto>> GetTheme(CancellationToken ct) =>
        Ok(await settingsService.GetThemeSettingsAsync(ct));

    [HttpGet("templates")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<CvTemplateDto>>> GetEnabledTemplates(CancellationToken ct) =>
        Ok(await settingsService.GetTemplatesAsync(includeDisabled: false, ct));
}

[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = "Admin")]
public sealed class AdminController(
    ISiteSettingsService settingsService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpPut("settings/theme")]
    public async Task<ActionResult<PublicThemeSettingsDto>> UpdateTheme(
        [FromBody] UpdateSiteThemeRequest request,
        CancellationToken ct)
    {
        return Ok(await settingsService.UpdateThemeSettingsAsync(request, currentUser.Email ?? "admin", ct));
    }

    [HttpGet("settings/ai")]
    public async Task<ActionResult<AdminAiSettingsDto>> GetAiSettings(CancellationToken ct) =>
        Ok(await settingsService.GetAdminAiSettingsAsync(ct));

    [HttpPut("settings/ai")]
    public async Task<ActionResult<AdminAiSettingsDto>> UpdateAiSettings(
        [FromBody] UpdateAdminAiSettingsRequest request,
        CancellationToken ct)
    {
        return Ok(await settingsService.UpdateAdminAiSettingsAsync(request, currentUser.Email ?? "admin", ct));
    }

    [HttpGet("templates")]
    public async Task<ActionResult<IReadOnlyList<CvTemplateDto>>> GetAllTemplates(CancellationToken ct) =>
        Ok(await settingsService.GetTemplatesAsync(includeDisabled: true, ct));

    [HttpPut("templates/{id:guid}")]
    public async Task<ActionResult<CvTemplateDto>> UpdateTemplate(
        Guid id,
        [FromBody] UpdateTemplateRequest request,
        CancellationToken ct) =>
        Ok(await settingsService.UpdateTemplateAsync(id, request, ct));

    [HttpGet("analytics")]
    public async Task<ActionResult<AdminAnalyticsDto>> GetAnalytics(CancellationToken ct) =>
        Ok(await settingsService.GetAnalyticsAsync(ct));
}
