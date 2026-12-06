using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Web.Components.Pages.Analysis;

/// <summary>When in the day a sighting was made, in Indiana time.</summary>
public enum DayPart { Dawn, Day, Dusk, Night }

/// <summary>Fauna, flora or fungi, and the group within it, read from a species' taxonomic group.</summary>
public sealed record Kingdom(string Name, string Color)
{
    public static readonly Kingdom Fauna = new("Fauna", "#00b894");
    public static readonly Kingdom Flora = new("Flora", "#6a4ce2");
    public static readonly Kingdom Fungi = new("Fungi", "#f2a600");
    public static readonly Kingdom Unidentified = new("Unidentified", "#9c9c9c");

    /// <summary>Fixed order, so a kingdom keeps its color whichever ones the data holds.</summary>
    public static readonly Kingdom[] All = [Fauna, Flora, Fungi, Unidentified];

    /// <summary>"Fauna • Bird" is Fauna, group Bird; "Fungi" is Fungi, group Fungi.</summary>
    public static (Kingdom Kingdom, string Group) Classify(SpeciesDto? species)
    {
        if (species?.TaxonomicGroup is not { Length: > 0 } taxonomy)
            return (Unidentified, species is null ? "Unidentified" : "Unclassified");
        var parts = taxonomy.Split('•', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var kingdom = All.FirstOrDefault(k => k.Name.Equals(parts[0], StringComparison.OrdinalIgnoreCase)) ?? Unidentified;
        return (kingdom, parts.Length > 1 ? parts[1] : parts[0]);
    }
}

/// <summary>One row of the species table.</summary>
public sealed record SpeciesSightings(
    string Name, string Kingdom, string Group, int Sightings, int Individuals, int Verified, bool Invasive, int[] ByDayPart)
{
    public int At(DayPart part) => ByDayPart[(int)part];

    /// <summary>The part of the day with the most sightings; ties go to the earlier part.</summary>
    public DayPart MostOften => Enum.GetValues<DayPart>().MaxBy(At);
}

/// <summary>Wildlife figures for the analysis page.</summary>
public sealed class WildlifeStats
{
    // Trails are in Indiana; the Dunes are on Central time, the rest on Eastern, so this is a close approximation there.
    private static readonly TimeZoneInfo Indiana = TimeZoneInfo.FindSystemTimeZoneById("America/Indiana/Indianapolis");

    public static readonly IReadOnlyList<(DayPart Part, string Label)> DayParts =
    [
        (DayPart.Dawn, "Dawn (5–8 am)"),
        (DayPart.Day, "Day (8 am–5 pm)"),
        (DayPart.Dusk, "Dusk (5–8 pm)"),
        (DayPart.Night, "Night (8 pm–5 am)"),
    ];

    public WildlifeStats(IReadOnlyList<ReportDto> reports)
    {
        var sightings = reports.Where(report => report.WildlifeObservation is not null)
            .Select(report => (Report: report, Sighting: report.WildlifeObservation!, Class: Kingdom.Classify(report.WildlifeObservation!.Species)))
            .ToList();

        Sightings = sightings.Count;
        Individuals = sightings.Sum(row => row.Sighting.Count ?? 0);
        InvasiveSightings = sightings.Count(row => row.Sighting.IsInvasive);
        SensitiveSightings = sightings.Count(row => row.Sighting.IsSensitive);
        SpeciesReported = sightings.Where(row => row.Sighting.SpeciesId is not null).Select(row => row.Sighting.SpeciesId).Distinct().Count();
        TentativeNames = sightings.Where(row => row.Sighting.SpeciesId is null)
            .Select(row => row.Sighting.TentativeSpeciesName?.Trim().ToLowerInvariant()).Distinct().Count();

        Kingdoms = Kingdom.All.Select(kingdom =>
        {
            var inKingdom = sightings.Where(row => row.Class.Kingdom == kingdom).ToList();
            return (kingdom, inKingdom.Count, inKingdom.Select(row => row.Sighting.SpeciesId).OfType<Guid>().Distinct().Count());
        }).ToList();

        // Only kingdoms that occur get a series; each keeps its fixed color regardless.
        var present = Kingdom.All.Where(kingdom => sightings.Any(row => row.Class.Kingdom == kingdom)).ToList();

        var groups = sightings.GroupBy(row => row.Class.Group).OrderByDescending(group => group.Count()).ThenBy(group => group.Key).ToList();
        ByGroup = present.Select(kingdom => ChartSeries.From(kingdom.Name, kingdom.Color, groups,
            group => group.Key, group => group.Count(row => row.Class.Kingdom == kingdom))).ToList();

        ByDayPart = present.Select(kingdom => ChartSeries.From(kingdom.Name, kingdom.Color, DayParts,
            part => part.Label, part => sightings.Count(row => row.Class.Kingdom == kingdom && PartOf(row.Sighting.ObservedAt) == part.Part))).ToList();

        Species = sightings.GroupBy(row => ReportText.Subject(row.Report) ?? "Unidentified")
            .Select(group => new SpeciesSightings(
                group.Key,
                group.First().Class.Kingdom.Name,
                group.First().Class.Group,
                group.Count(),
                group.Sum(row => row.Sighting.Count ?? 0),
                group.Count(row => row.Report.ReportStatusCode == ReportStatusCodes.Verified),
                group.Any(row => row.Sighting.IsInvasive),
                DayParts.Select(part => group.Count(row => PartOf(row.Sighting.ObservedAt) == part.Part)).ToArray()))
            .OrderByDescending(row => row.Sightings).ThenBy(row => row.Name).ToList();
    }

    public int Sightings { get; }
    public int Individuals { get; }
    public int InvasiveSightings { get; }
    public int SensitiveSightings { get; }

    /// <summary>Distinct species picked from the species list.</summary>
    public int SpeciesReported { get; }

    /// <summary>Distinct names typed in for sightings with no species picked.</summary>
    public int TentativeNames { get; }

    /// <summary>Sightings and distinct species per kingdom, in the fixed kingdom order.</summary>
    public IReadOnlyList<(Kingdom Kingdom, int Sightings, int Species)> Kingdoms { get; }

    public IReadOnlyList<ChartSeries> ByGroup { get; }
    public IReadOnlyList<ChartSeries> ByDayPart { get; }
    public IReadOnlyList<SpeciesSightings> Species { get; }

    public static string Label(DayPart part) => DayParts[(int)part].Label;

    private static DayPart PartOf(DateTime observedAtUtc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(observedAtUtc, DateTimeKind.Utc), Indiana).Hour switch
        {
            >= 5 and < 8 => DayPart.Dawn,
            >= 8 and < 17 => DayPart.Day,
            >= 17 and < 20 => DayPart.Dusk,
            _ => DayPart.Night,
        };
}
