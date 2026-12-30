using System.Globalization;

namespace HealthTrack.Web.Infrastructure;

/// <summary>Turns a few numbers into the path of a small line drawing, used on the dashboard cards.</summary>
public static class Spark
{
    /// <summary>Returns an SVG path that fits a box of the given size, with a smooth curve through the values.</summary>
    public static string Line(IEnumerable<decimal> values, double width, double height, double margin = 6)
    {
        var numbers = values.Select(v => (double)v).ToList();
        if (numbers.Count < 2) return "";
        double low = numbers.Min(), range = Math.Max(numbers.Max() - low, 0.001);
        var step = (width - 2 * margin) / (numbers.Count - 1);
        var points = numbers.Select((v, i) => (X: margin + i * step, Y: height - margin - (v - low) / range * (height - 2 * margin))).ToList();
        var path = FormattableString.Invariant($"M{points[0].X:0.#} {points[0].Y:0.#}");
        for (var i = 1; i < points.Count; i++)
        {
            var middle = (points[i - 1].X + points[i].X) / 2;
            path += string.Create(CultureInfo.InvariantCulture, $"C{middle:0.#} {points[i - 1].Y:0.#} {middle:0.#} {points[i].Y:0.#} {points[i].X:0.#} {points[i].Y:0.#}");
        }
        return path;
    }

    /// <summary>The height of each bar in percent, with the largest value at 100. Empty days keep a small stub.</summary>
    public static IEnumerable<int> Bars(IEnumerable<decimal> values)
    {
        var list = values.ToList();
        var top = Math.Max(1m, list.DefaultIfEmpty(1m).Max());
        return list.Select(v => Math.Max(5, (int)(100 * v / top)));
    }
}
