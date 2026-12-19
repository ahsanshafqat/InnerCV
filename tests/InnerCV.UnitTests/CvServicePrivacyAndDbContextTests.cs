using InnerCV.Application.Common.Exceptions;
using InnerCV.Application.Common.Interfaces;
using InnerCV.Application.Evaluation;
using InnerCV.Application.Features.Cvs;
using InnerCV.Application.Features.Settings;
using InnerCV.Domain.Constants;
using InnerCV.Domain.Entities;
using InnerCV.Domain.Enums;
using InnerCV.Domain.Models;
using InnerCV.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InnerCV.UnitTests;

public sealed class CvServicePrivacyAndDbContextTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;

    public CvServicePrivacyAndDbContextTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        _db.CvTemplates.Add(new CvTemplate
        {
            Key = "executive-classic",
            Name = "Executive Classic",
            IsEnabled = true,
            IsDefault = true,
            SortOrder = 1
        });
        _db.SaveChanges();
    }

    private sealed class StubLinkedInProvider : ILinkedInProfileProvider
    {
        public Task<LinkedInImportResult> ImportAsync(string linkedInUrl, string? rawProfileText, CancellationToken cancellationToken = default) =>
            Task.FromResult(new LinkedInImportResult(
                "Stub", linkedInUrl, "Jane Smith", "Staff Engineer", "jane@example.com", "", "London", "", "https://media.licdn.com/dms/image/sample-photo.jpg", "Experienced engineer.", new CvProfileData(), null));

        public Task<LinkedInImportResult> ImportFromPdfAsync(Stream pdfStream, string? linkedInUrl, CancellationToken cancellationToken = default) =>
            ImportAsync(linkedInUrl ?? "https://www.linkedin.com/in/jane-smith", null, cancellationToken);
    }

    private CvService CreateService() =>
        new(_db, new StubLinkedInProvider(), new CvEvaluationEngine([
            new ContactAndCompletenessRule(),
            new SummaryAndHeadlineRule(),
            new ExperienceAndImpactRule(),
            new SkillsAndAtsKeywordsRule(),
            new EducationAndCredentialsRule(),
            new ClarityAndFormattingRule()
        ]));

    [Fact]
    public async Task PublicCvEndpoint_NeverExposesPrivateRating_AndOwnerRatingIsProtected()
    {
        var owner = new User { Email = "owner@innercv.com", FullName = "Owner", PasswordHash = "hash", Role = UserRole.User };
        var intruder = new User { Email = "other@innercv.com", FullName = "Other", PasswordHash = "hash", Role = UserRole.User };
        _db.Users.AddRange(owner, intruder);
        await _db.SaveChangesAsync();

        var svc = CreateService();
        var created = await svc.CreateAsync(owner.Id, new UpsertCvRequest(
            Title: "My Engineer CV",
            TemplateKey: "executive-classic",
            IsPublic: true,
            LinkedInUrl: "https://www.linkedin.com/in/owner",
            FullName: "Owner Name",
            Headline: "Senior .NET Engineer",
            Email: "owner@innercv.com",
            Phone: "+44 7700 900001",
            Location: "London, UK",
            WebsiteUrl: "",
            Summary: "Building scalable cloud APIs.",
            ProfileData: new CvProfileData { Skills = ["C#", ".NET 10", "React"] },
            PhotoUrl: "https://media.licdn.com/dms/image/owner-photo.jpg"));

        // Owner receives private evaluation
        Assert.True(created.PrivateEvaluation.IsPrivateOnly);
        Assert.InRange(created.PrivateEvaluation.OverallScore, 0, 100);

        // Another user cannot access owner's private CV detail/rating
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            svc.GetOwnedByIdAsync(created.Id, intruder.Id, isAdmin: false));

        // Public CV payload exposes strictly public CV data (no evaluation property exists on PublicCvResponse)
        var publicCv = await svc.GetPublicBySlugAsync(created.PublicSlug);
        Assert.Equal("Owner Name", publicCv.FullName);
        Assert.Equal("https://media.licdn.com/dms/image/owner-photo.jpg", publicCv.PhotoUrl);
        Assert.Null(typeof(PublicCvResponse).GetProperty("PrivateEvaluation"));
        Assert.Null(typeof(PublicCvResponse).GetProperty("OverallScore"));

        // Owner can upload/save a new picture directly to DB; intruder is blocked
        const string uploadedDataUrl = "data:image/jpeg;base64,/9j/4AAQSkZJRgABAQAAAQABAAD/";
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            svc.UpdatePhotoAsync(created.Id, intruder.Id, isAdmin: false, uploadedDataUrl));

        var savedPhoto = await svc.UpdatePhotoAsync(created.Id, owner.Id, isAdmin: false, uploadedDataUrl);
        Assert.Equal(uploadedDataUrl, savedPhoto);

        var reloadedPublic = await svc.GetPublicBySlugAsync(created.PublicSlug);
        Assert.Equal(uploadedDataUrl, reloadedPublic.PhotoUrl);
    }

    [Fact]
    public async Task AdminSiteSettings_UpdatesGlobalTheme_AndRejectsUnknownTheme()
    {
        var settingsSvc = new SiteSettingsService(_db);

        var updated = await settingsSvc.UpdateThemeSettingsAsync(
            new UpdateSiteThemeRequest("indigo-executive", AllowUserThemeOverride: false, SiteName: "InnerCV Pro"),
            "admin@innercv.com");

        Assert.Equal("indigo-executive", updated.ActiveTheme);
        Assert.False(updated.AllowUserThemeOverride);
        Assert.Equal("InnerCV Pro", updated.SiteName);

        await Assert.ThrowsAsync<ValidationAppException>(() =>
            settingsSvc.UpdateThemeSettingsAsync(new UpdateSiteThemeRequest("nonexistent-theme", true), "admin@innercv.com"));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
