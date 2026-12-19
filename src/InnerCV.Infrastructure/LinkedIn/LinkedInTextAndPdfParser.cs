using System.Text.RegularExpressions;
using InnerCV.Domain.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace InnerCV.Infrastructure.LinkedIn;

public sealed record ParsedLinkedInDocument(
    string FullName,
    string Headline,
    string Email,
    string Phone,
    string Location,
    string WebsiteUrl,
    string? LinkedInUrl,
    string Summary,
    CvProfileData ProfileData);

/// <summary>
/// Parses both:
/// 1. Official LinkedIn 'Save to PDF' exports (2-column PDF layout separated by X-coordinates via PdfPig).
/// 2. Full LinkedIn web page copy-paste (Ctrl+A / Ctrl+C, automatically deduplicating accessibility lines & UI chrome).
/// </summary>
public static partial class LinkedInTextAndPdfParser
{
    [GeneratedRegex(@"[a-zA-Z0-9._%+\-]+@[a-zA-Z0-9.\-]+\.[a-zA-Z]{2,}")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(\+?\d[\d\s\-()]{8,}\d)")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"(?:https?:\/\/)?(?:www\.)?linkedin\.com\/in\/[a-zA-Z0-9\-_%]+", RegexOptions.IgnoreCase)]
    private static partial Regex LinkedInUrlRegex();

    [GeneratedRegex(@"\b(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Sept|Oct|Nov|Dec|January|February|March|April|June|July|August|September|October|November|December)?\s*(?:19|20)\d{2}\s*[-–—]\s*(?:Present|(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Sept|Oct|Nov|Dec|January|February|March|April|June|July|August|September|October|November|December)?\s*(?:19|20)\d{2})", RegexOptions.IgnoreCase)]
    private static partial Regex DateRangeRegex();

    [GeneratedRegex(@"\(\s*(?:(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Sept|Oct|Nov|Dec|January|February|March|April|June|July|August|September|October|November|December)\s+)?((?:19|20)\d{2})\s*[-–—]\s*(?:(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Sept|Oct|Nov|Dec|January|February|March|April|June|July|August|September|October|November|December)\s+)?((?:19|20)\d{2}|Present)\s*\)", RegexOptions.IgnoreCase)]
    private static partial Regex ParenDateRangeRegex();

    private static readonly HashSet<string> LinkedInUiNoise = new(StringComparer.OrdinalIgnoreCase)
    {
        "Home", "My Network", "Jobs", "Messaging", "Notifications", "Me", "For Business",
        "Connect", "Message", "More", "Follow", "Open to", "Add profile section", "Enhance profile",
        "Resources", "Analytics", "Activity", "Posts", "Comments", "Videos", "Images", "Interests",
        "People also viewed", "People you may know", "Show more", "Show less", "...see more", "see more",
        "Contact info", "Private to you", "Page 1 of 1", "Page 1 of 2", "Page 2 of 2", "Page 1 of 3", "Page 2 of 3", "Page 3 of 3"
    };

    public static ParsedLinkedInDocument ParseLinkedInPdf(Stream pdfStream, string? fallbackUrl)
    {
        using var pdf = PdfDocument.Open(pdfStream);
        var sidebarLines = new List<string>();
        var mainLines = new List<string>();

        foreach (var page in pdf.GetPages())
        {
            var words = page.GetWords().ToList();
            if (words.Count == 0) continue;

            // Official LinkedIn Save-to-PDF uses a left sidebar (~0..205pt) and main column (~210..595pt) on A4/Letter (~595-612pt wide).
            var splitX = page.Width * 0.34;
            var leftWords = words.Where(w => w.BoundingBox.Left < splitX).ToList();
            var rightWords = words.Where(w => w.BoundingBox.Left >= splitX).ToList();

            // Check if this is actually a 2-column LinkedIn PDF (both left and right columns have meaningful words)
            var isTwoColumn = leftWords.Count >= 5 && rightWords.Count >= 10;
            if (isTwoColumn)
            {
                sidebarLines.AddRange(GroupWordsIntoLines(leftWords));
                mainLines.AddRange(GroupWordsIntoLines(rightWords));
            }
            else
            {
                mainLines.AddRange(GroupWordsIntoLines(words));
            }
        }

        // Clean page footer noise like "Page 1 of 2"
        sidebarLines = sidebarLines.Where(l => !Regex.IsMatch(l, @"^Page \d+ of \d+$", RegexOptions.IgnoreCase)).ToList();
        mainLines = mainLines.Where(l => !string.IsNullOrWhiteSpace(l) && !Regex.IsMatch(l, @"^Page \d+ of \d+$", RegexOptions.IgnoreCase)).ToList();

        // Parse Left Sidebar (Contact, Top Skills, Languages, Certifications, Honors-Awards)
        var sidebarSections = SplitIntoSections(sidebarLines);
        var sidebarAll = string.Join("\n", sidebarLines);

        var email = EmailRegex().Match(sidebarAll) is { Success: true } em
            ? em.Value
            : EmailRegex().Match(string.Join("\n", mainLines)) is { Success: true } em2 ? em2.Value : string.Empty;

        var phone = PhoneRegex().Match(sidebarAll) is { Success: true } ph
            ? ph.Value.Trim()
            : string.Empty;

        // Rejoin LinkedIn URLs wrapped across two narrow sidebar lines (e.g., "linkedin.com/in/name-\n123")
        var unwrappedSidebar = Regex.Replace(sidebarAll, @"-\s*\n\s*", "-");
        var urlMatch = LinkedInUrlRegex().Match(unwrappedSidebar);
        var linkedInUrl = urlMatch.Success
            ? (urlMatch.Value.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? urlMatch.Value : $"https://{urlMatch.Value}")
            : fallbackUrl;

        var skills = ExtractListItems(sidebarSections.GetValueOrDefault("skills"));
        var languages = ExtractListItems(sidebarSections.GetValueOrDefault("languages"));
        var certs = (sidebarSections.GetValueOrDefault("certifications") ?? [])
            .Select(line => new CvCertificationItem { Name = line, Issuer = "", Year = "" })
            .ToList();

        // Parse Right Main Column (Name, Headline, Location, Summary, Experience, Education)
        var mainSections = SplitIntoSections(mainLines);
        var headerLines = mainSections.GetValueOrDefault("header") ?? [];

        var fullName = headerLines.FirstOrDefault() ?? "LinkedIn User";
        var location = headerLines.Count >= 3 ? headerLines[^1] : string.Empty;
        var headline = headerLines.Count >= 2
            ? string.Join(" ", headerLines.Skip(1).Take(Math.Max(1, headerLines.Count - (string.IsNullOrWhiteSpace(location) ? 1 : 2))))
            : string.Empty;

        var summary = string.Join(" ", mainSections.GetValueOrDefault("summary") ?? []);
        var experiences = ParseExperienceBlock(mainSections.GetValueOrDefault("experience") ?? []);
        var educations = ParseEducationBlock(mainSections.GetValueOrDefault("education") ?? []);

        if (skills.Count == 0 && mainSections.TryGetValue("skills", out var mainSkills))
            skills = ExtractListItems(mainSkills);
        if (languages.Count == 0 && mainSections.TryGetValue("languages", out var mainLangs))
            languages = ExtractListItems(mainLangs);
        if (certs.Count == 0 && mainSections.TryGetValue("certifications", out var mainCerts))
            certs = mainCerts.Select(c => new CvCertificationItem { Name = c }).ToList();

        return new ParsedLinkedInDocument(
            FullName: fullName,
            Headline: headline,
            Email: email,
            Phone: phone,
            Location: location,
            WebsiteUrl: string.Empty,
            LinkedInUrl: linkedInUrl,
            Summary: summary.Length > 2000 ? summary[..2000] : summary,
            ProfileData: new CvProfileData
            {
                Experiences = experiences,
                Educations = educations,
                Skills = skills,
                Projects = [],
                Certifications = certs,
                Languages = languages
            });
    }

    public static ParsedLinkedInDocument ParsePastedText(string rawText, string? fallbackUrl, string fallbackName)
    {
        var rawLines = rawText
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        // LinkedIn web copy-paste often duplicates lines consecutively (accessibility hidden spans)
        var deduped = new List<string>();
        foreach (var line in rawLines)
        {
            if (LinkedInUiNoise.Contains(line)) continue;
            if (line.StartsWith("Show all ", StringComparison.OrdinalIgnoreCase)) continue;
            if (line.EndsWith(" followers", StringComparison.OrdinalIgnoreCase) || line.EndsWith(" connections", StringComparison.OrdinalIgnoreCase)) continue;
            if (deduped.Count > 0 && deduped[^1].Equals(line, StringComparison.OrdinalIgnoreCase)) continue;
            deduped.Add(line);
        }

        // Stop at LinkedIn footer recommendations ("People also viewed" / "More profiles for you")
        var cutIdx = deduped.FindIndex(l =>
            l.Equals("More profiles for you", StringComparison.OrdinalIgnoreCase) ||
            l.Equals("Explore collaborative articles", StringComparison.OrdinalIgnoreCase));
        if (cutIdx > 0) deduped = deduped.Take(cutIdx).ToList();

        var email = EmailRegex().Match(rawText) is { Success: true } em ? em.Value : string.Empty;
        var phone = PhoneRegex().Match(rawText) is { Success: true } ph ? ph.Value.Trim() : string.Empty;
        var urlMatch = LinkedInUrlRegex().Match(rawText);
        var linkedInUrl = urlMatch.Success
            ? (urlMatch.Value.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? urlMatch.Value : $"https://{urlMatch.Value}")
            : fallbackUrl;

        var sections = SplitIntoSections(deduped);
        var header = sections.GetValueOrDefault("header") ?? [];

        var fullName = header.FirstOrDefault(l => l.Length is >= 2 and <= 65 && !l.Contains('@') && !l.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            ?? fallbackName;

        var namePos = header.IndexOf(fullName);
        var headline = namePos >= 0 && namePos + 1 < header.Count ? header[namePos + 1] : string.Empty;
        var location = header.Skip(Math.Max(0, namePos + 2)).FirstOrDefault(l => l.Contains(',') && l.Length <= 80 && !l.Contains('@')) ?? string.Empty;

        var summary = string.Join(" ", sections.GetValueOrDefault("summary") ?? []);
        var experiences = ParseExperienceBlock(sections.GetValueOrDefault("experience") ?? []);
        var educations = ParseEducationBlock(sections.GetValueOrDefault("education") ?? []);
        var skills = ExtractListItems(sections.GetValueOrDefault("skills"));
        var languages = ExtractListItems(sections.GetValueOrDefault("languages"));
        var certs = (sections.GetValueOrDefault("certifications") ?? [])
            .Where(l => !l.StartsWith("Issued ", StringComparison.OrdinalIgnoreCase) && !l.StartsWith("Credential ID", StringComparison.OrdinalIgnoreCase))
            .Select(l => new CvCertificationItem { Name = l })
            .Take(12)
            .ToList();

        return new ParsedLinkedInDocument(
            FullName: fullName,
            Headline: headline,
            Email: email,
            Phone: phone,
            Location: location,
            WebsiteUrl: string.Empty,
            LinkedInUrl: linkedInUrl,
            Summary: summary.Length > 2000 ? summary[..2000] : summary,
            ProfileData: new CvProfileData
            {
                Experiences = experiences,
                Educations = educations,
                Skills = skills,
                Projects = [],
                Certifications = certs,
                Languages = languages
            });
    }

    private static List<string> GroupWordsIntoLines(List<Word> words)
    {
        // PDF Y grows upward, so sort top-to-bottom (descending Y), then left-to-right (ascending X)
        var sorted = words
            .OrderByDescending(w => Math.Round(w.BoundingBox.Bottom / 3.0) * 3.0)
            .ThenBy(w => w.BoundingBox.Left)
            .ToList();

        var lines = new List<string>();
        var currentLine = new List<Word>();
        double? lastY = null;

        foreach (var word in sorted)
        {
            var y = word.BoundingBox.Bottom;
            if (lastY is not null && Math.Abs(lastY.Value - y) > 4.5)
            {
                var joined = string.Join(" ", currentLine.OrderBy(w => w.BoundingBox.Left).Select(w => w.Text)).Trim();
                if (!string.IsNullOrWhiteSpace(joined)) lines.Add(joined);
                currentLine.Clear();
            }
            currentLine.Add(word);
            lastY = y;
        }

        if (currentLine.Count > 0)
        {
            var joined = string.Join(" ", currentLine.OrderBy(w => w.BoundingBox.Left).Select(w => w.Text)).Trim();
            if (!string.IsNullOrWhiteSpace(joined)) lines.Add(joined);
        }

        return lines;
    }

    private static Dictionary<string, List<string>> SplitIntoSections(List<string> lines)
    {
        var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["header"] = []
        };
        var current = "header";

        foreach (var line in lines)
        {
            var norm = line.TrimEnd(':').Trim().ToLowerInvariant();
            if (norm is "contact") { current = "contact"; Ensure(result, current); continue; }
            if (norm is "about" or "summary" or "profile") { current = "summary"; Ensure(result, current); continue; }
            if (norm is "experience" or "work experience" or "employment") { current = "experience"; Ensure(result, current); continue; }
            if (norm is "education" or "academic background") { current = "education"; Ensure(result, current); continue; }
            if (norm is "skills" or "top skills" or "technical skills") { current = "skills"; Ensure(result, current); continue; }
            if (norm is "certifications" or "licenses & certifications") { current = "certifications"; Ensure(result, current); continue; }
            if (norm is "languages") { current = "languages"; Ensure(result, current); continue; }
            if (norm is "projects") { current = "projects"; Ensure(result, current); continue; }
            if (norm is "honors-awards" or "honors & awards" or "publications" or "volunteering" or "recommendations")
            {
                current = norm;
                Ensure(result, current);
                continue;
            }

            result[current].Add(line);
        }

        return result;
    }

    private static void Ensure(Dictionary<string, List<string>> map, string key)
    {
        if (!map.ContainsKey(key)) map[key] = [];
    }

    private static List<CvExperienceItem> ParseExperienceBlock(List<string> lines)
    {
        var items = new List<CvExperienceItem>();
        if (lines.Count == 0) return items;

        // Identify lines containing date ranges (e.g. "Jan 2022 - Present (3 years)" or "May 2020 - Dec 2022 · 2 yrs")
        var dateIndices = new List<int>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (DateRangeRegex().IsMatch(lines[i]) && lines[i].Length < 90)
            {
                dateIndices.Add(i);
            }
        }

        if (dateIndices.Count == 0)
        {
            // Fallback simple parser ("Role at Company" or bullets)
            CvExperienceItem? cur = null;
            foreach (var line in lines)
            {
                if (line.StartsWith('-') || line.StartsWith('•') || line.StartsWith('*'))
                {
                    cur ??= new CvExperienceItem { Role = "Experience", Company = "" };
                    cur.Highlights.Add(line.TrimStart('-', '•', '*', ' '));
                }
                else if (line.Contains(" at ", StringComparison.OrdinalIgnoreCase))
                {
                    if (cur is not null) items.Add(cur);
                    var p = line.Split(" at ", 2, StringSplitOptions.TrimEntries);
                    cur = new CvExperienceItem { Role = p[0], Company = p.Length > 1 ? p[1] : "" };
                }
                else if (cur is null)
                {
                    cur = new CvExperienceItem { Role = line };
                }
                else
                {
                    cur.Highlights.Add(line);
                }
            }
            if (cur is not null) items.Add(cur);
            return items;
        }

        // For each date line, the 1–2 lines immediately before it are Company + Role (in LinkedIn PDF: Company then Role; in Web paste: Role then Company · Full-time)
        var lastCompany = string.Empty;
        for (var d = 0; d < dateIndices.Count; d++)
        {
            var dateIdx = dateIndices[d];
            var prevBoundary = d == 0 ? 0 : dateIndices[d - 1] + 1;
            var nextHeaderStart = d + 1 < dateIndices.Count ? Math.Max(dateIdx + 1, dateIndices[d + 1] - 2) : lines.Count;

            var preLines = new List<string>();
            for (var k = Math.Max(prevBoundary, dateIdx - 2); k < dateIdx; k++)
            {
                // Skip duration-only lines like "4 yrs 2 mos"
                if (Regex.IsMatch(lines[k], @"^\d+\s*(yr|year|mo|month)", RegexOptions.IgnoreCase)) continue;
                preLines.Add(lines[k]);
            }

            string company;
            string role;

            if (preLines.Count >= 2)
            {
                // Web copy-paste often has "Company · Full-time" on line 2
                if (preLines[1].Contains("·") || preLines[1].Contains("Full-time", StringComparison.OrdinalIgnoreCase) || preLines[1].Contains("Part-time", StringComparison.OrdinalIgnoreCase) || preLines[1].Contains("Contract", StringComparison.OrdinalIgnoreCase))
                {
                    role = preLines[0];
                    company = preLines[1].Split('·')[0].Trim();
                }
                else
                {
                    // Official LinkedIn PDF puts Company first, then Role
                    company = preLines[0];
                    role = preLines[1];
                }
                lastCompany = company;
            }
            else if (preLines.Count == 1)
            {
                role = preLines[0];
                company = lastCompany;
            }
            else
            {
                role = "Role";
                company = lastCompany;
            }

            var dateMatch = DateRangeRegex().Match(lines[dateIdx]);
            var dateParts = dateMatch.Value.Split(['-', '–', '—'], 2, StringSplitOptions.TrimEntries);
            var startDate = dateParts[0];
            var endDate = dateParts.Length > 1 ? dateParts[1] : string.Empty;
            var isCurrent = endDate.Contains("Present", StringComparison.OrdinalIgnoreCase);

            var location = string.Empty;
            var highlights = new List<string>();

            var bodyStart = dateIdx + 1;
            if (bodyStart < nextHeaderStart && lines[bodyStart].Length <= 65 && (lines[bodyStart].Contains(',') || lines[bodyStart].Contains("Remote", StringComparison.OrdinalIgnoreCase) || lines[bodyStart].Contains("Hybrid", StringComparison.OrdinalIgnoreCase) || lines[bodyStart].Contains("On-site", StringComparison.OrdinalIgnoreCase)))
            {
                location = lines[bodyStart];
                bodyStart++;
            }

            for (var b = bodyStart; b < nextHeaderStart; b++)
            {
                var text = lines[b].TrimStart('-', '•', '*', ' ');
                if (text.Length < 10) continue;
                if (text.StartsWith("Skills:", StringComparison.OrdinalIgnoreCase)) continue;
                highlights.Add(text);
            }

            items.Add(new CvExperienceItem
            {
                Company = company,
                Role = role,
                Location = location,
                StartDate = startDate,
                EndDate = endDate,
                IsCurrent = isCurrent,
                Highlights = highlights
            });
        }

        return items;
    }

    private static List<CvEducationItem> ParseEducationBlock(List<string> lines)
    {
        var items = new List<CvEducationItem>();
        if (lines.Count == 0) return items;

        CvEducationItem? current = null;

        foreach (var line in lines)
        {
            if (line.StartsWith("Grade:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("Activities and societies:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("Skills:", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // LinkedIn PDF format often puts: "Degree, Field · (2016 - 2020)" on the line right after Institution
            var parenDates = ParenDateRangeRegex().Match(line);
            if (parenDates.Success)
            {
                current ??= new CvEducationItem { Institution = "University" };
                var beforeDates = line[..parenDates.Index].Trim().TrimEnd('·', '-', ',', ' ');
                if (!string.IsNullOrWhiteSpace(beforeDates))
                {
                    var parts = beforeDates.Split(',', 2, StringSplitOptions.TrimEntries);
                    current.Degree = parts[0];
                    if (parts.Length > 1) current.FieldOfStudy = parts[1];
                }
                current.StartYear = parenDates.Groups[1].Value;
                current.EndYear = parenDates.Groups[2].Value;
                items.Add(current);
                current = null;
                continue;
            }

            // Standalone year range line (e.g., "2016 - 2020" or "Sep 2016 - Jun 2020")
            var dateMatch = DateRangeRegex().Match(line);
            if (dateMatch.Success && line.Length < 45)
            {
                current ??= new CvEducationItem { Institution = "University" };
                var parts = dateMatch.Value.Split(['-', '–', '—'], 2, StringSplitOptions.TrimEntries);
                current.StartYear = parts[0];
                current.EndYear = parts.Length > 1 ? parts[1] : "";
                items.Add(current);
                current = null;
                continue;
            }

            if (current is null)
            {
                current = new CvEducationItem { Institution = line };
            }
            else if (string.IsNullOrWhiteSpace(current.Degree))
            {
                var parts = line.Split(',', 2, StringSplitOptions.TrimEntries);
                current.Degree = parts[0];
                if (parts.Length > 1) current.FieldOfStudy = parts[1];
            }
            else
            {
                // New institution started before dates appeared
                items.Add(current);
                current = new CvEducationItem { Institution = line };
            }
        }

        if (current is not null) items.Add(current);
        return items;
    }

    private static List<string> ExtractListItems(List<string>? lines)
    {
        if (lines is null || lines.Count == 0) return [];
        return lines
            .SelectMany(l => l.Split([',', '|', '•', '·', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(s => s.Length is >= 2 and <= 45 && !s.StartsWith("Endorsed by", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(25)
            .ToList();
    }
}
