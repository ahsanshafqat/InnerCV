using InnerCV.Domain.Entities;
using InnerCV.Domain.Models;

namespace InnerCV.Application.Common.Interfaces;

public sealed record LinkedInImportResult(
    string SourceMode,
    string NormalizedUrl,
    string FullName,
    string Headline,
    string Email,
    string Phone,
    string Location,
    string WebsiteUrl,
    string? PhotoUrl,
    string Summary,
    CvProfileData ProfileData,
    string? ImportNote);

/// <summary>
/// Strategy interface for ingesting a LinkedIn profile URL, pasted LinkedIn text, or LinkedIn 'Save to PDF' export.
/// </summary>
public interface ILinkedInProfileProvider
{
    Task<LinkedInImportResult> ImportAsync(
        string linkedInUrl,
        string? rawProfileText,
        CancellationToken cancellationToken = default);

    Task<LinkedInImportResult> ImportFromPdfAsync(
        Stream pdfStream,
        string? linkedInUrl,
        CancellationToken cancellationToken = default);
}

public sealed record CvRuleEvaluationResult(
    string Category,
    int Score,
    int MaxScore,
    string Summary,
    IReadOnlyList<CvFeedbackPoint> StrongPoints,
    IReadOnlyList<CvFeedbackPoint> WeakPoints,
    IReadOnlyList<CvImprovementSuggestion> Improvements);

public sealed record CvSnapshot(
    string FullName,
    string Headline,
    string Email,
    string Phone,
    string Location,
    string WebsiteUrl,
    string? LinkedInUrl,
    string Summary,
    CvProfileData ProfileData);

/// <summary>
/// Strategy interface for an individual CV evaluation rule (ATS, Impact, Completeness, etc.).
/// </summary>
public interface ICvEvaluationRule
{
    string Category { get; }
    int MaxScore { get; }
    CvRuleEvaluationResult Evaluate(CvSnapshot snapshot);
}

public sealed record CvEvaluationReport(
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
    DateTime EvaluatedAtUtc);

public interface ICvEvaluationEngine
{
    CvEvaluationReport Evaluate(CvSnapshot snapshot);
}

public interface IJwtTokenGenerator
{
    string GenerateToken(User user);
}

public interface IPasswordHasherService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string passwordHash, string providedPassword);
}

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAdmin { get; }
    bool IsAuthenticated { get; }
}

public sealed record AiCvImprovementResult(
    string? Headline,
    string? Summary,
    IReadOnlyList<IReadOnlyList<string>>? ExperienceHighlights,
    IReadOnlyList<string> ChangeNotes);

/// <summary>
/// Pluggable AI CV Improver strategy (Gemini, OpenAI, etc.).
/// Only invoked when explicitly enabled by an Administrator in SiteSettings.
/// </summary>
public interface IAiCvImprover
{
    string ProviderName { get; }
    Task<AiCvImprovementResult?> ImproveAsync(
        CvSnapshot snapshot,
        string? fixCode,
        string apiKey,
        string model,
        CancellationToken cancellationToken = default);
}
