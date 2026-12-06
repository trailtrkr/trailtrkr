using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Web.Components.Pages.Analysis;

/// <summary>How many reports in a group are verified, still unreviewed, or rejected.</summary>
public sealed record StatusCount(string Category, int Verified, int Unreviewed, int Rejected)
{
    public int Total => Verified + Unreviewed + Rejected;

    public static StatusCount Of(string category, IEnumerable<ReportDto> reports)
    {
        var codes = reports.Select(report => report.ReportStatusCode).ToList();
        return new(category,
            codes.Count(code => code == ReportStatusCodes.Verified),
            codes.Count(code => code == ReportStatusCodes.Unreviewed),
            codes.Count(code => code == ReportStatusCodes.Rejected));
    }
}

/// <summary>One row of the species table: how often it was sighted, and how much of that is verified.</summary>
public sealed record SpeciesSightings(string Name, string? Group, int Sightings, int Individuals, int Verified, bool Invasive);

/// <summary>The figures the analysis page shows, worked out from the reports the API returned.</summary>
public sealed class ReportStats
{
    public ReportStats(IReadOnlyList<ReportDto> reports, IReadOnlyDictionary<Guid, string> trailNames, DateTime nowUtc)
    {
        Overall = StatusCount.Of("All reports", reports);

        var reviewed = Overall.Verified + Overall.Rejected;
        ApprovalRate = reviewed == 0 ? null : (double)Overall.Verified / reviewed;

        // Turnaround is measured to the first decision, since later reviews re-open a settled report.
        var turnarounds = reports
            .Where(report => report.Reviews.Count > 0)
            .Select(report => report.Reviews.Min(review => review.ReviewedAt) - report.SubmittedAt)
            .Order()
            .ToList();
        MedianTimeToReview = turnarounds.Count == 0 ? null : turnarounds[turnarounds.Count / 2];

        var waiting = reports.Where(report => report.ReportStatusCode == ReportStatusCodes.Unreviewed).ToList();
        OldestWaiting = waiting.Count == 0 ? null : nowUtc - waiting.Min(report => report.SubmittedAt);

        ByType = reports.GroupBy(report => report.ReportTypeCode)
            .Select(group => StatusCount.Of(ReportText.Label(group.Key), group))
            .OrderByDescending(count => count.Total).ToList();

        ByTrail = reports.GroupBy(report => report.TrailId)
            .Select(group => StatusCount.Of(TrailName(group.Key, trailNames), group))
            .OrderByDescending(count => count.Total).ToList();

        var conditions = reports.Where(report => report.TrailConditionReport is not null).ToList();
        ByCondition = conditions.GroupBy(report => report.TrailConditionReport!.ConditionType?.Name ?? "Unspecified")
            .Select(group => StatusCount.Of(group.Key, group))
            .OrderByDescending(count => count.Total).ToList();

        var sightings = reports.Where(report => report.WildlifeObservation is not null).ToList();
        Sightings = sightings.Count;
        Individuals = sightings.Sum(report => report.WildlifeObservation!.Count ?? 0);
        InvasiveSightings = sightings.Count(report => report.WildlifeObservation!.IsInvasive);
        SensitiveSightings = sightings.Count(report => report.WildlifeObservation!.IsSensitive);
        Unidentified = sightings.Count(report => report.WildlifeObservation!.SpeciesId is null);
        Species = sightings.GroupBy(report => ReportText.Subject(report) ?? "Unidentified")
            .Select(group => new SpeciesSightings(group.Key,
                group.First().WildlifeObservation!.Species?.TaxonomicGroup,
                group.Count(),
                group.Sum(report => report.WildlifeObservation!.Count ?? 0),
                group.Count(report => report.ReportStatusCode == ReportStatusCodes.Verified),
                group.Any(report => report.WildlifeObservation!.IsInvasive)))
            .OrderByDescending(row => row.Sightings).ThenBy(row => row.Name).ToList();

        // One bar per day for the last two weeks, empty days included so gaps show.
        var today = nowUtc.Date;
        Daily = Enumerable.Range(0, 14).Select(daysAgo => today.AddDays(daysAgo - 13))
            .Select(day => StatusCount.Of(day.ToString("MMM d"), reports.Where(report => report.SubmittedAt.Date == day)))
            .ToList();

        AnonymousShare = reports.Count == 0 ? 0 : (double)reports.Count(report => report.IsAnonymous) / reports.Count;
        PrivateShare = reports.Count == 0 ? 0 : (double)reports.Count(report => report.Visibility == ReportVisibility.Private) / reports.Count;
        Contributors = reports.Select(report => report.SubmittedById).Distinct().Count();
    }

    public StatusCount Overall { get; }

    /// <summary>Verified share of the reports that have a decision; null until one does.</summary>
    public double? ApprovalRate { get; }
    public TimeSpan? MedianTimeToReview { get; }
    public TimeSpan? OldestWaiting { get; }

    public IReadOnlyList<StatusCount> ByType { get; }
    public IReadOnlyList<StatusCount> ByTrail { get; }
    public IReadOnlyList<StatusCount> ByCondition { get; }
    public IReadOnlyList<StatusCount> Daily { get; }

    public int Sightings { get; }
    public int Individuals { get; }
    public int InvasiveSightings { get; }
    public int SensitiveSightings { get; }
    public int Unidentified { get; }
    public IReadOnlyList<SpeciesSightings> Species { get; }

    public double AnonymousShare { get; }
    public double PrivateShare { get; }
    public int Contributors { get; }

    /// <summary>"3 h", "2 d": short enough for a stat tile.</summary>
    public static string Duration(TimeSpan? span) => span switch
    {
        null => "—",
        { TotalHours: < 1 } s => $"{Math.Max(1, (int)s.TotalMinutes)} min",
        { TotalDays: < 2 } s => $"{(int)s.TotalHours} h",
        var s => $"{(int)s.Value.TotalDays} d",
    };

    private static string TrailName(Guid? trailId, IReadOnlyDictionary<Guid, string> trailNames) =>
        trailId is null ? "No trail" : trailNames.GetValueOrDefault(trailId.Value, "Other trail");
}
