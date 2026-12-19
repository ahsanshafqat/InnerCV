using InnerCV.Application.Common.Interfaces;
using InnerCV.Domain.Models;

namespace InnerCV.Application.Evaluation;

public sealed class CvEvaluationEngine(IEnumerable<ICvEvaluationRule> rules) : ICvEvaluationEngine
{
    public CvEvaluationReport Evaluate(CvSnapshot snapshot)
    {
        var results = rules.Select(r => r.Evaluate(snapshot)).ToList();

        var totalScore = results.Sum(r => r.Score);
        var totalMax = Math.Max(1, results.Sum(r => r.MaxScore));
        var normalizedOverall = (int)Math.Round((double)totalScore / totalMax * 100);

        int CategoryPercent(string contains)
        {
            var matched = results.Where(r => r.Category.Contains(contains, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matched.Count == 0) return normalizedOverall;
            var s = matched.Sum(x => x.Score);
            var m = Math.Max(1, matched.Sum(x => x.MaxScore));
            return (int)Math.Round((double)s / m * 100);
        }

        var atsScore = (int)Math.Round((CategoryPercent("Skills") * 0.6) + (CategoryPercent("Readability") * 0.4));
        var impactScore = CategoryPercent("Experience");
        var completenessScore = (int)Math.Round((CategoryPercent("Contact") * 0.6) + (CategoryPercent("Education") * 0.4));
        var clarityScore = (int)Math.Round((CategoryPercent("Headline") * 0.55) + (CategoryPercent("Readability") * 0.45));

        var grade = normalizedOverall switch
        {
            >= 92 => "A+",
            >= 85 => "A",
            >= 78 => "B+",
            >= 70 => "B",
            >= 62 => "C+",
            >= 52 => "C",
            _ => "D"
        };

        var severityRank = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["High"] = 0,
            ["Medium"] = 1,
            ["Low"] = 2
        };

        var categoryScores = results
            .Select(r => new CvCategoryScore
            {
                Category = r.Category,
                Score = r.Score,
                MaxScore = r.MaxScore,
                Summary = r.Summary
            })
            .ToList();

        var strongPoints = results.SelectMany(r => r.StrongPoints).ToList();
        var weakPoints = results
            .SelectMany(r => r.WeakPoints)
            .OrderBy(w => severityRank.GetValueOrDefault(w.Severity, 1))
            .ToList();
        var improvements = results
            .SelectMany(r => r.Improvements)
            .OrderBy(i => severityRank.GetValueOrDefault(i.Priority, 1))
            .ThenByDescending(i => i.EstimatedScoreGain)
            .ToList();

        return new CvEvaluationReport(
            OverallScore: normalizedOverall,
            Grade: grade,
            AtsReadinessScore: atsScore,
            ImpactScore: impactScore,
            CompletenessScore: completenessScore,
            ClarityScore: clarityScore,
            CategoryScores: categoryScores,
            StrongPoints: strongPoints,
            WeakPoints: weakPoints,
            Improvements: improvements,
            EvaluatedAtUtc: DateTime.UtcNow);
    }
}
