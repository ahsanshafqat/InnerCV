using InnerCV.Application.Common.Interfaces;
using InnerCV.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InnerCV.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<CvDocument> CvDocuments => Set<CvDocument>();
    public DbSet<CvEvaluation> CvEvaluations => Set<CvEvaluation>();
    public DbSet<CvTemplate> CvTemplates => Set<CvTemplate>();
    public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.Email).HasMaxLength(256).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.PasswordHash).IsRequired();
            entity.Property(x => x.PreferredTheme).HasMaxLength(64);
        });

        modelBuilder.Entity<CvDocument>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.PublicSlug).IsUnique();
            entity.HasIndex(x => x.UserId);
            entity.Property(x => x.PublicSlug).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.TemplateKey).HasMaxLength(64).IsRequired();
            entity.Property(x => x.LinkedInUrl).HasMaxLength(500);
            entity.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Headline).HasMaxLength(300);
            entity.Property(x => x.Email).HasMaxLength(256);
            entity.Property(x => x.Phone).HasMaxLength(64);
            entity.Property(x => x.Location).HasMaxLength(160);
            entity.Property(x => x.WebsiteUrl).HasMaxLength(500);
            entity.Property(x => x.Summary).HasMaxLength(4000);
            entity.Property(x => x.ProfileDataJson).IsRequired();

            entity.HasOne(x => x.User)
                .WithMany(u => u.CvDocuments)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CvEvaluation>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.CvDocumentId, x.EvaluatedAtUtc });
            entity.Property(x => x.Grade).HasMaxLength(8).IsRequired();
            entity.Property(x => x.CategoryScoresJson).IsRequired();
            entity.Property(x => x.StrongPointsJson).IsRequired();
            entity.Property(x => x.WeakPointsJson).IsRequired();
            entity.Property(x => x.ImprovementsJson).IsRequired();

            entity.HasOne(x => x.CvDocument)
                .WithMany(c => c.Evaluations)
                .HasForeignKey(x => x.CvDocumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CvTemplate>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Key).IsUnique();
            entity.Property(x => x.Key).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(400);
            entity.Property(x => x.AccentColor).HasMaxLength(32).IsRequired();
        });

        modelBuilder.Entity<SiteSetting>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Key).IsUnique();
            entity.Property(x => x.Key).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Value).HasMaxLength(500).IsRequired();
            entity.Property(x => x.UpdatedByEmail).HasMaxLength(256);
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = now;
                entry.Entity.UpdatedAtUtc = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
