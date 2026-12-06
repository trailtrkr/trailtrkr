namespace TrailTrkr.Web.Components.Pages.Analysis;

/// <summary>One bar segment's worth of data: a category and its count.</summary>
public sealed record ChartPoint(string Category, int Value);

/// <summary>One stacked series: an entity's name, its fixed color, and a count for every category.</summary>
public sealed record ChartSeries(string Title, string Color, IReadOnlyList<ChartPoint> Points)
{
    public static ChartSeries From<T>(string title, string color, IEnumerable<T> rows,
        Func<T, string> category, Func<T, int> value) =>
        new(title, color, rows.Select(row => new ChartPoint(category(row), value(row))).ToList());
}
