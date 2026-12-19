using InnerCV.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InnerCV.Application.Common.Interfaces;

/// <summary>
/// Direct EF Core DbContext abstraction (Clean Architecture) — avoids redundant generic Repository wrappers
/// so Application services retain full LINQ projection, AsNoTracking, and EF Core 10 query capabilities.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<CvDocument> CvDocuments { get; }
    DbSet<CvEvaluation> CvEvaluations { get; }
    DbSet<CvTemplate> CvTemplates { get; }
    DbSet<SiteSetting> SiteSettings { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
