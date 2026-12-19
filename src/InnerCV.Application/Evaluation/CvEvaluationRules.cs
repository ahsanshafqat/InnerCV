using System.Text.RegularExpressions;
using InnerCV.Application.Common.Interfaces;
using InnerCV.Domain.Models;

namespace InnerCV.Application.Evaluation;

public static class CvFixCodes
{
    public const string MissingEmail = "missing_email";
    public const string MissingPhone = "missing_phone";
    public const string MissingLocation = "missing_location";
    public const string MissingLinkedIn = "missing_linkedin";
    public const string MissingWebsite = "missing_website";
    public const string WeakHeadline = "weak_headline";
    public const string WeakSummary = "weak_summary";
    public const string RemoveCliches = "remove_cliches";
    public const string NoExperience = "no_experience";
    public const string SparseBullets = "sparse_bullets";
    public const string AddMetrics = "add_metrics";
    public const string PassiveVerbs = "passive_verbs";
    public const string AddSkills = "add_skills";
    public const string TrimSkills = "trim_skills";
    public const string WeaveSkills = "weave_skills";
    public const string AddEducation = "add_education";
    public const string AddCredentials = "add_credentials";
    public const string TrimLongBullets = "trim_long_bullets";
    public const string MissingDates = "missing_dates";
}

public sealed class ContactAndCompletenessRule : ICvEvaluationRule
{
    public string Category => "Contact & Profile Completeness";
    public int MaxScore => 15;

    public CvRuleEvaluationResult Evaluate(CvSnapshot snapshot)
    {
        // Base score only if there are bullets or a summary
        // (otherwise 0, not full 15 for a blank CV)
        var hasBullets = snapshot.ProfileData.Experiences
            .SelectMany(e => e.Highlights)
            .Any(h => !string.IsNullOrWhiteSpace(h));
        var score = hasBullets ? 15 : 0;
        var strong = new List<CvFeedbackPoint>();
        var weak = new List<CvFeedbackPoint>();
        var improvements = new List<CvImprovementSuggestion>();

        if (!string.IsNullOrWhiteSpace(snapshot.FullName)) score += 3;
        if (!string.IsNullOrWhiteSpace(snapshot.Email) && snapshot.Email.Contains('@')) score += 3;
        else
        {
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Missing professional email", Detail = "Recruiters and ATS systems expect a valid email address in the header.", Severity = "High", FixCode = CvFixCodes.MissingEmail });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "High", ActionTitle = "Add a clean professional email", Recommendation = "Include a firstname.lastname@domain.com email address at the top of your CV.", EstimatedScoreGain = 3, FixCode = CvFixCodes.MissingEmail });
        }

        if (!string.IsNullOrWhiteSpace(snapshot.Phone)) score += 2;
        else
        {
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "No phone number listed", Detail = "Adding a direct phone number speeds up recruiter outreach.", Severity = "Low", FixCode = CvFixCodes.MissingPhone });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "Low", ActionTitle = "Add direct phone number", Recommendation = "Include your country code and phone number (e.g., +44 7700 900123).", EstimatedScoreGain = 2, FixCode = CvFixCodes.MissingPhone });
        }

        if (!string.IsNullOrWhiteSpace(snapshot.Location)) score += 2;
        else
        {
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Location not specified", Detail = "Many ATS filters match candidates by city/country or time zone.", Severity = "Medium", FixCode = CvFixCodes.MissingLocation });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "Medium", ActionTitle = "Specify city and country", Recommendation = "Add City, Country (and Remote/Hybrid preference if relevant).", EstimatedScoreGain = 2, FixCode = CvFixCodes.MissingLocation });
        }

        if (!string.IsNullOrWhiteSpace(snapshot.LinkedInUrl)) score += 3;
        else
        {
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Missing LinkedIn URL", Detail = "Hiring managers frequently cross-check LinkedIn profiles.", Severity = "Medium", FixCode = CvFixCodes.MissingLinkedIn });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "Medium", ActionTitle = "Link your LinkedIn profile", Recommendation = "Include your customized linkedin.com/in/your-name URL.", EstimatedScoreGain = 3, FixCode = CvFixCodes.MissingLinkedIn });
        }

        if (!string.IsNullOrWhiteSpace(snapshot.WebsiteUrl)) score += 2;
        else
        {
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "Low", ActionTitle = "Add portfolio or GitHub link", Recommendation = "Link a portfolio, GitHub, or personal site to demonstrate real work.", EstimatedScoreGain = 2, FixCode = CvFixCodes.MissingWebsite });
        }

        if (score >= 13)
        {
            strong.Add(new CvFeedbackPoint { Category = Category, Title = "Complete, recruiter-ready contact header", Detail = "Your contact details and online links make it effortless for recruiters and ATS parsers to reach you.", Severity = "Low" });
        }

        return new CvRuleEvaluationResult(Category, Math.Min(score, MaxScore), MaxScore, $"{score}/{MaxScore} contact & header completeness", strong, weak, improvements);
    }
}

public sealed class SummaryAndHeadlineRule : ICvEvaluationRule
{
    public static readonly string[] ClicheTerms = ["hardworking", "team player", "go-getter", "guru", "ninja", "rockstar", "self-starter", "synergy"];

    public string Category => "Headline & Professional Summary";
    public int MaxScore => 15;

    public CvRuleEvaluationResult Evaluate(CvSnapshot snapshot)
    {
        // Base score only if there are bullets or a summary
        // (otherwise 0, not full 15 for a blank CV)
        var hasBullets = snapshot.ProfileData.Experiences
            .SelectMany(e => e.Highlights)
            .Any(h => !string.IsNullOrWhiteSpace(h));
        var score = hasBullets ? 15 : 0;
        var strong = new List<CvFeedbackPoint>();
        var weak = new List<CvFeedbackPoint>();
        var improvements = new List<CvImprovementSuggestion>();

        var headline = snapshot.Headline.Trim();
        var summary = snapshot.Summary.Trim();

        if (headline.Length is >= 18 and <= 120)
        {
            score += 5;
            strong.Add(new CvFeedbackPoint { Category = Category, Title = "Focused, scannable headline", Detail = "Your headline clearly states your target positioning within the ideal length.", Severity = "Low" });
        }
        else if (headline.Length > 0)
        {
            score += 2;
            weak.Add(new CvFeedbackPoint { Category = Category, Title = headline.Length < 18 ? "Headline is too generic/short" : "Headline is overly long", Detail = "Aim for 18–120 characters combining role title + core specialty.", Severity = "Medium", FixCode = CvFixCodes.WeakHeadline, CanAutoFix = true });
            improvements.Add(new CvImprovementSuggestion
            {
                Category = Category,
                Priority = "Medium",
                ActionTitle = "Sharpen your positioning headline",
                Recommendation = "Combine your target role, core domain, and primary strength in one crisp line.",
                ExampleRewrite = "Senior Full-Stack Engineer (.NET & React) | Cloud Architecture & High-Scale APIs",
                EstimatedScoreGain = 3,
                FixCode = CvFixCodes.WeakHeadline,
                CanAutoFix = true
            });
        }
        else
        {
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Missing professional headline", Detail = "Without a headline, recruiters spend extra seconds figuring out your target role.", Severity = "High", FixCode = CvFixCodes.WeakHeadline, CanAutoFix = true });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "High", ActionTitle = "Add a targeted headline", Recommendation = "Place a role-specific headline directly beneath your name.", EstimatedScoreGain = 5, FixCode = CvFixCodes.WeakHeadline, CanAutoFix = true });
        }

        if (summary.Length is >= 180 and <= 700)
        {
            score += 7;
            strong.Add(new CvFeedbackPoint { Category = Category, Title = "Well-proportioned executive summary", Detail = "Your summary provides enough context to hook recruiters without turning into a wall of text.", Severity = "Low" });
        }
        else if (summary.Length > 0)
        {
            score += 3;
            var issue = summary.Length < 180 ? "Summary is too brief" : "Summary is too long";
            weak.Add(new CvFeedbackPoint { Category = Category, Title = issue, Detail = $"Current summary is {summary.Length} characters. Optimal range is 180–650 characters (3–4 punchy sentences).", Severity = "Medium", FixCode = CvFixCodes.WeakSummary, CanAutoFix = true });
            improvements.Add(new CvImprovementSuggestion
            {
                Category = Category,
                Priority = "High",
                ActionTitle = "Tighten summary into a 3-sentence pitch",
                Recommendation = "Sentence 1: Years + domain focus. Sentence 2: Biggest measurable outcome. Sentence 3: Core technical/leadership strengths.",
                ExampleRewrite = "Full-stack engineer with 7+ years building resilient .NET & React platforms serving 250k+ monthly users. Reduced API latency by 42% and led cloud migrations with 99.98% uptime. Specializes in clean architecture, TypeScript UX, and mentoring cross-functional teams.",
                EstimatedScoreGain = 4,
                FixCode = CvFixCodes.WeakSummary,
                CanAutoFix = true
            });
        }
        else
        {
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Missing professional summary", Detail = "A concise summary sets context before recruiters scan your job history.", Severity = "High", FixCode = CvFixCodes.WeakSummary, CanAutoFix = true });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "High", ActionTitle = "Write a 3-sentence executive summary", Recommendation = "Summarize your experience level, signature achievements, and target role.", EstimatedScoreGain = 7, FixCode = CvFixCodes.WeakSummary, CanAutoFix = true });
        }

        var combined = $"{headline} {summary}".ToLowerInvariant();
        var foundCliches = ClicheTerms.Where(c => combined.Contains(c, StringComparison.OrdinalIgnoreCase)).ToList();
        if (foundCliches.Count == 0 && summary.Length > 0)
        {
            score += 3;
        }
        else if (foundCliches.Count > 0)
        {
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Generic buzzwords detected", Detail = $"Avoid vague clichés ({string.Join(", ", foundCliches)}) — replace them with verifiable outcomes.", Severity = "Medium", FixCode = CvFixCodes.RemoveCliches, CanAutoFix = true });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "Medium", ActionTitle = "Replace buzzwords with proof", Recommendation = $"Remove terms like '{foundCliches[0]}' and show concrete scope, scale, or metrics instead.", EstimatedScoreGain = 3, FixCode = CvFixCodes.RemoveCliches, CanAutoFix = true });
        }

        return new CvRuleEvaluationResult(Category, Math.Min(score, MaxScore), MaxScore, $"{score}/{MaxScore} positioning & summary clarity", strong, weak, improvements);
    }
}

public sealed partial class ExperienceAndImpactRule : ICvEvaluationRule
{
    public static readonly string[] StrongActionVerbs =
    [
        "architected", "built", "led", "designed", "delivered", "reduced", "increased", "scaled", "launched",
        "engineered", "optimized", "automated", "spearheaded", "mentored", "migrated", "streamlined",
        "accelerated", "improved", "drove", "implemented", "transformed", "developed", "created", "cut"
    ];

    public static readonly string[] PassivePhrases =
    [
        "responsible for", "duties included", "helped with", "worked on", "assisted in", "tasked with"
    ];

    [GeneratedRegex(@"(\d+([.,]\d+)?\s*(%|x|\+|k|m|b|ms|s|hrs?|hours?|days?|users?|customers?|engineers?|clients?|projects?)|[$£€]\s*\d+)", RegexOptions.IgnoreCase)]
    public static partial Regex MetricRegex();

    public string Category => "Experience Depth & Quantified Impact";
    public int MaxScore => 25;

    public CvRuleEvaluationResult Evaluate(CvSnapshot snapshot)
    {
        // Base score only if there are bullets or a summary
        // (otherwise 0, not full 15 for a blank CV)
        var hasBullets = snapshot.ProfileData.Experiences
            .SelectMany(e => e.Highlights)
            .Any(h => !string.IsNullOrWhiteSpace(h));
        var score = hasBullets ? 15 : 0;
        var strong = new List<CvFeedbackPoint>();
        var weak = new List<CvFeedbackPoint>();
        var improvements = new List<CvImprovementSuggestion>();

        var experiences = snapshot.ProfileData.Experiences;
        if (experiences.Count == 0)
        {
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "No work experience entries", Detail = "Experience is the highest-weighted section for both ATS and hiring managers.", Severity = "High", FixCode = CvFixCodes.NoExperience });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "High", ActionTitle = "Add your recent roles with impact bullets", Recommendation = "Include your last 2–4 roles with 3–5 achievement-focused bullets each.", EstimatedScoreGain = 20, FixCode = CvFixCodes.NoExperience });
            return new CvRuleEvaluationResult(Category, 0, MaxScore, "0/25 — no experience listed", strong, weak, improvements);
        }

        score += experiences.Count >= 2 ? 6 : 3;
        if (experiences.Count >= 2)
        {
            strong.Add(new CvFeedbackPoint { Category = Category, Title = "Clear career progression", Detail = $"Lists {experiences.Count} structured roles showing continuity and growth.", Severity = "Low" });
        }

        var allBullets = experiences.SelectMany(e => e.Highlights).Where(h => !string.IsNullOrWhiteSpace(h)).ToList();
        var avgBullets = experiences.Count > 0 ? (double)allBullets.Count / experiences.Count : 0;

        if (avgBullets >= 2.5)
        {
            score += 5;
        }
        else
        {
            score += allBullets.Count > 0 ? 2 : 0;
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Sparse role descriptions", Detail = $"Averaging {avgBullets:F1} bullet points per role. Top-scoring CVs provide 3–5 concise impact bullets per recent role.", Severity = "High", FixCode = CvFixCodes.SparseBullets });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "High", ActionTitle = "Expand each role to 3–5 outcome bullets", Recommendation = "Use the XYZ formula: Accomplished [X] as measured by [Y], by doing [Z].", EstimatedScoreGain = 5, FixCode = CvFixCodes.SparseBullets });
        }

        var quantifiedCount = allBullets.Count(b => MetricRegex().IsMatch(b));
        var metricRatio = allBullets.Count > 0 ? (double)quantifiedCount / allBullets.Count : 0;

        if (quantifiedCount >= 3 && metricRatio >= 0.4)
        {
            score += 9;
            strong.Add(new CvFeedbackPoint { Category = Category, Title = "Strong quantified impact metrics", Detail = $"{quantifiedCount} of {allBullets.Count} bullets include measurable numbers (%, $, latency, or scale), which dramatically boosts interview rates.", Severity = "Low" });
        }
        else if (quantifiedCount >= 1)
        {
            score += 5;
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Limited quantified achievements", Detail = $"Only {quantifiedCount} of {allBullets.Count} bullets include numbers. Recruiters scan for concrete results.", Severity = "High", FixCode = CvFixCodes.AddMetrics });
            improvements.Add(new CvImprovementSuggestion
            {
                Category = Category,
                Priority = "High",
                ActionTitle = "Add measurable numbers to at least half your bullets",
                Recommendation = "Quantify performance gains, revenue impact, cost savings, team size, or user volume.",
                ExampleRewrite = "Before: Improved API performance and reliability.  →  After: Cut P95 API latency by 48% (620ms → 320ms) for 120k daily active users via EF Core query projections and Redis caching.",
                EstimatedScoreGain = 5,
                FixCode = CvFixCodes.AddMetrics
            });
        }
        else
        {
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "No quantified results found", Detail = "Your experience bullets read like job duties rather than measurable business impact.", Severity = "High", FixCode = CvFixCodes.AddMetrics });
            improvements.Add(new CvImprovementSuggestion
            {
                Category = Category,
                Priority = "High",
                ActionTitle = "Turn duties into quantified achievements",
                Recommendation = "Add numbers (%, £/$, hours saved, throughput, users served) to your top 4 bullets.",
                ExampleRewrite = "Before: Built dashboards for operations team.  →  After: Engineered real-time React & .NET operations dashboard used by 85 staff, cutting weekly reporting time by 6 hours.",
                EstimatedScoreGain = 9,
                FixCode = CvFixCodes.AddMetrics
            });
        }

        var strongVerbCount = allBullets.Count(b =>
        {
            var firstWord = b.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.TrimEnd(',', '.', ':') ?? string.Empty;
            return StrongActionVerbs.Contains(firstWord, StringComparer.OrdinalIgnoreCase);
        });

        var passiveCount = allBullets.Count(b => PassivePhrases.Any(p => b.Contains(p, StringComparison.OrdinalIgnoreCase)));

        if (allBullets.Count > 0 && (double)strongVerbCount / allBullets.Count >= 0.5 && passiveCount == 0)
        {
            score += 5;
            strong.Add(new CvFeedbackPoint { Category = Category, Title = "Action-oriented leadership phrasing", Detail = "Bullets lead with decisive action verbs rather than passive duty statements.", Severity = "Low" });
        }
        else
        {
            score += passiveCount == 0 && strongVerbCount > 0 ? 3 : 1;
            if (passiveCount > 0)
            {
                weak.Add(new CvFeedbackPoint { Category = Category, Title = "Passive phrasing detected", Detail = $"{passiveCount} bullet(s) use weak openings like 'Responsible for' or 'Worked on'.", Severity = "Medium", FixCode = CvFixCodes.PassiveVerbs, CanAutoFix = true });
            }
            improvements.Add(new CvImprovementSuggestion
            {
                Category = Category,
                Priority = "Medium",
                ActionTitle = "Start bullets with strong action verbs",
                Recommendation = "Replace 'Responsible for / Helped with' with verbs like Architected, Led, Reduced, Scaled, Delivered, or Automated.",
                EstimatedScoreGain = 4,
                FixCode = CvFixCodes.PassiveVerbs,
                CanAutoFix = true
            });
        }

        return new CvRuleEvaluationResult(Category, Math.Min(score, MaxScore), MaxScore, $"{score}/{MaxScore} experience & measurable impact", strong, weak, improvements);
    }
}

public sealed class SkillsAndAtsKeywordsRule : ICvEvaluationRule
{
    public string Category => "Skills & ATS Keyword Alignment";
    public int MaxScore => 20;

    public CvRuleEvaluationResult Evaluate(CvSnapshot snapshot)
    {
        // Base score only if there are bullets or a summary
        // (otherwise 0, not full 15 for a blank CV)
        var hasBullets = snapshot.ProfileData.Experiences
            .SelectMany(e => e.Highlights)
            .Any(h => !string.IsNullOrWhiteSpace(h));
        var score = hasBullets ? 15 : 0;
        var strong = new List<CvFeedbackPoint>();
        var weak = new List<CvFeedbackPoint>();
        var improvements = new List<CvImprovementSuggestion>();

        var skills = snapshot.ProfileData.Skills
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (skills.Count is >= 8 and <= 22)
        {
            score += 11;
            strong.Add(new CvFeedbackPoint { Category = Category, Title = "Well-balanced ATS skill set", Detail = $"{skills.Count} focused skills give strong keyword coverage without looking cluttered.", Severity = "Low" });
        }
        else if (skills.Count is >= 4 and < 8)
        {
            score += 7;
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Skills section is a bit thin", Detail = $"Only {skills.Count} skills listed. Aim for 8–18 role-relevant hard skills and tools.", Severity = "Medium", FixCode = CvFixCodes.AddSkills });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "Medium", ActionTitle = "Add 4–8 targeted technical/domain skills", Recommendation = "Include core frameworks, cloud/tools, and domain competencies found in your target job descriptions.", EstimatedScoreGain = 4, FixCode = CvFixCodes.AddSkills });
        }
        else if (skills.Count > 22)
        {
            score += 8;
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Potential skill keyword stuffing", Detail = $"{skills.Count} skills listed can dilute your core strengths. Trim outdated or secondary skills to keep the top 12–18.", Severity = "Low", FixCode = CvFixCodes.TrimSkills, CanAutoFix = true });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "Low", ActionTitle = "Curate skills to top 12–18 strengths", Recommendation = "Remove older or peripheral tools so your signature stack stands out immediately.", EstimatedScoreGain = 3, FixCode = CvFixCodes.TrimSkills, CanAutoFix = true });
        }
        else
        {
            score += skills.Count > 0 ? 3 : 0;
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Critical ATS gap: too few skills", Detail = "ATS screening heavily scores explicit skill keywords.", Severity = "High", FixCode = CvFixCodes.AddSkills });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "High", ActionTitle = "Populate a dedicated skills section", Recommendation = "Add 8–16 core skills matching the roles you are targeting.", EstimatedScoreGain = 9, FixCode = CvFixCodes.AddSkills });
        }

        var bodyCorpus = string.Join(" ",
            snapshot.Summary,
            snapshot.Headline,
            string.Join(" ", snapshot.ProfileData.Experiences.SelectMany(e => e.Highlights)),
            string.Join(" ", snapshot.ProfileData.Projects.Select(p => $"{p.Description} {string.Join(" ", p.Technologies)}")));

        var evidencedCount = skills.Count(s => bodyCorpus.Contains(s, StringComparison.OrdinalIgnoreCase));
        var evidenceRatio = skills.Count > 0 ? (double)evidencedCount / skills.Count : 0;

        if (skills.Count > 0 && evidenceRatio >= 0.45)
        {
            score += 9;
            strong.Add(new CvFeedbackPoint { Category = Category, Title = "Skills backed by real experience", Detail = $"{evidencedCount} of {skills.Count} listed skills are actively demonstrated inside your experience or projects.", Severity = "Low" });
        }
        else if (skills.Count > 0)
        {
            score += 4;
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Unverified skills in experience", Detail = $"Only {evidencedCount} of {skills.Count} skills appear in your experience/projects. Recruiters look for proof of where you used each skill.", Severity = "Medium", FixCode = CvFixCodes.WeaveSkills, CanAutoFix = true });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "Medium", ActionTitle = "Weave top skills into experience bullets", Recommendation = "Mention your top 5–6 skills inside specific project/role outcomes so ATS and interviewers see applied proof.", EstimatedScoreGain = 5, FixCode = CvFixCodes.WeaveSkills, CanAutoFix = true });
        }

        return new CvRuleEvaluationResult(Category, Math.Min(score, MaxScore), MaxScore, $"{score}/{MaxScore} ATS keyword coverage & proof", strong, weak, improvements);
    }
}

public sealed class EducationAndCredentialsRule : ICvEvaluationRule
{
    public string Category => "Education, Projects & Credentials";
    public int MaxScore => 10;

    public CvRuleEvaluationResult Evaluate(CvSnapshot snapshot)
    {
        // Base score only if there are bullets or a summary
        // (otherwise 0, not full 15 for a blank CV)
        var hasBullets = snapshot.ProfileData.Experiences
            .SelectMany(e => e.Highlights)
            .Any(h => !string.IsNullOrWhiteSpace(h));
        var score = hasBullets ? 15 : 0;
        var strong = new List<CvFeedbackPoint>();
        var weak = new List<CvFeedbackPoint>();
        var improvements = new List<CvImprovementSuggestion>();

        if (snapshot.ProfileData.Educations.Count > 0)
        {
            score += 5;
        }
        else
        {
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Education section is empty", Detail = "Even self-taught professionals benefit from listing degrees, bootcamps, or relevant coursework.", Severity = "Low", FixCode = CvFixCodes.AddEducation });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "Low", ActionTitle = "Add education or formal training", Recommendation = "Include institution, degree/program, and graduation year.", EstimatedScoreGain = 5, FixCode = CvFixCodes.AddEducation });
        }

        if (snapshot.ProfileData.Projects.Count > 0) score += 3;
        if (snapshot.ProfileData.Certifications.Count > 0) score += 2;

        if (score >= 8)
        {
            strong.Add(new CvFeedbackPoint { Category = Category, Title = "Well-rounded credentials & proof of work", Detail = "Combining education with projects/certifications strengthens credibility.", Severity = "Low" });
        }
        else if (snapshot.ProfileData.Projects.Count == 0 && snapshot.ProfileData.Certifications.Count == 0)
        {
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "Low", ActionTitle = "Highlight 1–2 notable projects or certifications", Recommendation = "Add a flagship project or industry certification (e.g., AWS, Azure, PMP) to stand out.", EstimatedScoreGain = 5, FixCode = CvFixCodes.AddCredentials });
        }

        return new CvRuleEvaluationResult(Category, Math.Min(score, MaxScore), MaxScore, $"{score}/{MaxScore} education & supporting proof", strong, weak, improvements);
    }
}

public sealed class ClarityAndFormattingRule : ICvEvaluationRule
{
    public string Category => "Readability & Formatting Hygiene";
    public int MaxScore => 15;

    public CvRuleEvaluationResult Evaluate(CvSnapshot snapshot)
    {
          var score = hasBullets ? 15 : 0;
        var strong = new List<CvFeedbackPoint>();
        var weak = new List<CvFeedbackPoint>();
        var improvements = new List<CvImprovementSuggestion>();

        var bullets = snapshot.ProfileData.Experiences.SelectMany(e => e.Highlights).Where(h => !string.IsNullOrWhiteSpace(h)).ToList();
        var longBullets = bullets.Count(b => b.Length > 210);
        var tinyBullets = bullets.Count(b => b.Length < 25);

        if (longBullets > 0)
        {
            score -= Math.Min(6, longBullets * 2);
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Overly long experience bullets", Detail = $"{longBullets} bullet(s) exceed 210 characters and risk being skipped during a 6-second recruiter scan.", Severity = "Medium", FixCode = CvFixCodes.TrimLongBullets, CanAutoFix = true });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "Medium", ActionTitle = "Trim verbose bullets to 1–2 lines", Recommendation = "Keep each bullet under ~180 characters (one crisp outcome per line).", EstimatedScoreGain = 4, FixCode = CvFixCodes.TrimLongBullets, CanAutoFix = true });
        }

        if (tinyBullets > 0)
        {
            score -= Math.Min(4, tinyBullets * 2);
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Overly vague short bullets", Detail = $"{tinyBullets} bullet(s) are under 25 characters and lack meaningful context.", Severity = "Low", FixCode = CvFixCodes.SparseBullets });
        }

        var missingDates = snapshot.ProfileData.Experiences.Count(e => string.IsNullOrWhiteSpace(e.StartDate));
        if (missingDates > 0)
        {
            score -= Math.Min(5, missingDates * 2);
            weak.Add(new CvFeedbackPoint { Category = Category, Title = "Missing employment dates", Detail = $"{missingDates} role(s) are missing start dates, which causes ATS timeline parsing issues.", Severity = "Medium", FixCode = CvFixCodes.MissingDates });
            improvements.Add(new CvImprovementSuggestion { Category = Category, Priority = "Medium", ActionTitle = "Add consistent month/year dates", Recommendation = "Format dates consistently (e.g., Jan 2022 – Present) across all roles.", EstimatedScoreGain = 3, FixCode = CvFixCodes.MissingDates });
        }

        score = Math.Max(0, score);
        if (score >= 13 && bullets.Count > 0)
        {
            strong.Add(new CvFeedbackPoint { Category = Category, Title = "Crisp, ATS-scannable structure", Detail = "Bullet length and timeline formatting are clean and easy to skim in seconds.", Severity = "Low" });
        }

        return new CvRuleEvaluationResult(Category, score, MaxScore, $"{score}/{MaxScore} scannability & timeline hygiene", strong, weak, improvements);
    }
}
