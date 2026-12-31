namespace Spectre.Console;

internal sealed class TableMeasurer : TableAccessor
{
    private readonly Table _table;
    private readonly int? _explicitWidth;
    private readonly TableBorder _border;
    private readonly bool _showBorder;
    private readonly bool _padRightCell;
    private readonly bool _isGrid;

    public TableMeasurer(Table table, RenderOptions options)
        : base(table, options)
    {
        _table = table;
        _explicitWidth = table.Width;
        _showBorder = table.Border.Visible;
        _border = table.Border.GetSafeBorder(_showBorder && !options.Unicode && table.UseSafeBorder);
        _padRightCell = table.PadRightCell;
        _isGrid = table.IsGrid;
    }

    public int CalculateTotalCellWidth(int maxWidth)
    {
        var totalCellWidth = maxWidth;
        if (_explicitWidth != null)
        {
            totalCellWidth = Math.Min(_explicitWidth.Value, maxWidth);
        }

        return totalCellWidth - GetNonColumnWidth();
    }

    /// <summary>
    /// Gets the width of everything that's not a cell.
    /// That means separators, edges and padding.
    /// </summary>
    /// <returns>The width of everything that's not a cell.</returns>
    public int GetNonColumnWidth()
    {
        var hideBorder = !_showBorder;
        var usePadding = _border.UsePadding;
        var separators = hideBorder ? 0 : Columns.Count - 1;
        var edges = hideBorder ? 0 : GetEdgeWidth();
        var padding = !usePadding ? 0 : Columns.Select(x => x.Padding?.GetWidth() ?? 0).Sum();

        if (usePadding && !_padRightCell)
        {
            padding -= Columns.Last().Padding.GetRightSafe();
        }

        return separators + edges + padding;
    }

    /// <summary>
    /// Gets the combined width of the left and right edges.
    /// Custom borders may use edges of any width, including zero,
    /// so reserve enough space for the row with the widest edges.
    /// </summary>
    /// <returns>The combined width of the left and right edges.</returns>
    private int GetEdgeWidth()
    {
        var hasFooters = _table.ShowFooters && Columns.Any(column => column.Footer != null);

        var edges = new List<(TableBorderPart Left, TableBorderPart Right)>
        {
            (TableBorderPart.HeaderTopLeft, TableBorderPart.HeaderTopRight),
            (TableBorderPart.FooterBottomLeft, TableBorderPart.FooterBottomRight),
        };

        if (_table.ShowHeaders)
        {
            edges.Add((TableBorderPart.HeaderLeft, TableBorderPart.HeaderRight));

            if (Rows.Count > 0)
            {
                edges.Add((TableBorderPart.HeaderBottomLeft, TableBorderPart.HeaderBottomRight));
            }
        }

        if (Rows.Count > 0 || hasFooters)
        {
            edges.Add((TableBorderPart.CellLeft, TableBorderPart.CellRight));
        }

        if (Rows.Count > 1 && _table.ShowRowSeparators && _border.SupportsRowSeparator)
        {
            edges.Add((TableBorderPart.RowLeft, TableBorderPart.RowRight));
        }

        if (hasFooters)
        {
            edges.Add((TableBorderPart.FooterTopLeft, TableBorderPart.FooterTopRight));
        }

        return edges.Max(edge => _border.GetPart(edge.Left).GetCellWidth() + _border.GetPart(edge.Right).GetCellWidth());
    }

    /// <summary>
    /// Calculates the width of all columns minus any padding.
    /// </summary>
    /// <param name="maxWidth">The maximum width that the columns may occupy.</param>
    /// <returns>A list of column widths.</returns>
    public List<int> CalculateColumnWidths(int maxWidth)
    {
        var width_ranges = Columns.Select(column => MeasureColumn(column, maxWidth)).ToArray();
        var widths = width_ranges.Select(range => range.Max).ToList();
        ApplyProportionalWidths(widths, maxWidth);

        for (var index = 0; index < widths.Count; index++)
        {
            if (Columns[index].ProportionalWidth != null)
            {
                widths[index] = Math.Max(widths[index], width_ranges[index].Min);
            }
        }

        var tableWidth = widths.Sum();
        if (tableWidth > maxWidth)
        {
            var wrappable = Columns.Select(c => !c.NoWrap).ToList();
            widths = CollapseWidths(widths, wrappable, maxWidth);
            tableWidth = widths.Sum();

            // last resort, reduce columns evenly
            if (tableWidth > maxWidth)
            {
                var excessWidth = tableWidth - maxWidth;
                widths = Ratio.Reduce(excessWidth, widths.Select(_ => 1).ToList(), widths, widths);
                tableWidth = widths.Sum();
            }
        }

        if (tableWidth < maxWidth && Expand)
        {
            var flexibleColumns = Columns
                .Select(column => column.Width == null && column.ProportionalWidth == null)
                .ToList();
            if (flexibleColumns.Any(isFlexible => isFlexible))
            {
                var ratios = widths.Select((width, index) => flexibleColumns[index] ? Math.Max(width, 1) : 0).ToList();
                var padWidths = Ratio.Distribute(maxWidth - tableWidth, ratios);
                widths = widths.Zip(padWidths, (a, b) => (a, b)).Select(f => f.a + f.b).ToList();
            }
        }

        return widths;
    }

    private void ApplyProportionalWidths(List<int> widths, int maxWidth)
    {
        var proportionalColumns = Columns
            .Select((column, index) => (Index: index, Width: column.ProportionalWidth))
            .Where(column => column.Width != null)
            .Select(column => (column.Index, Width: column.Width!.Value))
            .ToList();

        if (proportionalColumns.Count == 0)
        {
            return;
        }

        var consumedWidth = widths
            .Where((_, index) => Columns[index].ProportionalWidth == null)
            .Sum();
        var availableWidth = Math.Max(0, maxWidth - consumedWidth);
        var distributedWidths = DistributeProportionalWidths(
            availableWidth,
            proportionalColumns.Select(column => column.Width).ToList());

        foreach (var (column, distributedWidth) in proportionalColumns.Zip(distributedWidths))
        {
            widths[column.Index] = distributedWidth;
        }
    }

    private static List<int> DistributeProportionalWidths(int total, IReadOnlyList<ProportionalWidth> widths)
    {
        if (total == 0)
        {
            return widths.Select(_ => 0).ToList();
        }

        var maximumWeight = widths.Max(width => width.Weight);
        var normalizedWeights = widths.Select(width => width.Weight / maximumWeight).ToList();
        var totalWeight = normalizedWeights.Sum();
        var shares = normalizedWeights
            .Select((weight, index) =>
            {
                var exactWidth = total * weight / totalWeight;
                var width = (int)Math.Floor(exactWidth);
                return (Index: index, Width: width, Remainder: exactWidth - width);
            })
            .ToList();

        var distributedWidths = shares.Select(share => share.Width).ToList();
        var remaining = total - distributedWidths.Sum();
        foreach (var share in shares
                     .OrderByDescending(share => share.Remainder)
                     .ThenBy(share => share.Index)
                     .Take(remaining))
        {
            distributedWidths[share.Index]++;
        }

        return distributedWidths;
    }

    public Measurement MeasureColumn(TableColumn column, int maxWidth)
    {
        // Predetermined width?
        if (column.Width != null)
        {
            return new Measurement(column.Width.Value, column.Width.Value);
        }

        var columnIndex = Columns.IndexOf(column);

        var minWidths = new List<int>();
        var maxWidths = new List<int>();

        // Include columns (both header and footer) in measurement
        var headerMeasure = column.Header.Measure(Options, maxWidth);
        var footerMeasure = column.Footer?.Measure(Options, maxWidth) ?? headerMeasure;
        minWidths.Add(Math.Min(headerMeasure.Min, footerMeasure.Min));
        maxWidths.Add(Math.Max(headerMeasure.Max, footerMeasure.Max));

        // Measure rows, accounting for column spanning
        foreach (var row in Rows)
        {
            var currentColumnIndex = 0;
            foreach (var item in row)
            {
                if (item is TableCell tableCell)
                {
                    var span = Math.Min(tableCell.ColumnSpan, Columns.Count - currentColumnIndex);
                    if (columnIndex >= currentColumnIndex && columnIndex < currentColumnIndex + span)
                    {
                        var cellMeasure = tableCell.Content.Measure(Options, maxWidth);

                        if (span > 1)
                        {
                            var extraWidth = GetSpannedExtraWidth(currentColumnIndex, span);
                            var netMin = Math.Max(0, cellMeasure.Min - extraWidth);
                            var netMax = Math.Max(0, cellMeasure.Max - extraWidth);
                            var offset = columnIndex - currentColumnIndex;

                            minWidths.Add((netMin / span) + (offset < netMin % span ? 1 : 0));
                            maxWidths.Add((netMax / span) + (offset < netMax % span ? 1 : 0));
                        }
                        else
                        {
                            minWidths.Add(cellMeasure.Min);
                            maxWidths.Add(cellMeasure.Max);
                        }

                        break; // Found the cell for this column, move to next row
                    }

                    currentColumnIndex += tableCell.ColumnSpan;
                }
                else
                {
                    if (currentColumnIndex == columnIndex)
                    {
                        var rowMeasure = item.Measure(Options, maxWidth);
                        minWidths.Add(rowMeasure.Min);
                        maxWidths.Add(rowMeasure.Max);
                        break; // Found the cell for this column, move to next row
                    }

                    currentColumnIndex += 1;
                }
            }
        }

        var padding = column.Padding?.GetWidth() ?? 0;

        return new Measurement(
            minWidths.Count > 0 ? minWidths.Max() : padding,
            maxWidths.Count > 0 ? maxWidths.Max() : maxWidth);
    }

    private int GetSpannedExtraWidth(int startColumnIndex, int span)
    {
        var extraWidth = 0;
        for (var i = 1; i < span; i++)
        {
            var colIndex = startColumnIndex + i;
            if (colIndex < Columns.Count)
            {
                if (_showBorder)
                {
                    extraWidth += 1;
                }

                if ((_showBorder && _border.UsePadding) || _isGrid)
                {
                    extraWidth += Columns[colIndex].Padding.GetLeftSafe();
                    extraWidth += Columns[colIndex - 1].Padding.GetRightSafe();
                }
            }
        }

        return extraWidth;
    }

    // Reduce widths so that the total is less or equal to the max width.
    // Ported from Rich by Will McGugan, licensed under MIT.
    // https://github.com/willmcgugan/rich/blob/527475837ebbfc427530b3ee0d4d0741d2d0fc6d/rich/table.py#L442
    private static List<int> CollapseWidths(List<int> widths, List<bool> wrappable, int maxWidth)
    {
        var totalWidth = widths.Sum();
        var excessWidth = totalWidth - maxWidth;

        if (wrappable.AnyTrue())
        {
            while (totalWidth != 0 && excessWidth > 0)
            {
                var maxColumn = widths.Zip(wrappable, (first, second) => (width: first, allowWrap: second))
                    .Where(x => x.allowWrap)
                    .Max(x => x.width);

                // The widest wrappable column shrinks to the next widest one, but never below one cell.
                var secondMaxColumn = widths.Zip(wrappable, (width, allowWrap) => allowWrap && width != maxColumn ? width : 1).Max();
                var columnDifference = maxColumn - secondMaxColumn;

                var ratios = widths.Zip(wrappable, (width, allowWrap) => width == maxColumn && allowWrap ? 1 : 0).ToList();
                if (!ratios.Any(x => x != 0) || columnDifference <= 0)
                {
                    break;
                }

                var maxReduce = widths.Select(_ => Math.Min(excessWidth, columnDifference)).ToList();
                widths = Ratio.Reduce(excessWidth, ratios, maxReduce, widths);

                totalWidth = widths.Sum();
                excessWidth = totalWidth - maxWidth;
            }
        }

        return widths;
    }
}