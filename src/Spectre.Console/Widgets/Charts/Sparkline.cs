namespace Spectre.Console;

/// <summary>
/// A renderable, single line sparkline that visualizes
/// a sequence of values using block elements.
/// </summary>
/// <remarks>
/// Each value is rendered as one cell. Values that are not finite
/// (<see cref="double.NaN"/> or infinity) are rendered as a gap.
/// </remarks>
public sealed class Sparkline : Renderable
{
    private static readonly char[] _unicodeLevels = ['▁', '▂', '▃', '▄', '▅', '▆', '▇', '█'];
    private static readonly char[] _asciiLevels = ['_', '.', '-', '~', '=', '+', '*', '#'];
    private const char Gap = ' ';

    /// <summary>
    /// Gets the sparkline data.
    /// </summary>
    public List<double> Data { get; }

    /// <summary>
    /// Gets or sets the maximum width of the sparkline.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>, which means that the sparkline is as wide
    /// as the number of values, limited by the available width.
    /// </remarks>
    public int? MaxWidth { get; set; }

    /// <summary>
    /// Gets or sets the value that is rendered as the lowest level.
    /// Values below it are clamped.
    /// </summary>
    /// <remarks>Defaults to <c>null</c>, which corresponds to the smallest value.</remarks>
    public double? MinValue { get; set; }

    /// <summary>
    /// Gets or sets the value that is rendered as the highest level.
    /// Values above it are clamped.
    /// </summary>
    /// <remarks>Defaults to <c>null</c>, which corresponds to the largest value.</remarks>
    public double? MaxValue { get; set; }

    /// <summary>
    /// Gets or sets the style of the sparkline.
    /// </summary>
    public Style? Style { get; set; }

    /// <summary>
    /// Gets or sets the style used for the highest rendered value(s).
    /// </summary>
    /// <remarks>Defaults to <c>null</c>, which means that the highest value is not highlighted.</remarks>
    public Style? HighStyle { get; set; }

    /// <summary>
    /// Gets or sets the style used for the lowest rendered value(s).
    /// </summary>
    /// <remarks>Defaults to <c>null</c>, which means that the lowest value is not highlighted.</remarks>
    public Style? LowStyle { get; set; }

    /// <summary>
    /// Gets or sets how values are fitted when there are
    /// more values than the sparkline is wide.
    /// </summary>
    /// <remarks>Defaults to <see cref="SparklineOverflow.Truncate"/>.</remarks>
    public SparklineOverflow Overflow { get; set; } = SparklineOverflow.Truncate;

    /// <summary>
    /// Initializes a new instance of the <see cref="Sparkline"/> class.
    /// </summary>
    public Sparkline()
    {
        Data = [];
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Sparkline"/> class.
    /// </summary>
    /// <param name="data">The sparkline data.</param>
    public Sparkline(IEnumerable<double> data)
    {
        ArgumentNullException.ThrowIfNull(data);

        Data = [.. data];
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Sparkline"/> class.
    /// </summary>
    /// <param name="data">The sparkline data.</param>
    public Sparkline(IEnumerable<float> data)
    {
        ArgumentNullException.ThrowIfNull(data);

        Data = [.. data.Select(value => (double)value)];
    }

    /// <inheritdoc/>
    protected override Measurement Measure(RenderOptions options, int maxWidth)
    {
        var width = GetWidth(maxWidth);
        return new Measurement(width, width);
    }

    /// <inheritdoc/>
    protected override IEnumerable<Segment> Render(RenderOptions options, int maxWidth)
    {
        var width = GetWidth(maxWidth);
        if (width <= 0)
        {
            return [];
        }

        var values = Fit(width);
        var levels = options.Unicode ? _unicodeLevels : _asciiLevels;

        // Find the range of the rendered values.
        var dataMin = double.PositiveInfinity;
        var dataMax = double.NegativeInfinity;
        foreach (var value in values)
        {
            if (IsFinite(value))
            {
                dataMin = Math.Min(dataMin, value);
                dataMax = Math.Max(dataMax, value);
            }
        }

        if (double.IsInfinity(dataMin))
        {
            // There are no finite values, so everything is a gap.
            return [new Segment(new string(Gap, values.Length), Style ?? Spectre.Console.Style.Plain)];
        }

        var (min, max) = GetRange(dataMin, dataMax);
        var range = max - min;
        var highlight = dataMin < dataMax;

        var segments = new List<Segment>();
        var builder = new StringBuilder();
        var currentStyle = Style ?? Spectre.Console.Style.Plain;

        foreach (var value in values)
        {
            var character = Gap;
            var style = Style ?? Spectre.Console.Style.Plain;

            if (IsFinite(value))
            {
                character = levels[GetLevel(value, min, range, levels.Length)];

                if (highlight && value == dataMax && HighStyle != null)
                {
                    style = HighStyle.Value;
                }
                else if (highlight && value == dataMin && LowStyle != null)
                {
                    style = LowStyle.Value;
                }
            }

            if (style != currentStyle && builder.Length > 0)
            {
                segments.Add(new Segment(builder.ToString(), currentStyle));
                builder.Clear();
            }

            currentStyle = style;
            builder.Append(character);
        }

        segments.Add(new Segment(builder.ToString(), currentStyle));
        return segments;
    }

    private int GetWidth(int maxWidth)
    {
        var width = Math.Min(Data.Count, maxWidth);
        if (MaxWidth != null)
        {
            width = Math.Min(width, MaxWidth.Value);
        }

        return Math.Max(0, width);
    }

    private (double Min, double Max) GetRange(double dataMin, double dataMax)
    {
        // A fixed bound outside of the data range should
        // still leave the other bound on the correct side.
        var min = MinValue ?? Math.Min(dataMin, MaxValue ?? dataMin);
        var max = MaxValue ?? Math.Max(dataMax, MinValue ?? dataMax);
        return (min, max);
    }

    private static bool IsFinite(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value);
    }

    private static int GetLevel(double value, double min, double range, int levelCount)
    {
        if (!(range > 0) || double.IsInfinity(range))
        {
            // The range is empty (e.g. all values are the same),
            // so values at or below the min sit at the lowest level
            // and values above it are clamped to the highest level.
            return value > min ? levelCount - 1 : 0;
        }

        var normalized = (value - min) / range;
        if (normalized <= 0)
        {
            return 0;
        }

        return Math.Min(levelCount - 1, (int)(normalized * levelCount));
    }

    private double[] Fit(int width)
    {
        if (Data.Count <= width)
        {
            return [.. Data];
        }

        if (Overflow == SparklineOverflow.Truncate)
        {
            // Keep the most recent values.
            return [.. Data.Skip(Data.Count - width)];
        }

        // Average the values into evenly sized buckets.
        var result = new double[width];
        for (var bucket = 0; bucket < width; bucket++)
        {
            var start = (int)((long)bucket * Data.Count / width);
            var end = (int)((long)(bucket + 1) * Data.Count / width);

            var sum = 0d;
            var count = 0;
            for (var index = start; index < end; index++)
            {
                if (IsFinite(Data[index]))
                {
                    sum += Data[index];
                    count++;
                }
            }

            result[bucket] = count > 0 ? sum / count : double.NaN;
        }

        return result;
    }
}

/// <summary>
/// Contains extension methods for <see cref="Sparkline"/>.
/// </summary>
public static class SparklineExtensions
{
    /// <summary>
    /// Replaces the data of the sparkline.
    /// </summary>
    /// <param name="sparkline">The sparkline.</param>
    /// <param name="data">The data.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Sparkline Data(this Sparkline sparkline, IEnumerable<double> data)
    {
        ArgumentNullException.ThrowIfNull(sparkline);
        ArgumentNullException.ThrowIfNull(data);

        var values = data.ToList();
        sparkline.Data.Clear();
        sparkline.Data.AddRange(values);
        return sparkline;
    }

    /// <summary>
    /// Replaces the data of the sparkline.
    /// </summary>
    /// <param name="sparkline">The sparkline.</param>
    /// <param name="data">The data.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Sparkline Data(this Sparkline sparkline, IEnumerable<float> data)
    {
        ArgumentNullException.ThrowIfNull(data);

        return Data(sparkline, data.Select(value => (double)value));
    }

    /// <summary>
    /// Replaces the data of the sparkline.
    /// </summary>
    /// <param name="sparkline">The sparkline.</param>
    /// <param name="data">The data.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Sparkline Data(this Sparkline sparkline, params double[] data)
    {
        return Data(sparkline, (IEnumerable<double>)data);
    }

    /// <summary>
    /// Adds a value to the end of the sparkline.
    /// </summary>
    /// <param name="sparkline">The sparkline.</param>
    /// <param name="value">The value.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Sparkline AddValue(this Sparkline sparkline, double value)
    {
        ArgumentNullException.ThrowIfNull(sparkline);

        sparkline.Data.Add(value);
        return sparkline;
    }

    /// <summary>
    /// Sets the maximum width of the sparkline.
    /// </summary>
    /// <param name="sparkline">The sparkline.</param>
    /// <param name="maxWidth">The maximum width, or <c>null</c> for no limit.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Sparkline MaxWidth(this Sparkline sparkline, int? maxWidth)
    {
        ArgumentNullException.ThrowIfNull(sparkline);

        sparkline.MaxWidth = maxWidth;
        return sparkline;
    }

    /// <summary>
    /// Sets the value that is rendered as the lowest level.
    /// </summary>
    /// <param name="sparkline">The sparkline.</param>
    /// <param name="minValue">The min value, or <c>null</c> to use the smallest value.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Sparkline MinValue(this Sparkline sparkline, double? minValue)
    {
        ArgumentNullException.ThrowIfNull(sparkline);

        sparkline.MinValue = minValue;
        return sparkline;
    }

    /// <summary>
    /// Sets the value that is rendered as the highest level.
    /// </summary>
    /// <param name="sparkline">The sparkline.</param>
    /// <param name="maxValue">The max value, or <c>null</c> to use the largest value.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Sparkline MaxValue(this Sparkline sparkline, double? maxValue)
    {
        ArgumentNullException.ThrowIfNull(sparkline);

        sparkline.MaxValue = maxValue;
        return sparkline;
    }

    /// <summary>
    /// Sets the style of the sparkline.
    /// </summary>
    /// <param name="sparkline">The sparkline.</param>
    /// <param name="style">The style.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Sparkline Style(this Sparkline sparkline, Style? style)
    {
        ArgumentNullException.ThrowIfNull(sparkline);

        sparkline.Style = style;
        return sparkline;
    }

    /// <summary>
    /// Sets the foreground color of the sparkline.
    /// </summary>
    /// <param name="sparkline">The sparkline.</param>
    /// <param name="color">The color.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Sparkline Color(this Sparkline sparkline, Color color)
    {
        ArgumentNullException.ThrowIfNull(sparkline);

        sparkline.Style = (sparkline.Style ?? Spectre.Console.Style.Plain).Foreground(color);
        return sparkline;
    }

    /// <summary>
    /// Sets the style used to highlight the highest value(s).
    /// </summary>
    /// <param name="sparkline">The sparkline.</param>
    /// <param name="style">The style, or <c>null</c> to disable highlighting.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Sparkline HighStyle(this Sparkline sparkline, Style? style)
    {
        ArgumentNullException.ThrowIfNull(sparkline);

        sparkline.HighStyle = style;
        return sparkline;
    }

    /// <summary>
    /// Sets the style used to highlight the lowest value(s).
    /// </summary>
    /// <param name="sparkline">The sparkline.</param>
    /// <param name="style">The style, or <c>null</c> to disable highlighting.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Sparkline LowStyle(this Sparkline sparkline, Style? style)
    {
        ArgumentNullException.ThrowIfNull(sparkline);

        sparkline.LowStyle = style;
        return sparkline;
    }

    /// <summary>
    /// Sets how values are fitted when there are
    /// more values than the sparkline is wide.
    /// </summary>
    /// <param name="sparkline">The sparkline.</param>
    /// <param name="overflow">The overflow mode.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Sparkline Overflow(this Sparkline sparkline, SparklineOverflow overflow)
    {
        ArgumentNullException.ThrowIfNull(sparkline);

        sparkline.Overflow = overflow;
        return sparkline;
    }
}