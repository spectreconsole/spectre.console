namespace Spectre.Console;

/// <summary>
/// Determines how a <see cref="Sparkline"/> fits its values
/// when there are more values than it is wide.
/// </summary>
public enum SparklineOverflow
{
    /// <summary>
    /// Only the most recent values that fit are rendered.
    /// </summary>
    Truncate = 0,

    /// <summary>
    /// All values are averaged into evenly sized buckets,
    /// one per rendered cell.
    /// </summary>
    Resample = 1,
}