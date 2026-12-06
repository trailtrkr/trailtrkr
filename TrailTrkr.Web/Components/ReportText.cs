using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Web.Components;

/// <summary>How reports read in the portal's grids and dialogs.</summary>
public static class ReportText
{
    /// <summary>API codes such as "WILDLIFE_OBSERVATION" read as "Wildlife observation".</summary>
    public static string Label(string code) =>
        code.Length == 0 ? code : code[0] + code[1..].Replace('_', ' ').ToLowerInvariant();

    /// <summary>The species or trail condition a report is about, if the reporter gave one.</summary>
    public static string? Subject(ReportDto report) => report.WildlifeObservation is { } sighting
        ? sighting.Species?.CommonName ?? sighting.Species?.ScientificName ?? sighting.TentativeSpeciesName
        : report.TrailConditionReport?.ConditionType?.Name;
}
