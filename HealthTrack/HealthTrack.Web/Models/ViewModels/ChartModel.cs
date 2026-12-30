namespace HealthTrack.Web.Models.ViewModels;

/// <summary>One series on a chart. Color is the name of a CSS variable, such as --blue.</summary>
public record ChartSeries(string Name, string Color, IEnumerable<decimal> Values);

/// <summary>Input for the _Chart partial view, which draws the chart and a table with the same numbers.</summary>
public class ChartModel
{
    public required string Id { get; init; }
    public required string Description { get; init; }
    public string Type { get; init; } = "bar";
    public string Unit { get; init; } = "";
    public bool Stacked { get; init; }
    public required IReadOnlyList<string> Labels { get; init; }
    public required IReadOnlyList<ChartSeries> Series { get; init; }
    public decimal? Target { get; init; }
    public string TargetName { get; init; } = "Target";

    /// <summary>Shortcut for a chart with one series.</summary>
    public static ChartModel Single(string id, string type, string name, string unit, string color, IReadOnlyList<ChartPoint> points,
        decimal? target = null, string targetName = "Target") => new()
    {
        Id = id, Type = type, Unit = unit, Description = $"{name} chart",
        Labels = points.Select(p => p.Label).ToList(),
        Series = new[] { new ChartSeries(name, color, points.Select(p => p.Value)) },
        Target = target, TargetName = targetName
    };
}
