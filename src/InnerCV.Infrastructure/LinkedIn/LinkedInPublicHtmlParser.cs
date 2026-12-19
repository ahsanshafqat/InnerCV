using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp;
using AngleSharp.Dom;
using InnerCV.Domain.Models;

namespace InnerCV.Infrastructure.LinkedIn;

public sealed record ParsedLinkedInHtml(
    bool HasRealData,
    string? FullName,
    string? Headline,
    string? Location,
    string? WebsiteUrl,
    string? PhotoUrl,
    string? Summary,
    CvProfileData ProfileData);

/// <summary>
/// Parses LinkedIn's public profile HTML (JSON-LD Person schema + DOM sections for Experience,
/// Education/University, Certifications, Projects, Languages, Summary, and Profile Photo).
/// </summary>
public static partial class LinkedInPublicHtmlParser
{
    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiWhitespaceRegex();

    [GeneratedRegex(@"https:\/\/media\.licdn\.com\/dms\/image\/[^""'\s<>]+", RegexOptions.IgnoreCase)]
    private static partial Regex LinkedInMediaImageRegex();

    public static async Task<ParsedLinkedInHtml> ParseAsync(string html, CancellationToken ct = default)
    {
        var context = BrowsingContext.New(Configuration.Default);
        var doc = await context.OpenAsync(req => req.Content(html), ct);

        // 1. Parse JSON-LD Person schema first (highly reliable for name, photo, location, summary, alumniOf, worksFor)
        string? ldName = null;
        string? ldLocation = null;
        string? ldPhoto = null;
        string? ldSummary = null;
        string? ldWebsite = null;
        var ldExperiences = new List<CvExperienceItem>();
        var ldEducations = new List<CvEducationItem>();
        var ldLanguages = new List<string>();

        foreach (var script in doc.QuerySelectorAll("script[type='application/ld+json']"))
        {
            var rawJson = script.TextContent?.Trim();
            if (string.IsNullOrWhiteSpace(rawJson)) continue;
            try
            {
                using var jsonDoc = JsonDocument.Parse(rawJson);
                var person = FindPersonElement(jsonDoc.RootElement);
                if (person is null) continue;

                ldName = ReadString(person.Value, "name") ?? ldName;
                ldSummary = ReadString(person.Value, "description") ?? ldSummary;

                if (person.Value.TryGetProperty("address", out var addr) && addr.ValueKind == JsonValueKind.Object)
                {
                    ldLocation = ReadString(addr, "addressLocality") ?? ReadString(addr, "addressRegion") ?? ldLocation;
                }

                if (person.Value.TryGetProperty("image", out var img))
                {
                    var imgUrl = img.ValueKind == JsonValueKind.String
                        ? img.GetString()
                        : img.ValueKind == JsonValueKind.Object
                            ? ReadString(img, "contentUrl") ?? ReadString(img, "url")
                            : null;
                    if (IsRealProfilePhoto(imgUrl)) ldPhoto = imgUrl;
                }

                // Extract job titles array paired with worksFor
                var jobTitles = new List<string>();
                if (person.Value.TryGetProperty("jobTitle", out var jt))
                {
                    if (jt.ValueKind == JsonValueKind.Array)
                        jobTitles.AddRange(jt.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!.Trim()));
                    else if (jt.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(jt.GetString()))
                        jobTitles.Add(jt.GetString()!.Trim());
                }

                if (person.Value.TryGetProperty("worksFor", out var wf) && wf.ValueKind == JsonValueKind.Array)
                {
                    var idx = 0;
                    foreach (var org in wf.EnumerateArray())
                    {
                        var company = ReadString(org, "name");
                        if (string.IsNullOrWhiteSpace(company)) { idx++; continue; }
                        var (start, end) = ReadOrgRoleDates(org);
                        var role = idx < jobTitles.Count ? jobTitles[idx] : "Team Member";
                        ldExperiences.Add(new CvExperienceItem
                        {
                            Company = company.Trim(),
                            Role = role,
                            StartDate = start,
                            EndDate = string.IsNullOrWhiteSpace(end) ? "Present" : end,
                            IsCurrent = string.IsNullOrWhiteSpace(end)
                        });
                        idx++;
                    }
                }

                if (person.Value.TryGetProperty("alumniOf", out var alumni) && alumni.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in alumni.EnumerateArray())
                    {
                        var type = ReadString(item, "@type") ?? string.Empty;
                        var name = ReadString(item, "name");
                        if (string.IsNullOrWhiteSpace(name)) continue;
                        var (start, end) = ReadOrgRoleDates(item);

                        if (type.Contains("Educational", StringComparison.OrdinalIgnoreCase))
                        {
                            ldEducations.Add(new CvEducationItem
                            {
                                Institution = name.Trim(),
                                StartYear = start,
                                EndYear = end
                            });
                        }
                        else if (type.Contains("Organization", StringComparison.OrdinalIgnoreCase))
                        {
                            if (!ldExperiences.Any(e => e.Company.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase)))
                            {
                                ldExperiences.Add(new CvExperienceItem
                                {
                                    Company = name.Trim(),
                                    Role = "Previous Role",
                                    StartDate = start,
                                    EndDate = end,
                                    IsCurrent = false
                                });
                            }
                        }
                    }
                }

                if (person.Value.TryGetProperty("knowsLanguage", out var langs) && langs.ValueKind == JsonValueKind.Array)
                {
                    foreach (var lang in langs.EnumerateArray())
                    {
                        var langName = lang.ValueKind == JsonValueKind.String
                            ? lang.GetString()
                            : ReadString(lang, "name");
                        if (!string.IsNullOrWhiteSpace(langName)) ldLanguages.Add(langName.Trim());
                    }
                }
            }
            catch
            {
                // ignore malformed JSON-LD blocks
            }
        }

        // 2. Parse HTML top card
        var htmlName = CleanText(doc.QuerySelector("h1.top-card-layout__title")?.TextContent);
        var htmlHeadline = CleanText(doc.QuerySelector("h2.top-card-layout__headline")?.TextContent);
        var htmlLocation = CleanText(
            doc.QuerySelector(".profile-info-subheader span")?.TextContent
            ?? doc.QuerySelector("h3.top-card-layout__first-subline")?.TextContent);

        // OpenGraph fallbacks
        var ogTitle = doc.QuerySelector("meta[property='og:title']")?.GetAttribute("content");
        if (string.IsNullOrWhiteSpace(htmlName) && !string.IsNullOrWhiteSpace(ogTitle))
        {
            var decoded = WebUtility.HtmlDecode(ogTitle).Replace("| LinkedIn", "", StringComparison.OrdinalIgnoreCase).Trim();
            var parts = decoded.Split(" - ", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 1 && !parts[0].Contains("Sign Up", StringComparison.OrdinalIgnoreCase) && !parts[0].Equals("LinkedIn", StringComparison.OrdinalIgnoreCase))
            {
                htmlName = parts[0];
                if (string.IsNullOrWhiteSpace(htmlHeadline) && parts.Length >= 2)
                {
                    htmlHeadline = string.Join(" — ", parts.Skip(1));
                }
            }
        }

        // Photo URL priority: JSON-LD -> Top card img -> og:image -> media.licdn.com match
        var photoUrl = ldPhoto;
        if (string.IsNullOrWhiteSpace(photoUrl))
        {
            var imgEl = doc.QuerySelector("img.top-card__profile-image, img.top-card-layout__entity-image");
            var candidate = imgEl?.GetAttribute("data-delayed-url") ?? imgEl?.GetAttribute("src");
            if (IsRealProfilePhoto(candidate)) photoUrl = candidate;
        }
        if (string.IsNullOrWhiteSpace(photoUrl))
        {
            var ogImg = doc.QuerySelector("meta[property='og:image']")?.GetAttribute("content");
            if (IsRealProfilePhoto(ogImg)) photoUrl = ogImg;
        }
        if (string.IsNullOrWhiteSpace(photoUrl))
        {
            var media = LinkedInMediaImageRegex().Match(html);
            if (media.Success)
            {
                var candidate = WebUtility.HtmlDecode(media.Value);
                if (IsRealProfilePhoto(candidate)) photoUrl = candidate;
            }
        }

        // Summary / About
        var summarySection = doc.QuerySelector("section[data-section='summary']");
        var htmlSummary = ExtractExpandableText(summarySection);

        // Websites
        var websiteAnchor = doc.QuerySelector("section[data-section='websites'] a[href]");
        var htmlWebsite = websiteAnchor?.GetAttribute("href");
        if (!string.IsNullOrWhiteSpace(htmlWebsite) && htmlWebsite.Contains("linkedin.com/redir", StringComparison.OrdinalIgnoreCase))
        {
            var urlParam = Regex.Match(htmlWebsite, @"[?&]url=([^&]+)");
            if (urlParam.Success) htmlWebsite = Uri.UnescapeDataString(urlParam.Groups[1].Value);
        }

        // 3. Experience section (both single roles and grouped multi-role companies)
        var htmlExperiences = ParseExperienceSection(doc);
        var experiences = htmlExperiences.Count > 0 ? htmlExperiences : ldExperiences;

        // 4. Education section (University, Degree, Field of Study, Years)
        var htmlEducations = ParseEducationSection(doc);
        var educations = htmlEducations.Count > 0 ? htmlEducations : ldEducations;

        // 5. Certifications, Projects, Languages
        var certifications = ParseCertificationsSection(doc);
        var projects = ParseProjectsSection(doc);
        var htmlLanguages = ParseLanguagesSection(doc);
        var languages = htmlLanguages.Count > 0 ? htmlLanguages : ldLanguages;

        // 6. Skills (extract if present in HTML; never invent fake ones)
        var skills = ParseSkillsSection(doc);

        var finalName = !string.IsNullOrWhiteSpace(htmlName) ? htmlName : ldName;
        var finalHeadline = !string.IsNullOrWhiteSpace(htmlHeadline) ? htmlHeadline : null;
        var finalLocation = !string.IsNullOrWhiteSpace(ldLocation) ? ldLocation : htmlLocation;
        var finalSummary = !string.IsNullOrWhiteSpace(htmlSummary) ? htmlSummary : ldSummary;
        var finalWebsite = !string.IsNullOrWhiteSpace(htmlWebsite) ? htmlWebsite : ldWebsite;

        var hasRealData =
            !string.IsNullOrWhiteSpace(finalName) &&
            (experiences.Count > 0 || educations.Count > 0 || !string.IsNullOrWhiteSpace(finalSummary) || !string.IsNullOrWhiteSpace(finalHeadline));

        return new ParsedLinkedInHtml(
            HasRealData: hasRealData,
            FullName: finalName,
            Headline: finalHeadline,
            Location: finalLocation,
            WebsiteUrl: finalWebsite,
            PhotoUrl: photoUrl,
            Summary: finalSummary,
            ProfileData: new CvProfileData
            {
                Experiences = experiences,
                Educations = educations,
                Skills = skills,
                Projects = projects,
                Certifications = certifications,
                Languages = languages
            });
    }

    private static List<CvExperienceItem> ParseExperienceSection(IDocument doc)
    {
        var results = new List<CvExperienceItem>();
        var expSection = doc.QuerySelector("section[data-section='experience'], section.experience");
        if (expSection is null) return results;

        var topItems = expSection.QuerySelectorAll("ul.experience__list > li");
        if (topItems.Length == 0)
        {
            topItems = expSection.QuerySelectorAll("li.experience-item, li.experience-group");
        }

        foreach (var li in topItems)
        {
            // Multi-role company group
            if (li.ClassList.Contains("experience-group") || li.QuerySelector("li.experience-group-position") is not null)
            {
                var company = CleanText(
                    li.QuerySelector(".experience-group-header__company, .experience-group-header h4, .experience-group-header a")?.TextContent) ?? string.Empty;

                var positions = li.QuerySelectorAll("li.experience-group-position, ul.experience-group__positions > li");
                foreach (var pos in positions)
                {
                    var role = CleanText(pos.QuerySelector(".experience-item__title, h3")?.TextContent) ?? string.Empty;
                    var (start, end, isCurrent) = ExtractDateRange(pos);
                    var loc = ExtractExperienceLocation(pos);
                    var bullets = SplitDescriptionToBullets(ExtractExpandableText(pos));

                    if (!string.IsNullOrWhiteSpace(role) || !string.IsNullOrWhiteSpace(company))
                    {
                        results.Add(new CvExperienceItem
                        {
                            Company = company,
                            Role = role,
                            Location = loc,
                            StartDate = start,
                            EndDate = end,
                            IsCurrent = isCurrent,
                            Highlights = bullets
                        });
                    }
                }
            }
            else
            {
                var role = CleanText(li.QuerySelector(".experience-item__title, h3")?.TextContent) ?? string.Empty;
                var company = CleanText(li.QuerySelector(".experience-item__subtitle, h4")?.TextContent) ?? string.Empty;
                var (start, end, isCurrent) = ExtractDateRange(li);
                var loc = ExtractExperienceLocation(li);
                var bullets = SplitDescriptionToBullets(ExtractExpandableText(li));

                if (!string.IsNullOrWhiteSpace(role) || !string.IsNullOrWhiteSpace(company))
                {
                    results.Add(new CvExperienceItem
                    {
                        Company = company,
                        Role = role,
                        Location = loc,
                        StartDate = start,
                        EndDate = end,
                        IsCurrent = isCurrent,
                        Highlights = bullets
                    });
                }
            }
        }

        return results;
    }

    private static List<CvEducationItem> ParseEducationSection(IDocument doc)
    {
        var results = new List<CvEducationItem>();
        var eduSection = doc.QuerySelector("section[data-section='educationsDetails'], section.education");
        if (eduSection is null) return results;

        var items = eduSection.QuerySelectorAll("li.education__list-item, ul.education__list > li");
        foreach (var li in items)
        {
            var institution = CleanText(li.QuerySelector("h3")?.TextContent) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(institution)) continue;

            var degree = string.Empty;
            var fieldOfStudy = string.Empty;

            var h4 = li.QuerySelector("h4");
            if (h4 is not null)
            {
                var spans = h4.QuerySelectorAll("span")
                    .Select(s => CleanText(s.TextContent))
                    .Where(t => !string.IsNullOrWhiteSpace(t) && t != "-")
                    .Cast<string>()
                    .ToList();

                if (spans.Count >= 2)
                {
                    degree = spans[0];
                    fieldOfStudy = string.Join(", ", spans.Skip(1));
                }
                else if (spans.Count == 1)
                {
                    degree = spans[0];
                }
                else
                {
                    var h4Text = CleanText(h4.TextContent);
                    if (!string.IsNullOrWhiteSpace(h4Text) && h4Text != "-")
                    {
                        var parts = h4Text.Split(',', 2, StringSplitOptions.TrimEntries);
                        degree = parts[0];
                        if (parts.Length > 1) fieldOfStudy = parts[1];
                    }
                }
            }

            var (startYear, endYear, _) = ExtractDateRange(li);

            results.Add(new CvEducationItem
            {
                Institution = institution,
                Degree = degree,
                FieldOfStudy = fieldOfStudy,
                StartYear = startYear,
                EndYear = endYear
            });
        }

        return results;
    }

    private static List<CvCertificationItem> ParseCertificationsSection(IDocument doc)
    {
        var results = new List<CvCertificationItem>();
        var section = doc.QuerySelector("section[data-section='certifications'], section.certifications");
        if (section is null) return results;

        foreach (var li in section.QuerySelectorAll("li.profile-section-card"))
        {
            var name = CleanText(li.QuerySelector("h3")?.TextContent) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name)) continue;
            var issuer = CleanText(li.QuerySelector("h4")?.TextContent) ?? string.Empty;
            var year = CleanText(li.QuerySelector("time")?.TextContent) ?? string.Empty;

            results.Add(new CvCertificationItem { Name = name, Issuer = issuer, Year = year });
        }

        return results;
    }

    private static List<CvProjectItem> ParseProjectsSection(IDocument doc)
    {
        var results = new List<CvProjectItem>();
        var section = doc.QuerySelector("section[data-section='projects'], section.projects");
        if (section is null) return results;

        foreach (var li in section.QuerySelectorAll("li.profile-section-card"))
        {
            var name = CleanText(li.QuerySelector("h3")?.TextContent) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name)) continue;
            var desc = ExtractExpandableText(li) ?? string.Empty;
            var url = li.QuerySelector("h3 a[href]")?.GetAttribute("href") ?? string.Empty;
            if (url.Contains("linkedin.com/redir", StringComparison.OrdinalIgnoreCase))
            {
                var m = Regex.Match(url, @"[?&]url=([^&]+)");
                if (m.Success) url = Uri.UnescapeDataString(m.Groups[1].Value);
            }

            results.Add(new CvProjectItem { Name = name, Description = desc, Url = url, Technologies = [] });
        }

        return results;
    }

    private static List<string> ParseLanguagesSection(IDocument doc)
    {
        var results = new List<string>();
        var section = doc.QuerySelector("section[data-section='languages'], section.languages");
        if (section is null) return results;

        foreach (var li in section.QuerySelectorAll("li.profile-section-card"))
        {
            var name = CleanText(li.QuerySelector("h3")?.TextContent);
            var level = CleanText(li.QuerySelector("h4")?.TextContent);
            if (!string.IsNullOrWhiteSpace(name))
            {
                results.Add(string.IsNullOrWhiteSpace(level) ? name : $"{name} ({level})");
            }
        }

        return results;
    }

    private static List<string> ParseSkillsSection(IDocument doc)
    {
        var section = doc.QuerySelector("section[data-section='skills'], section.skills");
        if (section is null) return [];

        return section.QuerySelectorAll("li, .pill, h3")
            .Select(el => CleanText(el.TextContent))
            .Where(t => !string.IsNullOrWhiteSpace(t) && t!.Length is >= 2 and <= 45)
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(25)
            .ToList();
    }

    private static (string Start, string End, bool IsCurrent) ExtractDateRange(IElement container)
    {
        var dateSpan = container.QuerySelector(".date-range");
        if (dateSpan is null) return ("", "", false);

        var times = dateSpan.QuerySelectorAll("time")
            .Select(t => CleanText(t.TextContent))
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Cast<string>()
            .ToList();

        var fullText = CleanText(dateSpan.TextContent) ?? string.Empty;
        var isCurrent = fullText.Contains("Present", StringComparison.OrdinalIgnoreCase);

        var start = times.Count >= 1 ? times[0] : string.Empty;
        var end = isCurrent ? "Present" : (times.Count >= 2 ? times[1] : string.Empty);
        return (start, end, isCurrent);
    }

    private static string ExtractExperienceLocation(IElement container)
    {
        foreach (var meta in container.QuerySelectorAll(".experience-item__meta-item, .experience-item__location"))
        {
            if (meta.QuerySelector(".date-range") is not null) continue;
            var text = CleanText(meta.TextContent);
            if (!string.IsNullOrWhiteSpace(text)) return text;
        }
        return string.Empty;
    }

    private static string? ExtractExpandableText(IElement? container)
    {
        if (container is null) return null;
        var el = container.QuerySelector(".show-more-less-text__text--more")
            ?? container.QuerySelector(".show-more-less-text__text--less")
            ?? container.QuerySelector(".core-section-container__content p");

        if (el is null) return null;

        // Convert <br> tags to newlines before reading text
        var rawHtml = el.InnerHtml;
        var withNewlines = Regex.Replace(rawHtml, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
        var withoutButtons = Regex.Replace(withNewlines, @"<button[\s\S]*?</button>", "", RegexOptions.IgnoreCase);
        var plain = Regex.Replace(withoutButtons, @"<[^>]+>", "");
        var decoded = WebUtility.HtmlDecode(plain);

        var cleanedLines = decoded
            .Split('\n')
            .Select(l => MultiWhitespaceRegex().Replace(l, " ").Trim())
            .Where(l => !string.IsNullOrWhiteSpace(l) && !l.Equals("Show less", StringComparison.OrdinalIgnoreCase) && !l.Equals("Show more", StringComparison.OrdinalIgnoreCase))
            .ToList();

        return cleanedLines.Count > 0 ? string.Join("\n", cleanedLines) : null;
    }

    private static List<string> SplitDescriptionToBullets(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];

        return text
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim().TrimStart('-', '•', '*', '▪', '–', '—', ' '))
            .Where(l => l.Length >= 8)
            .Take(8)
            .ToList();
    }

    private static JsonElement? FindPersonElement(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Object)
        {
            if (ReadString(root, "@type")?.Equals("Person", StringComparison.OrdinalIgnoreCase) == true)
                return root;

            if (root.TryGetProperty("@graph", out var graph) && graph.ValueKind == JsonValueKind.Array)
            {
                foreach (var node in graph.EnumerateArray())
                {
                    if (ReadString(node, "@type")?.Equals("Person", StringComparison.OrdinalIgnoreCase) == true)
                        return node;
                }
            }
        }
        return null;
    }

    private static (string Start, string End) ReadOrgRoleDates(JsonElement org)
    {
        if (!org.TryGetProperty("member", out var member) || member.ValueKind != JsonValueKind.Object)
            return ("", "");

        var start = member.TryGetProperty("startDate", out var s) ? s.ToString() : "";
        var end = member.TryGetProperty("endDate", out var e) ? e.ToString() : "";
        return (start, end);
    }

    private static string? ReadString(JsonElement obj, string prop) =>
        obj.TryGetProperty(prop, out var val) && val.ValueKind == JsonValueKind.String
            ? val.GetString()?.Trim()
            : null;

    private static string? CleanText(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var decoded = WebUtility.HtmlDecode(raw);
        var normalized = MultiWhitespaceRegex().Replace(decoded, " ").Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    public static bool IsRealProfilePhoto(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return false;
        if (url.Contains("static.licdn.com", StringComparison.OrdinalIgnoreCase))
            return false;
        if (url.Contains("ghost-person", StringComparison.OrdinalIgnoreCase) ||
            url.Contains("linkedin-logo", StringComparison.OrdinalIgnoreCase))
            return false;
        return url.Contains("media.licdn.com", StringComparison.OrdinalIgnoreCase) ||
               url.Contains("profile-displayphoto", StringComparison.OrdinalIgnoreCase);
    }
}
