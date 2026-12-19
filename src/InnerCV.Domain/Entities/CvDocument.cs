namespace InnerCV.Domain.Entities;

public sealed class CvDocument : BaseEntity
{
    public Guid UserId { get; set; }
    public string PublicSlug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string TemplateKey { get; set; } = "executive-classic";
    public bool IsPublic { get; set; } = true;
    public string? LinkedInUrl { get; set; }

    public string FullName { get; set; } = string.Empty;
    public string Headline { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string WebsiteUrl { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public string Summary { get; set; } = string.Empty;

    /// <summary>
    /// JSON-serialized CvProfileData (Experiences, Education, Skills, Projects, Certifications, Languages).
    /// </summary>
    public string ProfileDataJson { get; set; } = "{}";

    public User User { get; set; } = null!;
    public ICollection<CvEvaluation> Evaluations { get; set; } = new List<CvEvaluation>();
}
