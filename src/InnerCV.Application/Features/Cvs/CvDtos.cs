using FluentValidation;
using InnerCV.Domain.Models;

namespace InnerCV.Application.Features.Cvs;

public sealed record ImportLinkedInRequest(
    string LinkedInUrl,
    string? RawProfileText = null,
    string? TemplateKey = null,
    bool SaveToAccount = false,
    string? LinkedInPhotoUrl = null);

public sealed record UpdateCvPhotoRequest(string? PhotoUrl);

public sealed record UpsertCvRequest(
    string Title,
    string TemplateKey,
    bool IsPublic,
    string? LinkedInUrl,
    string FullName,
    string Headline,
    string Email,
    string Phone,
    string Location,
    string WebsiteUrl,
    string Summary,
    CvProfileData ProfileData,
    string? PhotoUrl = null);

/// <summary>
/// Publicly shareable CV payload. Intentionally excludes all private ratings, weak/strong points, and improvement suggestions.
/// </summary>
public sealed record PublicCvResponse(
    string PublicSlug,
    string TemplateKey,
    string FullName,
    string Headline,
    string Email,
    string Phone,
    string Location,
    string WebsiteUrl,
    string? LinkedInUrl,
    string? PhotoUrl,
    string Summary,
    CvProfileData ProfileData,
    DateTime UpdatedAtUtc);

/// <summary>
/// Strictly private evaluation payload visible ONLY to the CV owner (or Admin).
/// </summary>
public sealed record PrivateEvaluationResponse(
    int OverallScore,
    string Grade,
    int AtsReadinessScore,
    int ImpactScore,
    int CompletenessScore,
    int ClarityScore,
    IReadOnlyList<CvCategoryScore> CategoryScores,
    IReadOnlyList<CvFeedbackPoint> StrongPoints,
    IReadOnlyList<CvFeedbackPoint> WeakPoints,
    IReadOnlyList<CvImprovementSuggestion> Improvements,
    DateTime EvaluatedAtUtc,
    bool IsPrivateOnly = true);

public sealed record OwnerCvDetailResponse(
    Guid Id,
    string PublicSlug,
    string Title,
    string TemplateKey,
    bool IsPublic,
    string? LinkedInUrl,
    string FullName,
    string Headline,
    string Email,
    string Phone,
    string Location,
    string WebsiteUrl,
    string? PhotoUrl,
    string Summary,
    CvProfileData ProfileData,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    PrivateEvaluationResponse PrivateEvaluation);

public sealed record CvListItemResponse(
    Guid Id,
    string PublicSlug,
    string Title,
    string FullName,
    string Headline,
    string TemplateKey,
    bool IsPublic,
    int? PrivateOverallScore,
    string? PrivateGrade,
    DateTime UpdatedAtUtc);

public sealed record LinkedInImportPreviewResponse(
    string SourceMode,
    string? ImportNote,
    Guid? SavedCvId,
    string? PublicSlug,
    UpsertCvRequest DraftCv,
    PrivateEvaluationResponse PrivateEvaluation);

public sealed class ImportLinkedInRequestValidator : AbstractValidator<ImportLinkedInRequest>
{
    public ImportLinkedInRequestValidator()
    {
        RuleFor(x => x.LinkedInUrl)
            .NotEmpty().WithMessage("Please provide a LinkedIn profile link.")
            .MaximumLength(500)
            .Must(url => url.Contains("linkedin.com", StringComparison.OrdinalIgnoreCase))
            .WithMessage("URL must be a valid LinkedIn profile link (e.g., https://www.linkedin.com/in/your-name).");
    }
}

public sealed class UpsertCvRequestValidator : AbstractValidator<UpsertCvRequest>
{
    public UpsertCvRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.TemplateKey).NotEmpty().MaximumLength(64);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Headline).MaximumLength(300);
        RuleFor(x => x.Email).MaximumLength(256);
        RuleFor(x => x.Phone).MaximumLength(64);
        RuleFor(x => x.Location).MaximumLength(160);
        RuleFor(x => x.WebsiteUrl).MaximumLength(500);
        RuleFor(x => x.Summary).MaximumLength(4000);
        RuleFor(x => x.ProfileData).NotNull();
    }
}
