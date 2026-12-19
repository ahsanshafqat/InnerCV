using InnerCV.Application.Common.Interfaces;
using InnerCV.Application.Evaluation;
using InnerCV.Application.Features.Cvs;
using InnerCV.Domain.Models;
using Xunit;

namespace InnerCV.UnitTests;

public sealed class CvEvaluationEngineTests
{
    private static CvEvaluationEngine CreateEngine() =>
        new([
            new ContactAndCompletenessRule(),
            new SummaryAndHeadlineRule(),
            new ExperienceAndImpactRule(),
            new SkillsAndAtsKeywordsRule(),
            new EducationAndCredentialsRule(),
            new ClarityAndFormattingRule()
        ]);

    [Fact]
    public void Evaluate_StrongQuantifiedCv_ProducesHighScoreAndStrongPoints()
    {
        var engine = CreateEngine();
        var snapshot = new CvSnapshot(
            FullName: "Alex Morgan",
            Headline: "Lead Full-Stack Engineer (.NET 10 & React) | Cloud Architecture",
            Email: "alex.morgan@example.com",
            Phone: "+44 7700 900421",
            Location: "London, UK",
            WebsiteUrl: "https://github.com/alexmorgan",
            LinkedInUrl: "https://www.linkedin.com/in/alex-morgan",
            Summary: "Full-stack engineer with 7+ years designing .NET 10 and React cloud systems for 150k+ monthly users. Reduced API P95 latency by 45% and led migrations across Azure and PostgreSQL with 99.98% uptime.",
            ProfileData: new CvProfileData
            {
                Experiences =
                [
                    new CvExperienceItem
                    {
                        Company = "CloudPeak",
                        Role = "Lead Engineer",
                        StartDate = "Jan 2023",
                        EndDate = "Present",
                        IsCurrent = true,
                        Highlights =
                        [
                            "Architected a .NET 10 and React platform serving 150k+ monthly users with 99.98% uptime.",
                            "Reduced API latency by 45% using EF Core projections and Redis caching.",
                            "Led a squad of 6 engineers, cutting release time by 60%."
                        ]
                    },
                    new CvExperienceItem
                    {
                        Company = "FinGrid",
                        Role = "Senior Developer",
                        StartDate = "May 2020",
                        EndDate = "Dec 2022",
                        Highlights =
                        [
                            "Built TypeScript dashboards processing £12M/month in transactions.",
                            "Automated Azure CI/CD pipelines, reducing deployment failures by 70%."
                        ]
                    }
                ],
                Educations = [new CvEducationItem { Institution = "Imperial College", Degree = "BEng", FieldOfStudy = "Software Engineering", StartYear = "2016", EndYear = "2020" }],
                Skills = ["C#", ".NET 10", "EF Core", "React", "TypeScript", "Azure", "Redis", "PostgreSQL", "Docker", "Tailwind CSS"],
                Projects = [new CvProjectItem { Name = "TelemetryPulse", Description = "Distributed tracing tool built with .NET 10 and React.", Technologies = [".NET 10", "React"] }],
                Certifications = [new CvCertificationItem { Name = "Azure Solutions Architect", Issuer = "Microsoft", Year = "2024" }]
            });

        var report = engine.Evaluate(snapshot);

        Assert.InRange(report.OverallScore, 85, 100);
        Assert.Contains(report.Grade, new[] { "A+", "A" });
        Assert.NotEmpty(report.StrongPoints);
        Assert.True(report.ImpactScore >= 80);
    }

    [Fact]
    public void Evaluate_WeakCvWithClichesAndNoMetrics_FlagsWeakPointsAndImprovements()
    {
        var engine = CreateEngine();
        var snapshot = new CvSnapshot(
            FullName: "Sam Doe",
            Headline: "Hardworking rockstar",
            Email: "",
            Phone: "",
            Location: "",
            WebsiteUrl: "",
            LinkedInUrl: null,
            Summary: "Hardworking team player.",
            ProfileData: new CvProfileData
            {
                Experiences =
                [
                    new CvExperienceItem
                    {
                        Company = "Acme",
                        Role = "Developer",
                        StartDate = "",
                        Highlights = ["Responsible for working on web apps."]
                    }
                ],
                Skills = ["HTML", "CSS"]
            });

        var report = engine.Evaluate(snapshot);

        Assert.True(report.OverallScore < 55);
        Assert.NotEmpty(report.WeakPoints);
        Assert.Contains(report.WeakPoints, w => w.Severity == "High");
        Assert.NotEmpty(report.Improvements);
        Assert.Contains(report.Improvements, i => !string.IsNullOrWhiteSpace(i.ExampleRewrite));
    }

    [Fact]
    public void Evaluate_SameSnapshotRepeatedly_ReturnsIdenticalDeterministicGradeAndScores()
    {
        var engine = CreateEngine();
        var snapshot = new CvSnapshot(
            FullName: "Jordan Lee",
            Headline: "Senior Backend Engineer (.NET & Cloud)",
            Email: "jordan@example.com",
            Phone: "+44 7700 900111",
            Location: "London, UK",
            WebsiteUrl: "",
            LinkedInUrl: "https://www.linkedin.com/in/jordan-lee",
            Summary: "Backend engineer with 6 years building scalable .NET APIs and distributed services across Azure and SQL.",
            ProfileData: new CvProfileData
            {
                Experiences =
                [
                    new CvExperienceItem
                    {
                        Company = "CloudCorp",
                        Role = "Senior Engineer",
                        StartDate = "Jan 2021",
                        EndDate = "Present",
                        IsCurrent = true,
                        Highlights = ["Reduced API latency by 35% using EF Core query projections."]
                    }
                ],
                Educations = [new CvEducationItem { Institution = "University of Bristol", Degree = "BSc", FieldOfStudy = "CS", StartYear = "2015", EndYear = "2019" }],
                Skills = ["C#", ".NET", "EF Core", "SQL", "Azure", "Docker", "Redis", "React"]
            });

        var first = engine.Evaluate(snapshot);
        for (var i = 0; i < 10; i++)
        {
            var next = engine.Evaluate(snapshot);
            Assert.Equal(first.OverallScore, next.OverallScore);
            Assert.Equal(first.Grade, next.Grade);
            Assert.Equal(first.AtsReadinessScore, next.AtsReadinessScore);
            Assert.Equal(first.ImpactScore, next.ImpactScore);
            Assert.Equal(first.CompletenessScore, next.CompletenessScore);
            Assert.Equal(first.ClarityScore, next.ClarityScore);
        }
    }

    [Fact]
    public void AutoFixService_PolishesWeakCv_AndIncreasesScoreDeterministically()
    {
        var engine = CreateEngine();
        var autoFix = new CvAutoFixService(engine);

        var weakDraft = new UpsertCvRequest(
            Title: "Draft CV",
            TemplateKey: "executive-classic",
            IsPublic: true,
            LinkedInUrl: "https://www.linkedin.com/in/sam-doe",
            FullName: "Sam Doe",
            Headline: "Hardworking rockstar",
            Email: "sam@example.com",
            Phone: "+44 7700 900123",
            Location: "London, UK",
            WebsiteUrl: "https://github.com/samdoe",
            Summary: "Hardworking team player.",
            ProfileData: new CvProfileData
            {
                Experiences =
                [
                    new CvExperienceItem
                    {
                        Company = "Acme Tech",
                        Role = "Senior .NET Engineer",
                        StartDate = "Jan 2021",
                        EndDate = "Present",
                        IsCurrent = true,
                        Highlights =
                        [
                            "Responsible for building web APIs and working on cloud services across the organization.",
                            "Worked on refactoring legacy database queries and helping with deployment automation across multiple environments, while also collaborating with product managers, designers, QA engineers, and support teams every single sprint to ensure customer issues were resolved quickly."
                        ]
                    }
                ],
                Educations = [new CvEducationItem { Institution = "University of Leeds", Degree = "BSc", FieldOfStudy = "CS", StartYear = "2016", EndYear = "2020" }],
                Skills = ["C#", ".NET 10", "ASP.NET Core", "EF Core", "React", "TypeScript", "SQL", "Azure", "Docker", "Redis"]
            });

        var result = autoFix.ApplyAutoFix(weakDraft, "all");

        Assert.NotEmpty(result.AppliedChanges);
        Assert.True(result.ScoreAfter > result.ScoreBefore, $"Expected score increase: before={result.ScoreBefore}, after={result.ScoreAfter}");
        Assert.DoesNotContain("rockstar", result.UpdatedDraft.Headline, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("team player", result.UpdatedDraft.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(result.UpdatedDraft.ProfileData.Experiences[0].Highlights, h => h.StartsWith("Responsible for", StringComparison.OrdinalIgnoreCase));
        Assert.All(result.UpdatedDraft.ProfileData.Experiences[0].Highlights, h => Assert.True(h.Length <= 210));
        Assert.All(result.UpdatedEvaluation.WeakPoints, w => Assert.False(string.IsNullOrWhiteSpace(w.FixCode)));
    }
}
