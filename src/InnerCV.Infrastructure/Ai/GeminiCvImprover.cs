using System.Net.Http.Json;
using System.Text.Json;
using InnerCV.Application.Common.Interfaces;

namespace InnerCV.Infrastructure.Ai;

/// <summary>
/// Google Gemini implementation of IAiCvImprover.
/// Only executed when an Administrator has explicitly enabled Gemini AI and configured an API key.
/// </summary>
public sealed class GeminiCvImprover(IHttpClientFactory httpClientFactory) : IAiCvImprover
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string ProviderName => "Gemini AI";

    public async Task<AiCvImprovementResult?> ImproveAsync(
        CvSnapshot snapshot,
        string? fixCode,
        string apiKey,
        string model,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) return null;

        var safeModel = string.IsNullOrWhiteSpace(model) ? "gemini-2.5-flash" : model.Trim();
        var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(safeModel)}:generateContent?key={Uri.EscapeDataString(apiKey.Trim())}";

        var focusInstruction = string.IsNullOrWhiteSpace(fixCode) || fixCode.Equals("all", StringComparison.OrdinalIgnoreCase)
            ? "Polish headline (18-115 chars), executive summary (200-550 chars, 3 crisp sentences), and experience bullets (strong action verbs, no passive phrasing, no clichés, each bullet <= 185 chars)."
            : $"Focus specifically on fixing '{fixCode}' while keeping all other sections intact.";

        var payloadInput = new
        {
            headline = snapshot.Headline,
            summary = snapshot.Summary,
            skills = snapshot.ProfileData.Skills,
            experiences = snapshot.ProfileData.Experiences.Select(e => new
            {
                role = e.Role,
                company = e.Company,
                highlights = e.Highlights
            })
        };

        var prompt =
            "You are an expert ATS resume editor. Improve ONLY the wording and structure of this CV.\n" +
            "STRICT RULES:\n" +
            "1. NEVER invent fake employers, degrees, dates, skills, or fake numbers/metrics that are not already in the input.\n" +
            "2. Remove generic clichés (hardworking, rockstar, ninja, guru, team player, synergy).\n" +
            "3. Start experience bullets with strong action verbs and keep each bullet concise (<= 185 chars).\n" +
            "4. Preserve the exact number of experiences in the same order.\n" +
            $"5. Task focus: {focusInstruction}\n\n" +
            "Return ONLY valid JSON matching this schema:\n" +
            "{\"headline\":\"...\",\"summary\":\"...\",\"experienceHighlights\":[[\"bullet 1\",\"bullet 2\"]],\"changeNotes\":[\"short summary of change\"]}\n\n" +
            "INPUT CV JSON:\n" +
            JsonSerializer.Serialize(payloadInput, JsonOptions);

        var requestBody = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            },
            generationConfig = new
            {
                temperature = 0.25,
                responseMimeType = "application/json"
            }
        };

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(18));

            var client = httpClientFactory.CreateClient("GeminiApi");
            using var response = await client.PostAsJsonAsync(endpoint, requestBody, cts.Token);
            if (!response.IsSuccessStatusCode) return null;

            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cts.Token), cancellationToken: cts.Token);
            var text = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            if (string.IsNullOrWhiteSpace(text)) return null;

            var parsed = JsonSerializer.Deserialize<GeminiOutputDto>(text, JsonOptions);
            if (parsed is null) return null;

            return new AiCvImprovementResult(
                Headline: parsed.Headline,
                Summary: parsed.Summary,
                ExperienceHighlights: parsed.ExperienceHighlights?
                    .Select(list => (IReadOnlyList<string>)list.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList())
                    .ToList(),
                ChangeNotes: parsed.ChangeNotes?.Where(n => !string.IsNullOrWhiteSpace(n)).ToList() ?? ["Polished CV wording with Gemini AI."]);
        }
        catch
        {
            return null;
        }
    }

    private sealed class GeminiOutputDto
    {
        public string? Headline { get; set; }
        public string? Summary { get; set; }
        public List<List<string>>? ExperienceHighlights { get; set; }
        public List<string>? ChangeNotes { get; set; }
    }
}
