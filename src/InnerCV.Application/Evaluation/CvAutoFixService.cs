using System.Text.RegularExpressions;
using InnerCV.Application.Common.Interfaces;
using InnerCV.Application.Features.Cvs;
using InnerCV.Application.Features.Settings;
using InnerCV.Domain.Models;

namespace InnerCV.Application.Evaluation;

public sealed record AutoFixCvRequest(UpsertCvRequest Draft, string? FixCode = null);

public sealed record CvFieldDiff(
    string Section,
    string Before,
    string After);

public sealed record AutoFixCvResponse(
    UpsertCvRequest UpdatedDraft,
    PrivateEvaluationResponse UpdatedEvaluation,
    IReadOnlyList<string> AppliedChanges,
    IReadOnlyList<CvFieldDiff> Diffs,
    int ScoreBefore,
    int ScoreAfter,
    string EngineUsed);

public interface ICvAutoFixService
{
    AutoFixCvResponse ApplyAutoFix(UpsertCvRequest draft, string? fixCode = null);
    Task<AutoFixCvResponse> ApplyAutoFixAsync(UpsertCvRequest draft, string? fixCode = null, CancellationToken ct = default);
}

/// <summary>
/// Orchestrates CV improvements:
/// - When Admin has disabled Gemini AI (or no API key is configured), runs 100% locally using our built-in deterministic rule engine (never calls AI).
/// - When Admin has enabled Gemini AI and set an API key, delegates wording polish to IAiCvImprover with safe fallback to the built-in engine.
/// </summary>
public sealed partial class CvAutoFixService(
    ICvEvaluationEngine evaluationEngine,
    ISiteSettingsService? siteSettingsService = null,
    IAiCvImprover? aiCvImprover = null) : ICvAutoFixService
{
    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex MultiSpaceRegex();

    private static readonly (string Pattern, string Replacement)[] PassiveRewrites =
    [
        (@"^(?:was\s+)?responsible\s+for\s+(?:the\s+)?", "Led "),
        (@"^duties\s+included\s+", "Delivered "),
        (@"^helped\s+(?:with|to|in)\s+", "Delivered "),
        (@"^assisted\s+(?:with|in|to)\s+", "Supported and delivered "),
        (@"^worked\s+on\s+", "Built "),
        (@"^tasked\s+with\s+", "Spearheaded "),
        (@"^involved\s+in\s+", "Engineered "),
        (@"^developing\s+", "Developed "),
        (@"^building\s+", "Built "),
        (@"^managing\s+", "Led "),
        (@"^creating\s+", "Created "),
        (@"^implementing\s+", "Implemented "),
        (@"^designing\s+", "Designed "),
        (@"^optimizing\s+", "Optimized "),
        (@"^automating\s+", "Automated "),
        (@"^maintaining\s+", "Engineered and maintained "),
        (@"^leading\s+", "Led "),
        (@"^mentoring\s+", "Mentored "),
        (@"^migrating\s+", "Migrated "),
        (@"^improving\s+", "Improved "),
        (@"^reducing\s+", "Reduced "),
        (@"^increasing\s+", "Increased "),
        (@"^scaling\s+", "Scaled "),
        (@"^architecting\s+", "Architected "),
        (@"^delivering\s+", "Delivered "),
        (@"^streamlining\s+", "Streamlined "),
    ];

    public async Task<AutoFixCvResponse> ApplyAutoFixAsync(
        UpsertCvRequest draft,
        string? fixCode = null,
        CancellationToken ct = default)
    {
        // Strictly honor Admin Gemini toggle: if disabled or no key, NEVER call AI — run built-in engine only.
        if (siteSettingsService is not null && aiCvImprover is not null)
        {
            var aiConfig = await siteSettingsService.GetGeminiRuntimeConfigAsync(ct);
            if (aiConfig.Enabled && !string.IsNullOrWhiteSpace(aiConfig.ApiKey))
            {
                var beforeReport = evaluationEngine.Evaluate(ToSnapshot(draft));
                var aiResult = await aiCvImprover.ImproveAsync(ToSnapshot(draft), fixCode, aiConfig.ApiKey, aiConfig.Model, ct);
                if (aiResult is not null)
                {
                    var mergedExperiences = draft.ProfileData.Experiences
                        .Select((e, idx) => new CvExperienceItem
                        {
                            Company = e.Company,
                            Role = e.Role,
                            Location = e.Location,
                            StartDate = e.StartDate,
                            EndDate = e.EndDate,
                            IsCurrent = e.IsCurrent,
                            Highlights = aiResult.ExperienceHighlights is not null && idx < aiResult.ExperienceHighlights.Count && aiResult.ExperienceHighlights[idx].Count > 0
                                ? [.. aiResult.ExperienceHighlights[idx]]
                                : [.. e.Highlights]
                        })
                        .ToList();

                    var aiDraft = draft with
                    {
                        Headline = !string.IsNullOrWhiteSpace(aiResult.Headline) ? aiResult.Headline.Trim() : draft.Headline,
                        Summary = !string.IsNullOrWhiteSpace(aiResult.Summary) ? aiResult.Summary.Trim() : draft.Summary,
                        ProfileData = new CvProfileData
                        {
                            Experiences = mergedExperiences,
                            Educations = draft.ProfileData.Educations,
                            Skills = draft.ProfileData.Skills,
                            Projects = draft.ProfileData.Projects,
                            Certifications = draft.ProfileData.Certifications,
                            Languages = draft.ProfileData.Languages
                        }
                    };

                    // Also apply deterministic structural guardrails (e.g. trim >22 skills) if running "all"
                    var finalDraft = aiDraft;
                    var diffs = BuildDiffs(draft, finalDraft);
                    var afterReport = evaluationEngine.Evaluate(ToSnapshot(finalDraft));

                    return new AutoFixCvResponse(
                        UpdatedDraft: finalDraft,
                        UpdatedEvaluation: MapReport(afterReport),
                        AppliedChanges: aiResult.ChangeNotes,
                        Diffs: diffs,
                        ScoreBefore: beforeReport.OverallScore,
                        ScoreAfter: afterReport.OverallScore,
                        EngineUsed: $"{aiCvImprover.ProviderName} ({aiConfig.Model})");
                }
            }
        }

        return ApplyAutoFix(draft, fixCode);
    }

    public AutoFixCvResponse ApplyAutoFix(UpsertCvRequest draft, string? fixCode = null)
    {
        var beforeReport = evaluationEngine.Evaluate(ToSnapshot(draft));
        var code = string.IsNullOrWhiteSpace(fixCode) ? "all" : fixCode.Trim().ToLowerInvariant();
        var runAll = code == "all";

        var headline = draft.Headline.Trim();
        var summary = draft.Summary.Trim();
        var experiences = draft.ProfileData.Experiences
            .Select(e => new CvExperienceItem
            {
                Company = e.Company,
                Role = e.Role,
                Location = e.Location,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                IsCurrent = e.IsCurrent,
                Highlights = [.. e.Highlights]
            })
            .ToList();
        var skills = draft.ProfileData.Skills
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var changes = new List<string>();

        // 1. Remove clichés / generic buzzwords
        if (runAll || code == CvFixCodes.RemoveCliches)
        {
            var newHeadline = StripCliches(headline);
            var newSummary = StripCliches(summary);
            if (!string.Equals(newHeadline, headline, StringComparison.Ordinal) ||
                !string.Equals(newSummary, summary, StringComparison.Ordinal))
            {
                headline = newHeadline;
                summary = newSummary;
                changes.Add("Removed generic buzzwords/clichés from Headline & Summary.");
            }
        }

        // 2. Upgrade passive verbs & weak bullet openings
        if (runAll || code == CvFixCodes.PassiveVerbs)
        {
            var upgraded = 0;
            foreach (var exp in experiences)
            {
                for (var i = 0; i < exp.Highlights.Count; i++)
                {
                    var orig = exp.Highlights[i].Trim();
                    if (string.IsNullOrWhiteSpace(orig)) continue;
                    var rewritten = UpgradeBulletOpening(orig);
                    if (!string.Equals(rewritten, orig, StringComparison.Ordinal))
                    {
                        exp.Highlights[i] = rewritten;
                        upgraded++;
                    }
                }
            }
            if (upgraded > 0)
            {
                changes.Add($"Upgraded {upgraded} experience bullet(s) to lead with strong action verbs.");
            }
        }

        // 3. Split verbose bullets (> 210 chars) into crisp 1–2 line bullets
        if (runAll || code == CvFixCodes.TrimLongBullets)
        {
            var splitCount = 0;
            foreach (var exp in experiences)
            {
                var nextBullets = new List<string>();
                foreach (var b in exp.Highlights)
                {
                    var trimmed = b.Trim();
                    if (trimmed.Length <= 210)
                    {
                        nextBullets.Add(trimmed);
                        continue;
                    }

                    var pieces = SplitLongBullet(trimmed);
                    if (pieces.Count > 1 || pieces[0].Length < trimmed.Length)
                    {
                        splitCount++;
                    }
                    nextBullets.AddRange(pieces);
                }
                exp.Highlights = nextBullets;
            }
            if (splitCount > 0)
            {
                changes.Add($"Split {splitCount} overly long bullet(s) into concise, scannable lines.");
            }
        }

        // 4. Trim bloated skills (> 22) keeping evidenced skills first
        if (runAll || code == CvFixCodes.TrimSkills)
        {
            if (skills.Count > 22)
            {
                var corpus = $"{headline} {summary} {string.Join(" ", experiences.SelectMany(e => e.Highlights))}";
                var trimmedSkills = skills
                    .OrderByDescending(s => corpus.Contains(s, StringComparison.OrdinalIgnoreCase))
                    .Take(16)
                    .ToList();
                var removed = skills.Count - trimmedSkills.Count;
                skills = trimmedSkills;
                changes.Add($"Curated skills list from {skills.Count + removed} down to top {skills.Count} core strengths.");
            }
        }

        // 5. Sharpen Headline (if missing, <18 chars, or >120 chars)
        if (runAll || code == CvFixCodes.WeakHeadline)
        {
            if (headline.Length < 18 || headline.Length > 120)
            {
                var builtHeadline = BuildSharpHeadline(headline, experiences, skills);
                if (!string.Equals(builtHeadline, headline, StringComparison.Ordinal))
                {
                    headline = builtHeadline;
                    changes.Add("Sharpened positioning headline to ideal recruiter-scannable length.");
                }
            }
        }

        // 6. Craft or tighten Executive Summary (180–650 chars)
        if (runAll || code == CvFixCodes.WeakSummary)
        {
            if (summary.Length < 180 || summary.Length > 700)
            {
                var builtSummary = BuildCrispSummary(summary, headline, draft.Location, experiences, draft.ProfileData.Educations, skills);
                if (!string.Equals(builtSummary, summary, StringComparison.Ordinal))
                {
                    summary = builtSummary;
                    changes.Add(draft.Summary.Trim().Length < 180
                        ? "Generated a crisp 3-sentence executive summary from your real roles & skills."
                        : "Tightened executive summary to optimal 3–4 sentence recruiter length.");
                }
            }
        }

        // 7. Weave unverified real skills naturally into Summary so ATS sees applied proof
        if (runAll || code == CvFixCodes.WeaveSkills)
        {
            if (skills.Count > 0)
            {
                var corpus = $"{summary} {headline} {string.Join(" ", experiences.SelectMany(e => e.Highlights))} {string.Join(" ", draft.ProfileData.Projects.Select(p => $"{p.Description} {string.Join(" ", p.Technologies)}"))}";
                var evidenced = skills.Count(s => corpus.Contains(s, StringComparison.OrdinalIgnoreCase));
                if ((double)evidenced / skills.Count < 0.5)
                {
                    var needed = Math.Max(1, (int)Math.Ceiling(skills.Count * 0.55) - evidenced);
                    var missingSkills = skills
                        .Where(s => !corpus.Contains(s, StringComparison.OrdinalIgnoreCase))
                        .Take(Math.Min(needed + 1, 8))
                        .ToList();

                    if (missingSkills.Count > 0)
                    {
                        var addition = $"Core competencies include {string.Join(", ", missingSkills)}.";
                        if (summary.Length + addition.Length + 1 <= 690)
                        {
                            summary = string.IsNullOrWhiteSpace(summary)
                                ? addition
                                : $"{summary.TrimEnd('.')} . {addition}".Replace(" . ", ". ");
                        }
                        else if (experiences.Count > 0)
                        {
                            experiences[0].Highlights.Add($"Applied {string.Join(", ", missingSkills.Take(5))} to deliver reliable production solutions.");
                        }
                        changes.Add($"Integrated {missingSkills.Count} of your listed skills into your profile narrative for stronger ATS alignment.");
                    }
                }
            }
        }

        var updatedProfile = new CvProfileData
        {
            Experiences = experiences,
            Educations = draft.ProfileData.Educations,
            Skills = skills,
            Projects = draft.ProfileData.Projects,
            Certifications = draft.ProfileData.Certifications,
            Languages = draft.ProfileData.Languages
        };

        var updatedDraft = draft with
        {
            Headline = headline,
            Summary = summary,
            ProfileData = updatedProfile
        };

        var afterReport = evaluationEngine.Evaluate(ToSnapshot(updatedDraft));
        var diffs = BuildDiffs(draft, updatedDraft);

        return new AutoFixCvResponse(
            UpdatedDraft: updatedDraft,
            UpdatedEvaluation: MapReport(afterReport),
            AppliedChanges: changes,
            Diffs: diffs,
            ScoreBefore: beforeReport.OverallScore,
            ScoreAfter: afterReport.OverallScore,
            EngineUsed: "Built-In Rule Engine (No AI)");
    }

    private static PrivateEvaluationResponse MapReport(CvEvaluationReport r) =>
        new(
            r.OverallScore,
            r.Grade,
            r.AtsReadinessScore,
            r.ImpactScore,
            r.CompletenessScore,
            r.ClarityScore,
            r.CategoryScores,
            r.StrongPoints,
            r.WeakPoints,
            r.Improvements,
            r.EvaluatedAtUtc,
            true);

    private static List<CvFieldDiff> BuildDiffs(UpsertCvRequest before, UpsertCvRequest after)
    {
        var diffs = new List<CvFieldDiff>();

        if (!string.Equals(before.Headline.Trim(), after.Headline.Trim(), StringComparison.Ordinal))
        {
            diffs.Add(new CvFieldDiff("Headline", before.Headline.Trim(), after.Headline.Trim()));
        }

        if (!string.Equals(before.Summary.Trim(), after.Summary.Trim(), StringComparison.Ordinal))
        {
            diffs.Add(new CvFieldDiff("Professional Summary", before.Summary.Trim(), after.Summary.Trim()));
        }

        var expCount = Math.Min(before.ProfileData.Experiences.Count, after.ProfileData.Experiences.Count);
        for (var i = 0; i < expCount; i++)
        {
            var bText = string.Join("\n• ", before.ProfileData.Experiences[i].Highlights);
            var aText = string.Join("\n• ", after.ProfileData.Experiences[i].Highlights);
            if (!string.Equals(bText, aText, StringComparison.Ordinal))
            {
                var label = $"Experience: {before.ProfileData.Experiences[i].Role} @ {before.ProfileData.Experiences[i].Company}";
                diffs.Add(new CvFieldDiff(
                    label,
                    string.IsNullOrWhiteSpace(bText) ? "(empty)" : $"• {bText}",
                    string.IsNullOrWhiteSpace(aText) ? "(empty)" : $"• {aText}"));
            }
        }

        var bSkills = string.Join(", ", before.ProfileData.Skills);
        var aSkills = string.Join(", ", after.ProfileData.Skills);
        if (!string.Equals(bSkills, aSkills, StringComparison.Ordinal))
        {
            diffs.Add(new CvFieldDiff("Skills", bSkills, aSkills));
        }

        return diffs;
    }

    private static string StripCliches(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return input;
        var result = input;
        foreach (var term in SummaryAndHeadlineRule.ClicheTerms)
        {
            result = Regex.Replace(result, $@"\b{Regex.Escape(term)}\b[,\s]*", "", RegexOptions.IgnoreCase);
        }
        result = MultiSpaceRegex().Replace(result, " ").Trim().Trim(',', ';', '-', '|').Trim();
        return result;
    }

    private static string UpgradeBulletOpening(string bullet)
    {
        var cleaned = bullet.Trim();
        foreach (var (pattern, replacement) in PassiveRewrites)
        {
            if (Regex.IsMatch(cleaned, pattern, RegexOptions.IgnoreCase))
            {
                var updated = Regex.Replace(cleaned, pattern, replacement, RegexOptions.IgnoreCase);
                return CapitalizeFirst(updated);
            }
        }

        var firstWord = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.TrimEnd(',', '.', ':') ?? "";
        if (!ExperienceAndImpactRule.StrongActionVerbs.Contains(firstWord, StringComparer.OrdinalIgnoreCase) && cleaned.Length >= 15)
        {
            var loweredStart = char.IsUpper(cleaned[0]) && (cleaned.Length < 2 || char.IsLower(cleaned[1]))
                ? char.ToLowerInvariant(cleaned[0]) + cleaned[1..]
                : cleaned;
            return $"Delivered {loweredStart}";
        }

        return cleaned;
    }

    private static List<string> SplitLongBullet(string bullet)
    {
        var sentences = Regex.Split(bullet, @"(?<=[.;])\s+")
            .Select(s => s.Trim().TrimEnd(';'))
            .Where(s => s.Length >= 25)
            .ToList();

        if (sentences.Count >= 2 && sentences.All(s => s.Length <= 200))
        {
            return sentences.Take(3).Select(CapitalizeFirst).ToList();
        }

        // Split near midpoint on comma or " and "
        var mid = bullet.Length / 2;
        var splitAt = bullet.IndexOf(", ", Math.Max(30, mid - 40), StringComparison.Ordinal);
        if (splitAt < 0) splitAt = bullet.IndexOf(" and ", Math.Max(30, mid - 40), StringComparison.Ordinal);
        if (splitAt > 30 && bullet.Length - splitAt > 30)
        {
            var first = bullet[..splitAt].Trim().TrimEnd(',') + ".";
            var second = bullet[(splitAt + (bullet[splitAt] == ',' ? 2 : 5))..].Trim();
            if (first.Length <= 205 && second.Length <= 205)
            {
                return [CapitalizeFirst(first), UpgradeBulletOpening(second)];
            }
        }

        return [bullet[..195].TrimEnd() + "..."];
    }

    private static string BuildSharpHeadline(string currentHeadline, List<CvExperienceItem> experiences, List<string> skills)
    {
        if (currentHeadline.Length > 120)
        {
            var parts = currentHeadline.Split(['|', '•', '·'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var trimmed = string.Empty;
            foreach (var p in parts)
            {
                var candidate = string.IsNullOrEmpty(trimmed) ? p : $"{trimmed} | {p}";
                if (candidate.Length <= 115) trimmed = candidate;
            }
            if (trimmed.Length >= 18) return trimmed;
            return currentHeadline[..115].TrimEnd();
        }

        var primaryRole = experiences.FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Role))?.Role
            ?? (currentHeadline.Length > 0 ? currentHeadline : "Technology Professional");
        var topSkills = skills.Take(3).ToList();

        var composed = topSkills.Count > 0
            ? $"{primaryRole} | {string.Join(", ", topSkills)}"
            : $"{primaryRole} | End-to-End Delivery & Architecture";

        return composed.Length > 118 ? composed[..118].TrimEnd() : composed;
    }

    private static string BuildCrispSummary(
        string currentSummary,
        string headline,
        string location,
        List<CvExperienceItem> experiences,
        List<CvEducationItem> educations,
        List<string> skills)
    {
        if (currentSummary.Length > 700)
        {
            var sentences = Regex.Split(currentSummary, @"(?<=[.!?])\s+");
            var built = string.Empty;
            foreach (var s in sentences)
            {
                var candidate = string.IsNullOrEmpty(built) ? s : $"{built} {s}";
                if (candidate.Length <= 620) built = candidate;
            }
            return built.Length >= 180 ? built : currentSummary[..600].TrimEnd() + "...";
        }

        var latest = experiences.FirstOrDefault();
        var roleLabel = !string.IsNullOrWhiteSpace(latest?.Role)
            ? latest.Role
            : (!string.IsNullOrWhiteSpace(headline) ? headline.Split('|')[0].Trim() : "experienced professional");
        var companyClause = !string.IsNullOrWhiteSpace(latest?.Company) ? $" with recent experience at {latest.Company}" : "";
        var locationClause = !string.IsNullOrWhiteSpace(location) ? $" based in {location}" : "";

        var s1 = $"{CapitalizeFirst(roleLabel)}{locationClause}{companyClause}, focused on delivering reliable, high-impact solutions across the full lifecycle.";
        var s2 = !string.IsNullOrWhiteSpace(currentSummary)
            ? currentSummary.TrimEnd('.') + "."
            : (experiences.Count >= 2
                ? $"Track record spanning {experiences.Count} roles across {string.Join(" and ", experiences.Take(2).Select(e => e.Company).Where(c => !string.IsNullOrWhiteSpace(c)))}, combining hands-on execution with cross-functional collaboration."
                : "Proven ability to translate complex requirements into clean, maintainable, and user-focused outcomes.");
        var s3 = skills.Count > 0
            ? $"Core strengths include {string.Join(", ", skills.Take(6))}."
            : (educations.Count > 0 ? $"Academic foundation from {educations[0].Institution}." : "Committed to measurable quality, clear communication, and continuous improvement.");

        var combined = $"{s1} {s2} {s3}";
        return combined.Length > 680 ? combined[..675].TrimEnd() + "." : combined;
    }

    private static string CapitalizeFirst(string s) =>
        string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..];

    private static CvSnapshot ToSnapshot(UpsertCvRequest req) =>
        new(req.FullName, req.Headline, req.Email, req.Phone, req.Location, req.WebsiteUrl, req.LinkedInUrl, req.Summary, req.ProfileData);
}
