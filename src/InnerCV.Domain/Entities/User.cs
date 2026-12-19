using InnerCV.Domain.Enums;

namespace InnerCV.Domain.Entities;

public sealed class User : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.User;
    public string? PreferredTheme { get; set; }

    public ICollection<CvDocument> CvDocuments { get; set; } = new List<CvDocument>();
}
