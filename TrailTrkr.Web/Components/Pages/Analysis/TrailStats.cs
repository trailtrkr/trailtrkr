using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Web.Components.Pages.Analysis;

/// <summary>Trails and miles in one park or region.</summary>
public sealed record RegionTrails(string Region, int Official, int Community, double Miles)
{
    public int Total => Official + Community;
}

/// <summary>
/// Trail figures for the analysis page. Each trail is counted once: catalog trails are official
/// (promoted copies included, from the day they were promoted), and community trails are the shared
/// ones not yet promoted, so miles are never counted twice.
/// </summary>
public sealed class TrailStats
{
    public const string OfficialColor = "#257de0";
    public const string CommunityColor = "#f47230";

    private const int Weeks = 12;

    public TrailStats(IReadOnlyList<TrailContractDto> catalog, IReadOnlyList<CustomTrailContractDto> customTrails, DateTime nowUtc)
    {
        Official = catalog;
        var catalogIds = catalog.Select(trail => trail.ExternalTrailId).OfType<string>().ToHashSet();
        // The API also returns the caller's own unshared trails; only shared ones are community trails.
        Community = customTrails
            .Where(trail => trail.IsShared && !catalogIds.Contains(TrailSources.CommunityExternalId(trail.Id)))
            .ToList();
        Promoted = catalog.Count(trail => TrailSources.IsCommunityCopy(trail.ExternalTrailId));

        OfficialMiles = catalog.Sum(trail => (double)(trail.LengthMiles ?? 0));
        CommunityMiles = Community.Sum(trail => trail.LengthMiles);

        var all = catalog.Select(trail => (Official: true, trail.CreatedAt, trail.ParkOrRegion, Miles: (double)(trail.LengthMiles ?? 0), trail.Tags))
            .Concat(Community.Select(trail => (Official: false, CreatedAt: trail.CreatedAt.UtcDateTime, trail.ParkOrRegion, Miles: trail.LengthMiles, trail.Tags)))
            .ToList();

        // Weeks start on Monday; the last bar is the current, partial week.
        var thisWeek = nowUtc.Date.AddDays(-(((int)nowUtc.DayOfWeek + 6) % 7));
        var weeks = Enumerable.Range(0, Weeks).Select(i => thisWeek.AddDays(7 * (i - Weeks + 1))).ToList();
        int AddedIn(DateTime week, bool official) =>
            all.Count(trail => trail.Official == official && trail.CreatedAt >= week && trail.CreatedAt < week.AddDays(7));
        PerWeek =
        [
            ChartSeries.From("Official", OfficialColor, weeks, week => week.ToString("MMM d"), week => AddedIn(week, true)),
            ChartSeries.From("Community", CommunityColor, weeks, week => week.ToString("MMM d"), week => AddedIn(week, false)),
        ];

        Regions = all.GroupBy(trail => string.IsNullOrWhiteSpace(trail.ParkOrRegion) ? "No park or region" : trail.ParkOrRegion.Trim())
            .Select(group => new RegionTrails(group.Key,
                group.Count(trail => trail.Official), group.Count(trail => !trail.Official), group.Sum(trail => trail.Miles)))
            .OrderByDescending(region => region.Total).ThenBy(region => region.Region).ToList();

        // Tags are free text, so "Lake" and "lake " count as one; the top dozen keeps the chart readable.
        var tags = all.SelectMany(trail => trail.Tags.Select(tag => (trail.Official, Tag: tag.Trim().ToLowerInvariant())))
            .Where(row => row.Tag.Length > 0)
            .GroupBy(row => row.Tag)
            .OrderByDescending(group => group.Count()).ThenBy(group => group.Key)
            .Take(12).ToList();
        TagCount = all.SelectMany(trail => trail.Tags).Select(tag => tag.Trim().ToLowerInvariant()).Where(tag => tag.Length > 0).Distinct().Count();
        ByTag =
        [
            ChartSeries.From("Official", OfficialColor, tags, group => group.Key, group => group.Count(row => row.Official)),
            ChartSeries.From("Community", CommunityColor, tags, group => group.Key, group => group.Count(row => !row.Official)),
        ];
    }

    public IReadOnlyList<TrailContractDto> Official { get; }
    public IReadOnlyList<CustomTrailContractDto> Community { get; }

    /// <summary>Catalog trails that began as community trails.</summary>
    public int Promoted { get; }

    public double OfficialMiles { get; }
    public double CommunityMiles { get; }

    public IReadOnlyList<ChartSeries> PerWeek { get; }
    public IReadOnlyList<RegionTrails> Regions { get; }
    public IReadOnlyList<ChartSeries> ByTag { get; }
    public int TagCount { get; }
}
