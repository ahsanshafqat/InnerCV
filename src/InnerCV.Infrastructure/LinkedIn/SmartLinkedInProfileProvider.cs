using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using InnerCV.Application.Common.Interfaces;
using InnerCV.Domain.Models;
using Microsoft.Extensions.Options;

namespace InnerCV.Infrastructure.LinkedIn;

public sealed class LinkedInProviderOptions
{
    public const string SectionName = "LinkedInProvider";
    public bool TryPublicMetadataFetch { get; set; } = true;
    public int FetchTimeoutSeconds { get; set; } = 8;
}

/// <summary>
/// Real LinkedIn profile ingestion provider — zero fake/dummy companies or universities:
/// 1. Fetches public LinkedIn HTML (JSON-LD Person schema + DOM sections for Experience, Education/University,
///    Certifications, Projects, Languages, Summary, and Profile Photo).
/// 2. Supports official LinkedIn 'Save to PDF' upload (2-column PdfPig parser) for 100% complete extraction including Skills & Contact.
/// 3. Supports pasted LinkedIn web page text (Ctrl+A / Ctrl+C) with automatic noise/dedupe cleanup.
/// </summary>
public sealed partial class SmartLinkedInProfileProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<LinkedInProviderOptions> options) : ILinkedInProfileProvider
{
    private readonly LinkedInProviderOptions _options = options.Value;

    [GeneratedRegex(@"linkedin\.com\/in\/([^\/\?\#]+)", RegexOptions.IgnoreCase)]
    private static partial Regex HandleRegex();

    [GeneratedRegex(@"https:\/\/media\.licdn\.com\/dms\/image\/[^""'\s<>]+", RegexOptions.IgnoreCase)]
    private static partial Regex LinkedInMediaImageRegex();

    public async Task<LinkedInImportResult> ImportAsync(
        string linkedInUrl,
        string? rawProfileText,
        CancellationToken cancellationToken = default)
    {
        var (normalizedUrl, slug) = NormalizeLinkedInUrl(linkedInUrl);
        var fallbackName = FormatNameFromSlug(slug);

        // Always try polite public LinkedIn fetch for real photo + public sections
        var fetched = await TryFetchPublicProfileAsync(normalizedUrl, cancellationToken);

        // Mode 1: User pasted LinkedIn profile text — parse all real sections & merge LinkedIn photo if fetched
        if (!string.IsNullOrWhiteSpace(rawProfileText) && rawProfileText.Trim().Length >= 30)
        {
            var pasted = LinkedInTextAndPdfParser.ParsePastedText(rawProfileText, normalizedUrl, fetched?.FullName ?? fallbackName);
            var photoFromText = LinkedInMediaImageRegex().Match(rawProfileText) is { Success: true } m
                ? WebUtility.HtmlDecode(m.Value)
                : null;
            var mergedPhoto = photoFromText ?? fetched?.PhotoUrl;

            // Merge any missing Experience/Education from public HTML if pasted text was partial
            var mergedData = MergeProfileData(pasted.ProfileData, fetched?.ProfileData);

            return new LinkedInImportResult(
                SourceMode: "PastedLinkedInText",
                NormalizedUrl: pasted.LinkedInUrl ?? normalizedUrl,
                FullName: !string.IsNullOrWhiteSpace(pasted.FullName) ? pasted.FullName : (fetched?.FullName ?? fallbackName),
                Headline: !string.IsNullOrWhiteSpace(pasted.Headline) ? pasted.Headline : (fetched?.Headline ?? string.Empty),
                Email: pasted.Email,
                Phone: pasted.Phone,
                Location: !string.IsNullOrWhiteSpace(pasted.Location) ? pasted.Location : (fetched?.Location ?? string.Empty),
                WebsiteUrl: !string.IsNullOrWhiteSpace(pasted.WebsiteUrl) ? pasted.WebsiteUrl : (fetched?.WebsiteUrl ?? string.Empty),
                PhotoUrl: mergedPhoto,
                Summary: !string.IsNullOrWhiteSpace(pasted.Summary) ? pasted.Summary : (fetched?.Summary ?? string.Empty),
                ProfileData: mergedData,
                ImportNote: $"Imported from your pasted LinkedIn profile ({mergedData.Experiences.Count} experience(s), {mergedData.Educations.Count} education(s), {mergedData.Skills.Count} skill(s)).");
        }

        // Mode 2: Live public LinkedIn HTML + JSON-LD succeeded!
        if (fetched is { HasRealData: true })
        {
            var expCount = fetched.ProfileData.Experiences.Count;
            var eduCount = fetched.ProfileData.Educations.Count;
            var certCount = fetched.ProfileData.Certifications.Count;
            var hasPhoto = !string.IsNullOrWhiteSpace(fetched.PhotoUrl);

            var missingHints = new List<string>();
            if (fetched.ProfileData.Skills.Count == 0) missingHints.Add("Skills");
            missingHints.Add("Email/Phone");
            if (!hasPhoto) missingHints.Add("Profile Photo");

            var note =
                $"Imported live from your public LinkedIn profile: {expCount} role(s), {eduCount} education/university entr{(eduCount == 1 ? "y" : "ies")}, {certCount} certification(s)" +
                $"{(hasPhoto ? ", plus your LinkedIn photo" : "")}. " +
                $"Note: LinkedIn hides {string.Join(" & ", missingHints)} from logged-out public pages — upload your LinkedIn 'Save to PDF' (2 clicks on LinkedIn: More → Save to PDF) to pull 100% of every section automatically.";

            return new LinkedInImportResult(
                SourceMode: "LiveLinkedInPublic",
                NormalizedUrl: normalizedUrl,
                FullName: fetched.FullName ?? fallbackName,
                Headline: fetched.Headline ?? string.Empty,
                Email: string.Empty,
                Phone: string.Empty,
                Location: fetched.Location ?? string.Empty,
                WebsiteUrl: fetched.WebsiteUrl ?? string.Empty,
                PhotoUrl: fetched.PhotoUrl,
                Summary: fetched.Summary ?? string.Empty,
                ProfileData: fetched.ProfileData,
                ImportNote: note);
        }

        // Mode 3: LinkedIn authwall / private profile — NEVER invent fake companies or fake universities!
        return new LinkedInImportResult(
            SourceMode: "LinkedInAuthwall",
            NormalizedUrl: normalizedUrl,
            FullName: fallbackName,
            Headline: string.Empty,
            Email: string.Empty,
            Phone: string.Empty,
            Location: string.Empty,
            WebsiteUrl: string.Empty,
            PhotoUrl: fetched?.PhotoUrl,
            Summary: string.Empty,
            ProfileData: new CvProfileData(),
            ImportNote: "LinkedIn blocked automatic public reading for this profile (HTTP 999 / Public Profile visibility off). No dummy text was added — click 'Upload LinkedIn PDF' (on LinkedIn: Resources/More → Save to PDF) or paste your LinkedIn page text to import 100% of your real Experience, University/Education, and Skills.");
    }

    public async Task<LinkedInImportResult> ImportFromPdfAsync(
        Stream pdfStream,
        string? linkedInUrl,
        CancellationToken cancellationToken = default)
    {
        var parsed = LinkedInTextAndPdfParser.ParseLinkedInPdf(pdfStream, linkedInUrl);
        var targetUrl = !string.IsNullOrWhiteSpace(linkedInUrl) ? linkedInUrl : parsed.LinkedInUrl;

        string? normalizedUrl = null;
        string? photoUrl = null;

        // Only fetch the public profile photo (never overwrite/merge scored text sections from
        // intermittent live LinkedIn fetches, so uploading the same PDF always gives the exact same score).
        if (!string.IsNullOrWhiteSpace(targetUrl) && targetUrl.Contains("linkedin.com", StringComparison.OrdinalIgnoreCase))
        {
            (normalizedUrl, _) = NormalizeLinkedInUrl(targetUrl);
            var fetched = await TryFetchPublicProfileAsync(normalizedUrl, cancellationToken);
            photoUrl = fetched?.PhotoUrl;
        }

        var profileData = parsed.ProfileData;
        var expCount = profileData.Experiences.Count;
        var eduCount = profileData.Educations.Count;
        var skillCount = profileData.Skills.Count;

        return new LinkedInImportResult(
            SourceMode: "LinkedInPdf",
            NormalizedUrl: normalizedUrl ?? parsed.LinkedInUrl ?? string.Empty,
            FullName: !string.IsNullOrWhiteSpace(parsed.FullName) ? parsed.FullName : "LinkedIn User",
            Headline: parsed.Headline,
            Email: parsed.Email,
            Phone: parsed.Phone,
            Location: parsed.Location,
            WebsiteUrl: parsed.WebsiteUrl,
            PhotoUrl: photoUrl,
            Summary: parsed.Summary,
            ProfileData: profileData,
            ImportNote: $"Extracted from your LinkedIn PDF: {expCount} role(s), {eduCount} education/university entr{(eduCount == 1 ? "y" : "ies")}, {skillCount} skill(s)" +
                        $"{(!string.IsNullOrWhiteSpace(photoUrl) ? ", plus your LinkedIn profile photo!" : ".")}");
    }

    private async Task<ParsedLinkedInHtml?> TryFetchPublicProfileAsync(string normalizedUrl, CancellationToken cancellationToken)
    {
        if (!_options.TryPublicMetadataFetch) return null;

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(_options.FetchTimeoutSeconds, 3, 12)));

            var client = httpClientFactory.CreateClient("LinkedInPublic");
            using var req = new HttpRequestMessage(HttpMethod.Get, normalizedUrl);
            req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
            req.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
            req.Headers.AcceptLanguage.ParseAdd("en-US,en;q=0.9");

            using var resp = await client.SendAsync(req, cts.Token);
            if (!resp.IsSuccessStatusCode) return null;

            var html = await resp.Content.ReadAsStringAsync(cts.Token);
            if (string.IsNullOrWhiteSpace(html) || html.Length < 1000) return null;

            return await LinkedInPublicHtmlParser.ParseAsync(html, cts.Token);
        }
        catch
        {
            return null;
        }
    }

    private static CvProfileData MergeProfileData(CvProfileData primary, CvProfileData? secondary)
    {
        if (secondary is null) return primary;

        return new CvProfileData
        {
            Experiences = primary.Experiences.Count > 0 ? primary.Experiences : secondary.Experiences,
            Educations = primary.Educations.Count > 0 ? primary.Educations : secondary.Educations,
            Skills = primary.Skills.Count > 0 ? primary.Skills : secondary.Skills,
            Projects = primary.Projects.Count > 0 ? primary.Projects : secondary.Projects,
            Certifications = primary.Certifications.Count > 0 ? primary.Certifications : secondary.Certifications,
            Languages = primary.Languages.Count > 0 ? primary.Languages : secondary.Languages
        };
    }

    private static (string NormalizedUrl, string Slug) NormalizeLinkedInUrl(string linkedInUrl)
    {
        var trimmed = linkedInUrl.Trim();
        if (!trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = $"https://{trimmed}";
        }

        var handleMatch = HandleRegex().Match(trimmed);
        var slug = handleMatch.Success ? handleMatch.Groups[1].Value.Trim('/') : "profile";
        return ($"https://www.linkedin.com/in/{slug}", slug);
    }

    private static string FormatNameFromSlug(string slug)
    {
        var cleaned = Regex.Replace(slug, @"-[a-f0-9]{6,}$", string.Empty, RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"\d+$", string.Empty);
        var parts = cleaned.Split(['-', '_', '.'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "LinkedIn Profile";
        var ti = CultureInfo.InvariantCulture.TextInfo;
        return string.Join(" ", parts.Take(3).Select(p => ti.ToTitleCase(p.ToLowerInvariant())));
    }
}
