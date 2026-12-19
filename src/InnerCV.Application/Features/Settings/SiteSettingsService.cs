using InnerCV.Application.Common.Exceptions;
using InnerCV.Application.Common.Interfaces;
using InnerCV.Domain.Constants;
using InnerCV.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InnerCV.Application.Features.Settings;

public sealed record PublicThemeSettingsDto(
    string ActiveTheme,
    bool AllowUserThemeOverride,
    string SiteName,
    DateTime? UpdatedAtUtc,
    bool GeminiAiActive = false);

public sealed record UpdateSiteThemeRequest(
    string ActiveTheme,
    bool AllowUserThemeOverride,
    string? SiteName = null);

public sealed record AdminAiSettingsDto(
    bool GeminiAiEnabled,
    bool HasGeminiApiKey,
    string GeminiModel,
    DateTime? UpdatedAtUtc);

public sealed record UpdateAdminAiSettingsRequest(
    bool GeminiAiEnabled,
    string? GeminiApiKey,
    bool ClearApiKey = false,
    string? GeminiModel = null);

public sealed record ResolvedGeminiRuntimeConfig(
    bool Enabled,
    string? ApiKey,
    string Model);

public sealed record CvTemplateDto(
    Guid Id,
    string Key,
    string Name,
    string Description,
    string AccentColor,
    bool IsEnabled,
    bool IsDefault,
    int SortOrder);

public sealed record UpdateTemplateRequest(
    bool IsEnabled,
    bool IsDefault);

public sealed record AdminAnalyticsDto(
    int TotalUsers,
    int TotalCvs,
    int PublicCvs,
    double AveragePrivateScore,
    IReadOnlyList<TemplateUsageDto> TemplateUsage);

public sealed record TemplateUsageDto(string TemplateKey, int Count);

public interface ISiteSettingsService
{
    Task<PublicThemeSettingsDto> GetThemeSettingsAsync(CancellationToken ct = default);
    Task<PublicThemeSettingsDto> UpdateThemeSettingsAsync(UpdateSiteThemeRequest request, string adminEmail, CancellationToken ct = default);
    Task<AdminAiSettingsDto> GetAdminAiSettingsAsync(CancellationToken ct = default);
    Task<AdminAiSettingsDto> UpdateAdminAiSettingsAsync(UpdateAdminAiSettingsRequest request, string adminEmail, CancellationToken ct = default);
    Task<ResolvedGeminiRuntimeConfig> GetGeminiRuntimeConfigAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CvTemplateDto>> GetTemplatesAsync(bool includeDisabled, CancellationToken ct = default);
    Task<CvTemplateDto> UpdateTemplateAsync(Guid templateId, UpdateTemplateRequest request, CancellationToken ct = default);
    Task<AdminAnalyticsDto> GetAnalyticsAsync(CancellationToken ct = default);
}

public sealed class SiteSettingsService(IApplicationDbContext db) : ISiteSettingsService
{
    public async Task<PublicThemeSettingsDto> GetThemeSettingsAsync(CancellationToken ct = default)
    {
        var settings = await db.SiteSettings.AsNoTracking().ToListAsync(ct);
        var map = settings.ToDictionary(s => s.Key, s => s, StringComparer.OrdinalIgnoreCase);

        var activeTheme = map.TryGetValue(SiteSettingKeys.ActiveTheme, out var themeRow)
            ? themeRow.Value
            : ThemeIds.Default;

        var allowOverride = !map.TryGetValue(SiteSettingKeys.AllowUserThemeOverride, out var overrideRow)
            || !bool.TryParse(overrideRow.Value, out var parsed)
            || parsed;

        var siteName = map.TryGetValue(SiteSettingKeys.SiteName, out var nameRow)
            ? nameRow.Value
            : "InnerCV";

        var geminiEnabled = map.TryGetValue(SiteSettingKeys.GeminiAiEnabled, out var aiRow)
            && bool.TryParse(aiRow.Value, out var aiParsed) && aiParsed;
        var hasKey = map.TryGetValue(SiteSettingKeys.GeminiApiKey, out var keyRow)
            && !string.IsNullOrWhiteSpace(keyRow.Value);

        return new PublicThemeSettingsDto(activeTheme, allowOverride, siteName, themeRow?.UpdatedAtUtc, geminiEnabled && hasKey);
    }

    public async Task<AdminAiSettingsDto> GetAdminAiSettingsAsync(CancellationToken ct = default)
    {
        var settings = await db.SiteSettings.AsNoTracking().ToListAsync(ct);
        var map = settings.ToDictionary(s => s.Key, s => s, StringComparer.OrdinalIgnoreCase);

        var enabled = map.TryGetValue(SiteSettingKeys.GeminiAiEnabled, out var enabledRow)
            && bool.TryParse(enabledRow.Value, out var parsed) && parsed;
        var hasKey = map.TryGetValue(SiteSettingKeys.GeminiApiKey, out var keyRow)
            && !string.IsNullOrWhiteSpace(keyRow.Value);
        var model = map.TryGetValue(SiteSettingKeys.GeminiModel, out var modelRow) && !string.IsNullOrWhiteSpace(modelRow.Value)
            ? modelRow.Value
            : "gemini-2.5-flash";

        return new AdminAiSettingsDto(enabled, hasKey, model, enabledRow?.UpdatedAtUtc ?? keyRow?.UpdatedAtUtc);
    }

    public async Task<AdminAiSettingsDto> UpdateAdminAiSettingsAsync(
        UpdateAdminAiSettingsRequest request,
        string adminEmail,
        CancellationToken ct = default)
    {
        await UpsertSettingAsync(SiteSettingKeys.GeminiAiEnabled, request.GeminiAiEnabled.ToString().ToLowerInvariant(), adminEmail, ct);

        var model = string.IsNullOrWhiteSpace(request.GeminiModel) ? "gemini-2.5-flash" : request.GeminiModel.Trim();
        await UpsertSettingAsync(SiteSettingKeys.GeminiModel, model, adminEmail, ct);

        if (request.ClearApiKey)
        {
            await UpsertSettingAsync(SiteSettingKeys.GeminiApiKey, string.Empty, adminEmail, ct);
        }
        else if (!string.IsNullOrWhiteSpace(request.GeminiApiKey))
        {
            await UpsertSettingAsync(SiteSettingKeys.GeminiApiKey, request.GeminiApiKey.Trim(), adminEmail, ct);
        }

        await db.SaveChangesAsync(ct);
        return await GetAdminAiSettingsAsync(ct);
    }

    public async Task<ResolvedGeminiRuntimeConfig> GetGeminiRuntimeConfigAsync(CancellationToken ct = default)
    {
        var settings = await db.SiteSettings.AsNoTracking().ToListAsync(ct);
        var map = settings.ToDictionary(s => s.Key, s => s, StringComparer.OrdinalIgnoreCase);

        var enabled = map.TryGetValue(SiteSettingKeys.GeminiAiEnabled, out var enabledRow)
            && bool.TryParse(enabledRow.Value, out var parsed) && parsed;
        var apiKey = map.TryGetValue(SiteSettingKeys.GeminiApiKey, out var keyRow) && !string.IsNullOrWhiteSpace(keyRow.Value)
            ? keyRow.Value.Trim()
            : null;
        var model = map.TryGetValue(SiteSettingKeys.GeminiModel, out var modelRow) && !string.IsNullOrWhiteSpace(modelRow.Value)
            ? modelRow.Value.Trim()
            : "gemini-2.5-flash";

        return new ResolvedGeminiRuntimeConfig(enabled, apiKey, model);
    }

    public async Task<PublicThemeSettingsDto> UpdateThemeSettingsAsync(
        UpdateSiteThemeRequest request,
        string adminEmail,
        CancellationToken ct = default)
    {
        var theme = request.ActiveTheme.Trim().ToLowerInvariant();
        if (!ThemeIds.All.Contains(theme))
        {
            throw new ValidationAppException($"Unsupported theme '{request.ActiveTheme}'.");
        }

        await UpsertSettingAsync(SiteSettingKeys.ActiveTheme, theme, adminEmail, ct);
        await UpsertSettingAsync(SiteSettingKeys.AllowUserThemeOverride, request.AllowUserThemeOverride.ToString().ToLowerInvariant(), adminEmail, ct);

        if (!string.IsNullOrWhiteSpace(request.SiteName))
        {
            await UpsertSettingAsync(SiteSettingKeys.SiteName, request.SiteName.Trim(), adminEmail, ct);
        }

        await db.SaveChangesAsync(ct);
        return await GetThemeSettingsAsync(ct);
    }

    public async Task<IReadOnlyList<CvTemplateDto>> GetTemplatesAsync(bool includeDisabled, CancellationToken ct = default)
    {
        var query = db.CvTemplates.AsNoTracking();
        if (!includeDisabled)
        {
            query = query.Where(t => t.IsEnabled);
        }

        return await query
            .OrderBy(t => t.SortOrder)
            .Select(t => new CvTemplateDto(t.Id, t.Key, t.Name, t.Description, t.AccentColor, t.IsEnabled, t.IsDefault, t.SortOrder))
            .ToListAsync(ct);
    }

    public async Task<CvTemplateDto> UpdateTemplateAsync(Guid templateId, UpdateTemplateRequest request, CancellationToken ct = default)
    {
        var template = await db.CvTemplates.FirstOrDefaultAsync(t => t.Id == templateId, ct)
            ?? throw new NotFoundException("Template not found.");

        if (!request.IsEnabled)
        {
            var otherEnabled = await db.CvTemplates.AnyAsync(t => t.Id != templateId && t.IsEnabled, ct);
            if (!otherEnabled)
            {
                throw new ValidationAppException("At least one CV template must remain enabled.");
            }
        }

        template.IsEnabled = request.IsEnabled;
        if (request.IsDefault)
        {
            template.IsEnabled = true;
            var allTemplates = await db.CvTemplates.ToListAsync(ct);
            foreach (var item in allTemplates)
            {
                item.IsDefault = item.Id == templateId;
            }
        }
        else if (template.IsDefault && !request.IsEnabled)
        {
            template.IsDefault = false;
            var fallback = await db.CvTemplates.FirstOrDefaultAsync(t => t.Id != templateId && t.IsEnabled, ct);
            if (fallback is not null) fallback.IsDefault = true;
        }

        await db.SaveChangesAsync(ct);

        return new CvTemplateDto(template.Id, template.Key, template.Name, template.Description, template.AccentColor, template.IsEnabled, template.IsDefault, template.SortOrder);
    }

    public async Task<AdminAnalyticsDto> GetAnalyticsAsync(CancellationToken ct = default)
    {
        var totalUsers = await db.Users.CountAsync(ct);
        var totalCvs = await db.CvDocuments.CountAsync(ct);
        var publicCvs = await db.CvDocuments.CountAsync(c => c.IsPublic, ct);

        var latestScores = await db.CvDocuments
            .AsNoTracking()
            .Select(c => c.Evaluations
                .OrderByDescending(e => e.EvaluatedAtUtc)
                .Select(e => (int?)e.OverallScore)
                .FirstOrDefault())
            .Where(s => s.HasValue)
            .Select(s => s!.Value)
            .ToListAsync(ct);

        var avgScore = latestScores.Count > 0 ? Math.Round(latestScores.Average(), 1) : 0;

        var templateUsage = await db.CvDocuments
            .AsNoTracking()
            .GroupBy(c => c.TemplateKey)
            .Select(g => new TemplateUsageDto(g.Key, g.Count()))
            .OrderByDescending(x => x.Count)
            .ToListAsync(ct);

        return new AdminAnalyticsDto(totalUsers, totalCvs, publicCvs, avgScore, templateUsage);
    }

    private async Task UpsertSettingAsync(string key, string value, string adminEmail, CancellationToken ct)
    {
        var existing = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == key, ct);
        if (existing is null)
        {
            db.SiteSettings.Add(new SiteSetting { Key = key, Value = value, UpdatedByEmail = adminEmail });
        }
        else
        {
            existing.Value = value;
            existing.UpdatedByEmail = adminEmail;
        }
    }
}
