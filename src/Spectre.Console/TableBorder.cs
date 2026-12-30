namespace Spectre.Console;

/// <summary>
/// Represents a border.
/// </summary>
public abstract partial class TableBorder
{
    [ThreadStatic]
    private static SpanSeparatorContext? _spanSeparatorContext;

    /// <summary>
    /// Gets a value indicating whether or not the border is visible.
    /// </summary>
    public virtual bool Visible { get; } = true;

    /// <summary>
    /// Gets the safe border for this border or <c>null</c> if none exist.
    /// </summary>
    public virtual TableBorder? SafeBorder { get; } = null;

    /// <summary>
    /// Gets a value indicating whether the border supports row separators or not.
    /// </summary>
    public virtual bool SupportsRowSeparator { get; } = true;

    /// <summary>
    /// Gets a value indicating whether or not the border uses cell padding.
    /// </summary>
    public virtual bool UsePadding { get; } = true;

    /// <summary>
    /// Gets the string representation of a specified table border part.
    /// </summary>
    /// <param name="part">The part to get the character representation for.</param>
    /// <returns>A character representation of the specified border part.</returns>
    public abstract string GetPart(TableBorderPart part);

    /// <summary>
    /// Gets a whole column row for the specific column row part.
    /// </summary>
    /// <param name="part">The column row part.</param>
    /// <param name="widths">The column widths.</param>
    /// <param name="columns">The columns.</param>
    /// <returns>A string representing the column row.</returns>
    public virtual string GetColumnRow(TablePart part, IReadOnlyList<int> widths, IReadOnlyList<IColumn> columns)
    {
        ArgumentNullException.ThrowIfNull(widths);
        ArgumentNullException.ThrowIfNull(columns);

        var (left, center, separator, right) = GetTableParts(part);
        var hasSpanContext = _spanSeparatorContext is { } spanContext
            && ReferenceEquals(spanContext.Border, this)
            && spanContext.Part == part
            && !string.IsNullOrEmpty(separator)
            && (spanContext.AboveSeparators == null || spanContext.AboveSeparators.Count == widths.Count - 1)
            && (spanContext.BelowSeparators == null || spanContext.BelowSeparators.Count == widths.Count - 1);

        var builder = new StringBuilder();
        builder.Append(left);

        foreach (var (columnIndex, _, lastColumn, columnWidth) in widths.Enumerate())
        {
            var padding = columns[columnIndex].Padding;
            var centerWidth = padding.GetLeftSafe() + columnWidth + padding.GetRightSafe();
            builder.Append(center.Repeat(centerWidth));

            if (!lastColumn)
            {
                if (hasSpanContext)
                {
                    var activeContext = _spanSeparatorContext!.Value;
                    var hasAbove = part != TablePart.Top
                        && (activeContext.AboveSeparators == null || activeContext.AboveSeparators[columnIndex]);
                    var hasBelow = part != TablePart.Bottom
                        && (activeContext.BelowSeparators == null || activeContext.BelowSeparators[columnIndex]);

                    var cellSeparator = (hasAbove, hasBelow) switch
                    {
                        (true, true) => separator,
                        (true, false) when part == TablePart.Bottom => separator,
                        (false, true) when part == TablePart.Top => separator,
                        (true, false) => GetJunction(separator, hasAbove: true),
                        (false, true) => GetJunction(separator, hasAbove: false),
                        (false, false) => center,
                    };

                    builder.Append(cellSeparator);
                }
                else
                {
                    builder.Append(separator);
                }
            }
        }

        builder.Append(right);
        return builder.ToString();
    }

    internal string GetColumnRow(
        TablePart part,
        IReadOnlyList<int> widths,
        IReadOnlyList<IColumn> columns,
        IReadOnlyList<bool>? aboveSeparators,
        IReadOnlyList<bool>? belowSeparators)
    {
        var hasMergedAbove = aboveSeparators != null && aboveSeparators.Any(s => !s);
        var hasMergedBelow = belowSeparators != null && belowSeparators.Any(s => !s);

        if (!hasMergedAbove && !hasMergedBelow)
        {
            return GetColumnRow(part, widths, columns);
        }

        var previous = _spanSeparatorContext;
        _spanSeparatorContext = new SpanSeparatorContext(this, part, aboveSeparators, belowSeparators);
        try
        {
            return GetColumnRow(part, widths, columns);
        }
        finally
        {
            _spanSeparatorContext = previous;
        }
    }

    private readonly struct SpanSeparatorContext
    {
        public TableBorder Border { get; }
        public TablePart Part { get; }
        public IReadOnlyList<bool>? AboveSeparators { get; }
        public IReadOnlyList<bool>? BelowSeparators { get; }

        public SpanSeparatorContext(
            TableBorder border,
            TablePart part,
            IReadOnlyList<bool>? aboveSeparators,
            IReadOnlyList<bool>? belowSeparators)
        {
            Border = border;
            Part = part;
            AboveSeparators = aboveSeparators;
            BelowSeparators = belowSeparators;
        }
    }

    // Removes the upper or lower arm of a separator, but keeps its line style
    private static string GetJunction(string separator, bool hasAbove)
    {
        return separator switch
        {
            "┼" => hasAbove ? "┴" : "┬",
            "╋" => hasAbove ? "┻" : "┳",
            "╬" => hasAbove ? "╩" : "╦",
            "╇" => hasAbove ? "┻" : "┯",
            "┿" => hasAbove ? "┷" : "┯",
            "╪" => hasAbove ? "╧" : "╤",
            _ => separator,
        };
    }

    /// <summary>
    /// Gets the table parts used to render a specific table row.
    /// </summary>
    /// <param name="part">The table part.</param>
    /// <returns>The table parts used to render the specific table row.</returns>
    protected (string Left, string Center, string Separator, string Right) GetTableParts(TablePart part)
    {
        return part switch
        {
            // Top part
            TablePart.Top =>
                (GetPart(TableBorderPart.HeaderTopLeft), GetPart(TableBorderPart.HeaderTop),
                GetPart(TableBorderPart.HeaderTopSeparator), GetPart(TableBorderPart.HeaderTopRight)),

            // Separator between header and cells
            TablePart.HeaderSeparator =>
                (GetPart(TableBorderPart.HeaderBottomLeft), GetPart(TableBorderPart.HeaderBottom),
                GetPart(TableBorderPart.HeaderBottomSeparator), GetPart(TableBorderPart.HeaderBottomRight)),

            // Separator between header and cells
            TablePart.RowSeparator =>
                (GetPart(TableBorderPart.RowLeft), GetPart(TableBorderPart.RowCenter),
                    GetPart(TableBorderPart.RowSeparator), GetPart(TableBorderPart.RowRight)),

            // Separator between footer and cells
            TablePart.FooterSeparator =>
                (GetPart(TableBorderPart.FooterTopLeft), GetPart(TableBorderPart.FooterTop),
                GetPart(TableBorderPart.FooterTopSeparator), GetPart(TableBorderPart.FooterTopRight)),

            // Bottom part
            TablePart.Bottom =>
                (GetPart(TableBorderPart.FooterBottomLeft), GetPart(TableBorderPart.FooterBottom),
                GetPart(TableBorderPart.FooterBottomSeparator), GetPart(TableBorderPart.FooterBottomRight)),

            // Unknown
            _ => throw new NotSupportedException("Unknown column row part"),
        };
    }
}

/// <summary>
/// Contains extension methods for <see cref="TableBorder"/>.
/// </summary>
public static class TableBorderExtensions
{
    /// <summary>
    /// Gets the safe border for a border.
    /// </summary>
    /// <param name="border">The border to get the safe border for.</param>
    /// <param name="safe">Whether or not to return the safe border.</param>
    /// <returns>The safe border if one exist, otherwise the original border.</returns>
    public static TableBorder GetSafeBorder(this TableBorder border, bool safe)
    {
        ArgumentNullException.ThrowIfNull(border);

        if (safe && border.SafeBorder != null)
        {
            border = border.SafeBorder;
        }

        return border;
    }
}