using System.Text.Json;
using System.Text.RegularExpressions;
using InnerCV.Application.Common.Exceptions;
using InnerCV.Application.Common.Interfaces;
using InnerCV.Domain.Entities;
using InnerCV.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace InnerCV.Application.Features.Cvs;

public interface ICvService
{
    Task<LinkedInImportPreviewResponse> ImportFromLinkedInAsync(
        ImportLinkedInRequest request,
        Guid? currentUserId,
        CancellationToken ct = default);

    Task<LinkedInImportPreviewResponse> ImportFromLinkedInPdfAsync(
        Stream pdfStream,
        string? linkedInUrl,
        string? templateKey,
        Guid? currentUserId,
        CancellationToken ct = default);

    Task<IReadOnlyList<CvListItemResponse>> GetMineAsync(Guid userId, CancellationToken ct = default);

    Task<OwnerCvDetailResponse> GetOwnedByIdAsync(Guid cvId, Guid currentUserId, bool isAdmin, CancellationToken ct = default);

    Task<OwnerCvDetailResponse> CreateAsync(Guid userId, UpsertCvRequest request, CancellationToken ct = default);

    Task<OwnerCvDetailResponse> UpdateAsync(Guid cvId, Guid currentUserId, bool isAdmin, UpsertCvRequest request, CancellationToken ct = default);

    Task<string?> UpdatePhotoAsync(Guid cvId, Guid currentUserId, bool isAdmin, string? photoUrl, CancellationToken ct = default);

    Task DeleteAsync(Guid cvId, Guid currentUserId, bool isAdmin, CancellationToken ct = default);

    Task<PrivateEvaluationResponse> ReEvaluateAsync(Guid cvId, Guid currentUserId, bool isAdmin, CancellationToken ct = default);

    Task<PrivateEvaluationResponse> EvaluateDraftAsync(UpsertCvRequest request);

    Task<PublicCvResponse> GetPublicBySlugAsync(string slug, CancellationToken ct = default);
}

public sealed partial class CvService(
    IApplicationDbContext db,
    ILinkedInProfileProvider linkedInProvider,
    ICvEvaluationEngine evaluationEngine) : ICvService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex NonSlugRegex();

    public async Task<LinkedInImportPreviewResponse> ImportFromLinkedInAsync(
        ImportLinkedInRequest request,
        Guid? currentUserId,
        CancellationToken ct = default)
    {
        var imported = await linkedInProvider.ImportAsync(request.LinkedInUrl, request.RawProfileText, ct);

        var defaultTemplate = await db.CvTemplates
            .AsNoTracking()
            .Where(t => t.IsEnabled)
            .OrderByDescending(t => t.IsDefault)
            .ThenBy(t => t.SortOrder)
            .Select(t => t.Key)
            .FirstOrDefaultAsync(ct) ?? "executive-classic";

        var chosenTemplate = !string.IsNullOrWhiteSpace(request.TemplateKey)
            ? request.TemplateKey.Trim().ToLowerInvariant()
            : defaultTemplate;

        var photoUrl = !string.IsNullOrWhiteSpace(request.LinkedInPhotoUrl)
            ? request.LinkedInPhotoUrl.Trim()
            : imported.PhotoUrl;

        var draft = new UpsertCvRequest(
            Title: $"{imported.FullName} — CV",
            TemplateKey: chosenTemplate,
            IsPublic: true,
            LinkedInUrl: imported.NormalizedUrl,
            FullName: imported.FullName,
            Headline: imported.Headline,
            Email: imported.Email,
            Phone: imported.Phone,
            Location: imported.Location,
            WebsiteUrl: imported.WebsiteUrl,
            Summary: imported.Summary,
            ProfileData: imported.ProfileData,
            PhotoUrl: photoUrl);

        if (request.SaveToAccount && currentUserId.HasValue)
        {
            var created = await CreateAsync(currentUserId.Value, draft, ct);
            return new LinkedInImportPreviewResponse(
                SourceMode: imported.SourceMode,
                ImportNote: imported.ImportNote,
                SavedCvId: created.Id,
                PublicSlug: created.PublicSlug,
                DraftCv: draft,
                PrivateEvaluation: created.PrivateEvaluation);
        }

        var report = evaluationEngine.Evaluate(ToSnapshot(draft));
        return new LinkedInImportPreviewResponse(
            SourceMode: imported.SourceMode,
            ImportNote: imported.ImportNote,
            SavedCvId: null,
            PublicSlug: null,
            DraftCv: draft,
            PrivateEvaluation: MapReport(report));
    }

    public async Task<LinkedInImportPreviewResponse> ImportFromLinkedInPdfAsync(
        Stream pdfStream,
        string? linkedInUrl,
        string? templateKey,
        Guid? currentUserId,
        CancellationToken ct = default)
    {
        var imported = await linkedInProvider.ImportFromPdfAsync(pdfStream, linkedInUrl, ct);

        var defaultTemplate = await db.CvTemplates
            .AsNoTracking()
            .Where(t => t.IsEnabled)
            .OrderByDescending(t => t.IsDefault)
            .ThenBy(t => t.SortOrder)
            .Select(t => t.Key)
            .FirstOrDefaultAsync(ct) ?? "executive-classic";

        var chosenTemplate = !string.IsNullOrWhiteSpace(templateKey)
            ? templateKey.Trim().ToLowerInvariant()
            : defaultTemplate;

        var draft = new UpsertCvRequest(
            Title: $"{imported.FullName} — CV",
            TemplateKey: chosenTemplate,
            IsPublic: true,
            LinkedInUrl: string.IsNullOrWhiteSpace(imported.NormalizedUrl) ? null : imported.NormalizedUrl,
            FullName: imported.FullName,
            Headline: imported.Headline,
            Email: imported.Email,
            Phone: imported.Phone,
            Location: imported.Location,
            WebsiteUrl: imported.WebsiteUrl,
            Summary: imported.Summary,
            ProfileData: imported.ProfileData,
            PhotoUrl: imported.PhotoUrl);

        var report = evaluationEngine.Evaluate(ToSnapshot(draft));
        return new LinkedInImportPreviewResponse(
            SourceMode: imported.SourceMode,
            ImportNote: imported.ImportNote,
            SavedCvId: null,
            PublicSlug: null,
            DraftCv: draft,
            PrivateEvaluation: MapReport(report));
    }

    public async Task<IReadOnlyList<CvListItemResponse>> GetMineAsync(Guid userId, CancellationToken ct = default)
    {
        return await db.CvDocuments
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.UpdatedAtUtc)
            .Select(c => new CvListItemResponse(
                c.Id,
                c.PublicSlug,
                c.Title,
                c.FullName,
                c.Headline,
                c.TemplateKey,
                c.IsPublic,
                c.Evaluations
                    .OrderByDescending(e => e.EvaluatedAtUtc)
                    .Select(e => (int?)e.OverallScore)
                    .FirstOrDefault(),
                c.Evaluations
                    .OrderByDescending(e => e.EvaluatedAtUtc)
                    .Select(e => e.Grade)
                    .FirstOrDefault(),
                c.UpdatedAtUtc))
            .ToListAsync(ct);
    }

    public async Task<OwnerCvDetailResponse> GetOwnedByIdAsync(Guid cvId, Guid currentUserId, bool isAdmin, CancellationToken ct = default)
    {
        var cv = await db.CvDocuments
            .AsNoTracking()
            .Include(c => c.Evaluations.OrderByDescending(e => e.EvaluatedAtUtc).Take(1))
            .FirstOrDefaultAsync(c => c.Id == cvId, ct)
            ?? throw new NotFoundException("CV not found.");

        EnsureOwnership(cv, currentUserId, isAdmin);

        var profileData = DeserializeProfile(cv.ProfileDataJson);
        var latestEval = cv.Evaluations.FirstOrDefault();
        var evaluationResponse = latestEval is not null
            ? MapEntityEvaluation(latestEval)
            : MapReport(evaluationEngine.Evaluate(ToSnapshot(cv, profileData)));

        return MapOwnerDetail(cv, profileData, evaluationResponse);
    }

    public async Task<OwnerCvDetailResponse> CreateAsync(Guid userId, UpsertCvRequest request, CancellationToken ct = default)
    {
        await ValidateTemplateExistsAsync(request.TemplateKey, ct);

        var slug = await GenerateUniqueSlugAsync(request.FullName, ct);
        var cv = new CvDocument
        {
            UserId = userId,
            PublicSlug = slug,
            Title = request.Title.Trim(),
            TemplateKey = request.TemplateKey.Trim().ToLowerInvariant(),
            IsPublic = request.IsPublic,
            LinkedInUrl = request.LinkedInUrl?.Trim(),
            FullName = request.FullName.Trim(),
            Headline = request.Headline.Trim(),
            Email = request.Email.Trim(),
            Phone = request.Phone.Trim(),
            Location = request.Location.Trim(),
            WebsiteUrl = request.WebsiteUrl.Trim(),
            PhotoUrl = string.IsNullOrWhiteSpace(request.PhotoUrl) ? null : request.PhotoUrl.Trim(),
            Summary = request.Summary.Trim(),
            ProfileDataJson = JsonSerializer.Serialize(request.ProfileData, JsonOptions)
        };

        var report = evaluationEngine.Evaluate(ToSnapshot(request));
        var evaluation = CreateEvaluationEntity(cv.Id, report);
        cv.Evaluations.Add(evaluation);

        db.CvDocuments.Add(cv);
        await db.SaveChangesAsync(ct);

        return MapOwnerDetail(cv, request.ProfileData, MapReport(report));
    }

    public async Task<OwnerCvDetailResponse> UpdateAsync(Guid cvId, Guid currentUserId, bool isAdmin, UpsertCvRequest request, CancellationToken ct = default)
    {
        var cv = await db.CvDocuments.FirstOrDefaultAsync(c => c.Id == cvId, ct)
            ?? throw new NotFoundException("CV not found.");

        EnsureOwnership(cv, currentUserId, isAdmin);
        await ValidateTemplateExistsAsync(request.TemplateKey, ct);

        cv.Title = request.Title.Trim();
        cv.TemplateKey = request.TemplateKey.Trim().ToLowerInvariant();
        cv.IsPublic = request.IsPublic;
        cv.LinkedInUrl = request.LinkedInUrl?.Trim();
        cv.FullName = request.FullName.Trim();
        cv.Headline = request.Headline.Trim();
        cv.Email = request.Email.Trim();
        cv.Phone = request.Phone.Trim();
        cv.Location = request.Location.Trim();
        cv.WebsiteUrl = request.WebsiteUrl.Trim();
        cv.PhotoUrl = string.IsNullOrWhiteSpace(request.PhotoUrl) ? null : request.PhotoUrl.Trim();
        cv.Summary = request.Summary.Trim();
        cv.ProfileDataJson = JsonSerializer.Serialize(request.ProfileData, JsonOptions);

        var report = evaluationEngine.Evaluate(ToSnapshot(request));
        var evaluation = CreateEvaluationEntity(cv.Id, report);
        db.CvEvaluations.Add(evaluation);

        await db.SaveChangesAsync(ct);

        return MapOwnerDetail(cv, request.ProfileData, MapReport(report));
    }

    public async Task<string?> UpdatePhotoAsync(Guid cvId, Guid currentUserId, bool isAdmin, string? photoUrl, CancellationToken ct = default)
    {
        var cv = await db.CvDocuments.FirstOrDefaultAsync(c => c.Id == cvId, ct)
            ?? throw new NotFoundException("CV not found.");

        EnsureOwnership(cv, currentUserId, isAdmin);

        var trimmed = string.IsNullOrWhiteSpace(photoUrl) ? null : photoUrl.Trim();
        if (trimmed is not null && trimmed.Length > 2_000_000)
        {
            throw new ValidationAppException("Uploaded image is too large. Please choose a smaller image.");
        }

        cv.PhotoUrl = trimmed;
        await db.SaveChangesAsync(ct);
        return cv.PhotoUrl;
    }

    public async Task DeleteAsync(Guid cvId, Guid currentUserId, bool isAdmin, CancellationToken ct = default)
    {
        var cv = await db.CvDocuments.FirstOrDefaultAsync(c => c.Id == cvId, ct)
            ?? throw new NotFoundException("CV not found.");

        EnsureOwnership(cv, currentUserId, isAdmin);

        db.CvDocuments.Remove(cv);
        await db.SaveChangesAsync(ct);
    }

    public async Task<PrivateEvaluationResponse> ReEvaluateAsync(Guid cvId, Guid currentUserId, bool isAdmin, CancellationToken ct = default)
    {
        var cv = await db.CvDocuments.FirstOrDefaultAsync(c => c.Id == cvId, ct)
            ?? throw new NotFoundException("CV not found.");

        EnsureOwnership(cv, currentUserId, isAdmin);

        var profileData = DeserializeProfile(cv.ProfileDataJson);
        var report = evaluationEngine.Evaluate(ToSnapshot(cv, profileData));
        db.CvEvaluations.Add(CreateEvaluationEntity(cv.Id, report));
        await db.SaveChangesAsync(ct);

        return MapReport(report);
    }

    public Task<PrivateEvaluationResponse> EvaluateDraftAsync(UpsertCvRequest request)
    {
        var report = evaluationEngine.Evaluate(ToSnapshot(request));
        return Task.FromResult(MapReport(report));
    }

    public async Task<PublicCvResponse> GetPublicBySlugAsync(string slug, CancellationToken ct = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        var cv = await db.CvDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.PublicSlug == normalized && c.IsPublic, ct)
            ?? throw new NotFoundException("Public CV not found or set to private.");

        // Explicitly project ONLY public CV fields — private ratings/critiques are never loaded or exposed.
        return new PublicCvResponse(
            PublicSlug: cv.PublicSlug,
            TemplateKey: cv.TemplateKey,
            FullName: cv.FullName,
            Headline: cv.Headline,
            Email: cv.Email,
            Phone: cv.Phone,
            Location: cv.Location,
            WebsiteUrl: cv.WebsiteUrl,
            LinkedInUrl: cv.LinkedInUrl,
            PhotoUrl: cv.PhotoUrl,
            Summary: cv.Summary,
            ProfileData: DeserializeProfile(cv.ProfileDataJson),
            UpdatedAtUtc: cv.UpdatedAtUtc);
    }

    private async Task ValidateTemplateExistsAsync(string templateKey, CancellationToken ct)
    {
        var key = templateKey.Trim().ToLowerInvariant();
        var exists = await db.CvTemplates.AsNoTracking().AnyAsync(t => t.Key == key && t.IsEnabled, ct);
        if (!exists)
        {
            throw new ValidationAppException($"CV template '{templateKey}' is not available or has been disabled by an administrator.");
        }
    }

    private async Task<string> GenerateUniqueSlugAsync(string fullName, CancellationToken ct)
    {
        var baseSlug = NonSlugRegex().Replace(fullName.Trim().ToLowerInvariant(), "-").Trim('-');
        if (string.IsNullOrWhiteSpace(baseSlug)) baseSlug = "cv-profile";
        if (baseSlug.Length > 48) baseSlug = baseSlug[..48].TrimEnd('-');

        for (var i = 0; i < 8; i++)
        {
            var suffix = Guid.NewGuid().ToString("N")[..6];
            var candidate = $"{baseSlug}-{suffix}";
            var exists = await db.CvDocuments.AsNoTracking().AnyAsync(c => c.PublicSlug == candidate, ct);
            if (!exists) return candidate;
        }

        return $"{baseSlug}-{Guid.NewGuid():N}";
    }

    private static void EnsureOwnership(CvDocument cv, Guid currentUserId, bool isAdmin)
    {
        if (!isAdmin && cv.UserId != currentUserId)
        {
            throw new ForbiddenException("You do not have permission to access this private CV or its rating.");
        }
    }

    private static CvSnapshot ToSnapshot(UpsertCvRequest req) =>
        new(req.FullName, req.Headline, req.Email, req.Phone, req.Location, req.WebsiteUrl, req.LinkedInUrl, req.Summary, req.ProfileData);

    private static CvSnapshot ToSnapshot(CvDocument cv, CvProfileData data) =>
        new(cv.FullName, cv.Headline, cv.Email, cv.Phone, cv.Location, cv.WebsiteUrl, cv.LinkedInUrl, cv.Summary, data);

    private static CvProfileData DeserializeProfile(string json) =>
        JsonSerializer.Deserialize<CvProfileData>(json, JsonOptions) ?? new CvProfileData();

    private static CvEvaluation CreateEvaluationEntity(Guid cvId, CvEvaluationReport report) =>
        new()
        {
            CvDocumentId = cvId,
            OverallScore = report.OverallScore,
            Grade = report.Grade,
            AtsReadinessScore = report.AtsReadinessScore,
            ImpactScore = report.ImpactScore,
            CompletenessScore = report.CompletenessScore,
            ClarityScore = report.ClarityScore,
            CategoryScoresJson = JsonSerializer.Serialize(report.CategoryScores, JsonOptions),
            StrongPointsJson = JsonSerializer.Serialize(report.StrongPoints, JsonOptions),
            WeakPointsJson = JsonSerializer.Serialize(report.WeakPoints, JsonOptions),
            ImprovementsJson = JsonSerializer.Serialize(report.Improvements, JsonOptions),
            EvaluatedAtUtc = report.EvaluatedAtUtc
        };

    private static PrivateEvaluationResponse MapReport(CvEvaluationReport r) =>
        new(r.OverallScore, r.Grade, r.AtsReadinessScore, r.ImpactScore, r.CompletenessScore, r.ClarityScore,
            r.CategoryScores, r.StrongPoints, r.WeakPoints, r.Improvements, r.EvaluatedAtUtc, true);

    private static PrivateEvaluationResponse MapEntityEvaluation(CvEvaluation e) =>
        new(
            e.OverallScore,
            e.Grade,
            e.AtsReadinessScore,
            e.ImpactScore,
            e.CompletenessScore,
            e.ClarityScore,
            JsonSerializer.Deserialize<List<CvCategoryScore>>(e.CategoryScoresJson, JsonOptions) ?? [],
            JsonSerializer.Deserialize<List<CvFeedbackPoint>>(e.StrongPointsJson, JsonOptions) ?? [],
            JsonSerializer.Deserialize<List<CvFeedbackPoint>>(e.WeakPointsJson, JsonOptions) ?? [],
            JsonSerializer.Deserialize<List<CvImprovementSuggestion>>(e.ImprovementsJson, JsonOptions) ?? [],
            e.EvaluatedAtUtc,
            true);

    private static OwnerCvDetailResponse MapOwnerDetail(CvDocument cv, CvProfileData data, PrivateEvaluationResponse eval) =>
        new(cv.Id, cv.PublicSlug, cv.Title, cv.TemplateKey, cv.IsPublic, cv.LinkedInUrl,
            cv.FullName, cv.Headline, cv.Email, cv.Phone, cv.Location, cv.WebsiteUrl, cv.PhotoUrl, cv.Summary,
            data, cv.CreatedAtUtc, cv.UpdatedAtUtc, eval);
}
