namespace InnerCV.Domain.Models;

public sealed class CvProfileData
{
    public List<CvExperienceItem> Experiences { get; set; } = [];
    public List<CvEducationItem> Educations { get; set; } = [];
    public List<string> Skills { get; set; } = [];
    public List<CvProjectItem> Projects { get; set; } = [];
    public List<CvCertificationItem> Certifications { get; set; } = [];
    public List<string> Languages { get; set; } = [];
}

public sealed class CvExperienceItem
{
    public string Company { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
    public bool IsCurrent { get; set; }
    public List<string> Highlights { get; set; } = [];
}

public sealed class CvEducationItem
{
    public string Institution { get; set; } = string.Empty;
    public string Degree { get; set; } = string.Empty;
    public string FieldOfStudy { get; set; } = string.Empty;
    public string StartYear { get; set; } = string.Empty;
    public string EndYear { get; set; } = string.Empty;
}

public sealed class CvProjectItem
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public List<string> Technologies { get; set; } = [];
}

public sealed class CvCertificationItem
{
    public string Name { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Year { get; set; } = string.Empty;
}

public sealed class CvCategoryScore
{
    public string Category { get; set; } = string.Empty;
    public int Score { get; set; }
    public int MaxScore { get; set; }
    public string Summary { get; set; } = string.Empty;
}

public sealed class CvFeedbackPoint
{
    public string Category { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string Severity { get; set; } = "Medium";
    public string? FixCode { get; set; }
    public bool CanAutoFix { get; set; }
}

public sealed class CvImprovementSuggestion
{
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = "High";
    public string ActionTitle { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public string? ExampleRewrite { get; set; }
    public int EstimatedScoreGain { get; set; }
    public string? FixCode { get; set; }
    public bool CanAutoFix { get; set; }
}
