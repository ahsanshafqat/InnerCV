using System.Text.Json;
using InnerCV.Application.Common.Interfaces;
using InnerCV.Domain.Constants;
using InnerCV.Domain.Entities;
using InnerCV.Domain.Enums;
using InnerCV.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace InnerCV.Infrastructure.Persistence;

public static class DbSeeder
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task SeedAsync(
        AppDbContext db,
        IPasswordHasherService passwordHasher,
        ICvEvaluationEngine evaluationEngine,
        CancellationToken ct = default)
    {
        await db.Database.EnsureCreatedAsync(ct);

        // Seamless SQLite upgrade if an existing innercv.db was created before PhotoUrl was added
        if (db.Database.IsSqlite())
        {
            var conn = db.Database.GetDbConnection();
            var shouldClose = conn.State != System.Data.ConnectionState.Open;
            if (shouldClose) await conn.OpenAsync(ct);
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "PRAGMA table_info(CvDocuments);";
                var hasPhotoCol = false;
                using (var reader = await cmd.ExecuteReaderAsync(ct))
                {
                    while (await reader.ReadAsync(ct))
                    {
                        if (string.Equals(reader.GetString(1), "PhotoUrl", StringComparison.OrdinalIgnoreCase))
                        {
                            hasPhotoCol = true;
                            break;
                        }
                    }
                }
                if (!hasPhotoCol)
                {
                    using var alter = conn.CreateCommand();
                    alter.CommandText = "ALTER TABLE CvDocuments ADD COLUMN PhotoUrl TEXT NULL;";
                    await alter.ExecuteNonQueryAsync(ct);
                }
            }
            finally
            {
                if (shouldClose) await conn.CloseAsync();
            }
        }

        const string defaultDemoAvatar = "data:image/svg+xml;utf8,%3Csvg%20xmlns%3D%27http%3A%2F%2Fwww.w3.org%2F2000%2Fsvg%27%20viewBox%3D%270%200%20240%20240%27%3E%3Cdefs%3E%3ClinearGradient%20id%3D%27g%27%20x1%3D%270%27%20y1%3D%270%27%20x2%3D%271%27%20y2%3D%271%27%3E%3Cstop%20offset%3D%270%25%27%20stop-color%3D%27%230369a1%27%2F%3E%3Cstop%20offset%3D%27100%25%27%20stop-color%3D%27%230f172a%27%2F%3E%3C%2FlinearGradient%3E%3C%2Fdefs%3E%3Crect%20width%3D%27240%27%20height%3D%27240%27%20fill%3D%27url(%23g)%27%2F%3E%3Ccircle%20cx%3D%27120%27%20cy%3D%2792%27%20r%3D%2744%27%20fill%3D%27%23e0f2fe%27%2F%3E%3Cpath%20d%3D%27M46%20222c10-44%2036-68%2074-68s64%2024%2074%2068z%27%20fill%3D%27%23bae6fd%27%2F%3E%3C%2Fsvg%3E";

        var existingDemo = await db.CvDocuments.FirstOrDefaultAsync(c => c.PublicSlug == "alex-morgan-demo" && c.PhotoUrl == null, ct);
        if (existingDemo is not null)
        {
            existingDemo.PhotoUrl = defaultDemoAvatar;
            await db.SaveChangesAsync(ct);
        }

        // 1. Site Settings (Admin theme & AI configuration — Gemini disabled by default)
        var defaultSettings = new[]
        {
            new SiteSetting { Key = SiteSettingKeys.ActiveTheme, Value = ThemeIds.Default, UpdatedByEmail = "admin@innercv.com" },
            new SiteSetting { Key = SiteSettingKeys.AllowUserThemeOverride, Value = "true", UpdatedByEmail = "admin@innercv.com" },
            new SiteSetting { Key = SiteSettingKeys.SiteName, Value = "InnerCV", UpdatedByEmail = "admin@innercv.com" },
            new SiteSetting { Key = SiteSettingKeys.GeminiAiEnabled, Value = "false", UpdatedByEmail = "admin@innercv.com" },
            new SiteSetting { Key = SiteSettingKeys.GeminiModel, Value = "gemini-2.5-flash", UpdatedByEmail = "admin@innercv.com" }
        };

        var existingSettingKeys = await db.SiteSettings.Select(s => s.Key).ToListAsync(ct);
        var existingSettingSet = new HashSet<string>(existingSettingKeys, StringComparer.OrdinalIgnoreCase);
        var addedSettings = false;
        foreach (var setting in defaultSettings)
        {
            if (!existingSettingSet.Contains(setting.Key))
            {
                db.SiteSettings.Add(setting);
                addedSettings = true;
            }
        }
        if (addedSettings)
        {
            await db.SaveChangesAsync(ct);
        }

        // 2. CV Templates (idempotent upsert by Key so existing databases receive new templates automatically)
        var seedTemplates = new[]
        {
            new CvTemplate
            {
                Key = "executive-classic",
                Name = "Executive Classic",
                Description = "Timeless single-column layout tailored for senior roles and strict ATS scanners.",
                AccentColor = "#0f172a",
                IsEnabled = true,
                IsDefault = true,
                SortOrder = 1
            },
            new CvTemplate
            {
                Key = "modern-split",
                Name = "Modern Split",
                Description = "Two-column sidebar layout pairing skills & credentials alongside career timeline.",
                AccentColor = "#0284c7",
                IsEnabled = true,
                IsDefault = false,
                SortOrder = 2
            },
            new CvTemplate
            {
                Key = "navy-cascade",
                Name = "Navy Cascade",
                Description = "Deep navy (#00315C) left sidebar with framed section bands and crisp white career column.",
                AccentColor = "#00315c",
                IsEnabled = true,
                IsDefault = false,
                SortOrder = 3
            },
            new CvTemplate
            {
                Key = "navy-mirror",
                Name = "Navy Right Sidebar",
                Description = "Wide experience-first main column on the left with a deep navy right info & skills rail.",
                AccentColor = "#003d73",
                IsEnabled = true,
                IsDefault = false,
                SortOrder = 4
            },
            new CvTemplate
            {
                Key = "charcoal-mist",
                Name = "Charcoal & Mist",
                Description = "Bold charcoal (#373D48) full-width banner header over a soft mist-gray sidebar.",
                AccentColor = "#373d48",
                IsEnabled = true,
                IsDefault = false,
                SortOrder = 5
            },
            new CvTemplate
            {
                Key = "timeline-pro",
                Name = "Charcoal Timeline",
                Description = "Charcoal executive header paired with a vertical timeline rail and circular section icons.",
                AccentColor = "#373d48",
                IsEnabled = true,
                IsDefault = false,
                SortOrder = 6
            },
            new CvTemplate
            {
                Key = "chrono-navy",
                Name = "Chronological Rail",
                Description = "Royal navy (#002E58) layout with a clean left date column aligned beside each role & degree.",
                AccentColor = "#002e58",
                IsEnabled = true,
                IsDefault = false,
                SortOrder = 7
            },
            new CvTemplate
            {
                Key = "georgia-serif",
                Name = "Georgia Serif",
                Description = "Classic Georgia serif typography, refined charcoal ink, and balanced two-column skills.",
                AccentColor = "#252932",
                IsEnabled = true,
                IsDefault = false,
                SortOrder = 8
            },
            new CvTemplate
            {
                Key = "corporate-blue",
                Name = "Corporate Blue Split",
                Description = "Balanced 50/50 executive header with corporate blue (#003D73) section rules and skills grid.",
                AccentColor = "#003d73",
                IsEnabled = true,
                IsDefault = false,
                SortOrder = 9
            },
            new CvTemplate
            {
                Key = "minimal-editorial",
                Name = "Minimalist Editorial",
                Description = "Clean typographic hierarchy with generous whitespace for product, design & leadership.",
                AccentColor = "#0d9488",
                IsEnabled = true,
                IsDefault = false,
                SortOrder = 10
            },
            new CvTemplate
            {
                Key = "tech-grid",
                Name = "Tech Grid",
                Description = "Engineering-first structure spotlighting technical stack, projects, and measurable outcomes.",
                AccentColor = "#4338ca",
                IsEnabled = true,
                IsDefault = false,
                SortOrder = 11
            }
        };

        var existingKeys = await db.CvTemplates.Select(t => t.Key).ToListAsync(ct);
        var existingSet = new HashSet<string>(existingKeys, StringComparer.OrdinalIgnoreCase);
        var hasAnyDefault = await db.CvTemplates.AnyAsync(t => t.IsDefault, ct);

        var addedTemplates = false;
        foreach (var tpl in seedTemplates)
        {
            if (!existingSet.Contains(tpl.Key))
            {
                if (hasAnyDefault) tpl.IsDefault = false;
                db.CvTemplates.Add(tpl);
                addedTemplates = true;
            }
        }

        if (addedTemplates)
        {
            await db.SaveChangesAsync(ct);
        }

        // 3. Seed Admin & Demo User
        if (!await db.Users.AnyAsync(ct))
        {
            var admin = new User
            {
                FullName = "InnerCV Admin",
                Email = "admin@innercv.com",
                Role = UserRole.Admin
            };
            admin.PasswordHash = passwordHasher.HashPassword(admin, "Admin@12345");

            var demoUser = new User
            {
                FullName = "Alex Morgan",
                Email = "alex@innercv.com",
                Role = UserRole.User
            };
            demoUser.PasswordHash = passwordHasher.HashPassword(demoUser, "User@12345");

            db.Users.AddRange(admin, demoUser);
            await db.SaveChangesAsync(ct);

            // Seed a rich demo CV with a private evaluation
            var sampleProfile = new CvProfileData
            {
                Experiences =
                [
                    new CvExperienceItem
                    {
                        Company = "CloudPeak Technologies",
                        Role = "Lead Full-Stack Engineer",
                        Location = "London, UK",
                        StartDate = "Jan 2023",
                        EndDate = "Present",
                        IsCurrent = true,
                        Highlights =
                        [
                            "Architected a .NET 10 & React SaaS platform serving 140k+ monthly active users with 99.98% uptime.",
                            "Cut API P95 latency by 46% (580ms to 310ms) through EF Core query projection optimization and distributed caching.",
                            "Led a cross-functional team of 6 engineers, reducing release cycle time from 2 weeks to daily deployments."
                        ]
                    },
                    new CvExperienceItem
                    {
                        Company = "FinGrid Labs",
                        Role = "Senior Software Developer",
                        Location = "London, UK",
                        StartDate = "May 2020",
                        EndDate = "Dec 2022",
                        IsCurrent = false,
                        Highlights =
                        [
                            "Delivered real-time payments reconciliation dashboards in React & TypeScript processing £18M/month.",
                            "Automated end-to-end integration test suites, slashing production regressions by 62%."
                        ]
                    }
                ],
                Educations =
                [
                    new CvEducationItem
                    {
                        Institution = "Imperial College London",
                        Degree = "BEng",
                        FieldOfStudy = "Software Engineering",
                        StartYear = "2016",
                        EndYear = "2020"
                    }
                ],
                Skills = ["C#", ".NET 10", "ASP.NET Core", "EF Core", "React", "TypeScript", "Tailwind CSS", "PostgreSQL", "Docker", "Azure", "Redis", "System Design"],
                Projects =
                [
                    new CvProjectItem
                    {
                        Name = "TelemetryPulse",
                        Description = "Open-source .NET OpenTelemetry visualizer for distributed microservices.",
                        Url = "https://github.com/alexmorgan/telemetrypulse",
                        Technologies = [".NET 10", "React", "TypeScript"]
                    }
                ],
                Certifications =
                [
                    new CvCertificationItem { Name = "Microsoft Certified: Azure Solutions Architect Expert", Issuer = "Microsoft", Year = "2024" }
                ],
                Languages = ["English (Native)", "Spanish (Conversational)"]
            };

            var sampleCv = new CvDocument
            {
                UserId = demoUser.Id,
                PublicSlug = "alex-morgan-demo",
                Title = "Senior Full-Stack Engineer CV",
                TemplateKey = "modern-split",
                IsPublic = true,
                LinkedInUrl = "https://www.linkedin.com/in/alex-morgan-dev",
                FullName = "Alex Morgan",
                Headline = "Lead Full-Stack Engineer (.NET & React) | Cloud Architecture & High-Scale APIs",
                Email = "alex.morgan@example.com",
                Phone = "+44 7700 900421",
                Location = "London, United Kingdom",
                WebsiteUrl = "https://github.com/alexmorgan",
                PhotoUrl = "data:image/svg+xml;utf8,%3Csvg%20xmlns%3D%27http%3A%2F%2Fwww.w3.org%2F2000%2Fsvg%27%20viewBox%3D%270%200%20240%20240%27%3E%3Cdefs%3E%3ClinearGradient%20id%3D%27g%27%20x1%3D%270%27%20y1%3D%270%27%20x2%3D%271%27%20y2%3D%271%27%3E%3Cstop%20offset%3D%270%25%27%20stop-color%3D%27%230369a1%27%2F%3E%3Cstop%20offset%3D%27100%25%27%20stop-color%3D%27%230f172a%27%2F%3E%3C%2FlinearGradient%3E%3C%2Fdefs%3E%3Crect%20width%3D%27240%27%20height%3D%27240%27%20fill%3D%27url(%23g)%27%2F%3E%3Ccircle%20cx%3D%27120%27%20cy%3D%2792%27%20r%3D%2744%27%20fill%3D%27%23e0f2fe%27%2F%3E%3Cpath%20d%3D%27M46%20222c10-44%2036-68%2074-68s64%2024%2074%2068z%27%20fill%3D%27%23bae6fd%27%2F%3E%3C%2Fsvg%3E",
                Summary = "Full-stack engineer with 6+ years building resilient .NET and React platforms at scale. Proven track record reducing latency by 46%, leading engineering squads, and shipping clean, accessible TypeScript experiences."
            };
            sampleCv.ProfileDataJson = JsonSerializer.Serialize(sampleProfile, JsonOptions);

            var snapshot = new CvSnapshot(
                sampleCv.FullName, sampleCv.Headline, sampleCv.Email, sampleCv.Phone, sampleCv.Location,
                sampleCv.WebsiteUrl, sampleCv.LinkedInUrl, sampleCv.Summary, sampleProfile);
            var report = evaluationEngine.Evaluate(snapshot);

            sampleCv.Evaluations.Add(new CvEvaluation
            {
                CvDocumentId = sampleCv.Id,
                OverallScore = report.OverallScore,
                Grade = report.Grade,
                AtsReadinessScore = report.AtsReadinessScore,
                ImpactScore = report.ImpactScore,
                CompletenessScore = report.CompletenessScore,
                ClarityScore = report.ClarityScore,
                CategoryScoresJson = JsonSerializer.Serialize(report.CategoryScores, JsonOptions),
                StrongPointsJson = JsonSerializer.Serialize(report.StrongPoints, JsonOptions),
                WeakPointsJson = JsonSerializer.Serialize(report.WeakPoints, JsonOptions),
                ImprovementsJson = JsonSerializer.Serialize(report.Improvements, JsonOptions),
                EvaluatedAtUtc = report.EvaluatedAtUtc
            });

            db.CvDocuments.Add(sampleCv);
            await db.SaveChangesAsync(ct);
        }
    }
}
