namespace InnerCV.Domain.Entities;

/// <summary>
/// Private CV evaluation containing score breakdown, strong/weak points, and improvement steps.
/// Strictly private to the CV owner and administrators — never exposed on public CV endpoints.
/// </summary>
public sealed class CvEvaluation : BaseEntity
{
    public Guid CvDocumentId { get; set; }
    public int OverallScore { get; set; }
    public string Grade { get; set; } = "C";
    public int AtsReadinessScore { get; set; }
    public int ImpactScore { get; set; }
    public int CompletenessScore { get; set; }
    public int ClarityScore { get; set; }

    public string CategoryScoresJson { get; set; } = "[]";
    public string StrongPointsJson { get; set; } = "[]";
    public string WeakPointsJson { get; set; } = "[]";
    public string ImprovementsJson { get; set; } = "[]";
    public DateTime EvaluatedAtUtc { get; set; } = DateTime.UtcNow;

    public CvDocument CvDocument { get; set; } = null!;
}
