namespace Spectre.Console;

/// <summary>
/// A renderable panel.
/// </summary>
public sealed class Panel : Renderable, IHasBoxBorder, IHasBorder, IExpandable, IPaddable
{
    private readonly IRenderable _child;

    /// <inheritdoc/>
    public BoxBorder Border { get; set; } = BoxBorder.Square;

    /// <inheritdoc/>
    public bool UseSafeBorder { get; set; } = true;

    /// <inheritdoc/>
    public Style? BorderStyle { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether or not the panel should
    /// fit the available space. If <c>false</c>, the panel width will be
    /// auto calculated. Defaults to <c>false</c>.
    /// </summary>
    public bool Expand { get; set; }

    /// <summary>
    /// Gets or sets the padding.
    /// </summary>
    public Padding? Padding { get; set; } = new Padding(1, 0, 1, 0);

    /// <summary>
    /// Gets or sets the header.
    /// </summary>
    public PanelHeader? Header { get; set; }

    /// <summary>
    /// Gets or sets the width of the panel.
    /// </summary>
    public int? Width { get; set; }

    /// <summary>
    /// Gets or sets the height of the panel.
    /// </summary>
    public int? Height { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether or not the panel is inlined.
    /// </summary>
    internal bool Inline { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="Panel"/> class.
    /// </summary>
    /// <param name="text">The panel content.</param>
    public Panel(string text)
        : this(new Markup(text))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Panel"/> class.
    /// </summary>
    /// <param name="content">The panel content.</param>
    public Panel(IRenderable content)
    {
        _child = content ?? throw new ArgumentNullException(nameof(content));
    }

    /// <inheritdoc/>
    protected override Measurement Measure(RenderOptions options, int maxWidth)
    {
        var child = new Padder(_child, Padding);
        return Measure(options, maxWidth, child);
    }

    private Measurement Measure(RenderOptions options, int maxWidth, IRenderable child)
    {
        var border = options.GetSafeBorder(this);
        var edgeWidth = border is not NoBoxBorder ? GetEdgeWidth(border) : 0;
        var childWidth = child.Measure(options, maxWidth - edgeWidth);

        if (Width != null)
        {
            var width = Width.Value - edgeWidth;

            // If Width is specified, constrain or expand the measurement
            // to exactly the specified width (clamped by maxWidth)
            var constrainedWidth = Math.Min(width, maxWidth - edgeWidth);
            childWidth = new Measurement(
                Math.Min(childWidth.Min, constrainedWidth),
                constrainedWidth);
        }

        var panelWidth = childWidth.Max + edgeWidth;
        if (Width == null && Header != null)
        {
            var title = Header.Text.NormalizeNewLines().ReplaceExact("\n", " ").Trim();
            var titleWidth = ((IRenderable)new Markup(title)).Measure(options, maxWidth).Max;
            if (titleWidth > 0)
            {
                // The header needs the corners and one cell of the top border on each side
                var headerWidth = titleWidth + GetTopEdgeWidth(border) + 2;
                panelWidth = Math.Max(panelWidth, Math.Min(headerWidth, maxWidth));
            }
        }

        return new Measurement(
            childWidth.Min + edgeWidth,
            panelWidth);
    }

    /// <inheritdoc/>
    protected override IEnumerable<Segment> Render(RenderOptions options, int maxWidth)
    {
        var border = options.GetSafeBorder(this);
        var borderStyle = BorderStyle ?? Style.Plain;

        var showBorder = border is not NoBoxBorder;
        var edgeWidth = showBorder ? GetSideEdgeWidth(border) : 0;

        var child = new Padder(_child, Padding);
        var width = Measure(options, maxWidth, child);

        var panelWidth = Math.Min(!Expand ? width.Max : maxWidth, maxWidth);
        var innerWidth = panelWidth - edgeWidth;

        var height = Height != null
            ? Height - 2
            : options.Height != null
                ? options.Height - 2
                : null;

        if (!Expand)
        {
            // Set the height to the explicit height (or null)
            // if the panel isn't expandable.
            height = Height != null ? Height - 2 : null;
        }

        // Start building the panel
        var result = new List<Segment>();

        // Panel top
        if (showBorder)
        {
            AddTopBorder(result, options, border, borderStyle, panelWidth);
        }
        else
        {
            // Not showing border, but we have a header text?
            // Use a invisible border to draw the top border
            if (Header?.Text != null)
            {
                AddTopBorder(result, options, BoxBorder.None, borderStyle, panelWidth);
            }
        }

        // Split the child segments into lines.
        var childSegments = ((IRenderable)child).Render(options with { Height = height }, innerWidth);
        foreach (var (_, _, last, line) in Segment.SplitLines(childSegments, innerWidth, height).Enumerate())
        {
            if (line.Count == 1 && line[0].IsWhiteSpace)
            {
                // NOTE: This check might impact other things.
                // Hopefully not, but there is a chance.
                continue;
            }

            if (showBorder)
            {
                result.Add(new Segment(border.GetPart(BoxBorderPart.Left), borderStyle));
            }

            var content = new List<Segment>();
            content.AddRange(line);

            // Do we need to pad the panel?
            var length = line.Sum(segment => segment.CellCount());
            if (length < innerWidth)
            {
                var diff = innerWidth - length;
                content.Add(Segment.Padding(diff));
            }

            result.AddRange(content);

            if (showBorder)
            {
                result.Add(new Segment(border.GetPart(BoxBorderPart.Right), borderStyle));
            }

            // Don't emit a line break if this is the last
            // line, we're not showing the border, and we're
            // not rendering this inline.
            var emitLinebreak = !(last && !showBorder && !Inline);
            if (!emitLinebreak)
            {
                continue;
            }

            result.Add(Segment.LineBreak);
        }

        // Panel bottom
        if (showBorder)
        {
            result.Add(new Segment(border.GetPart(BoxBorderPart.BottomLeft), borderStyle));
            result.Add(new Segment(border.GetPart(BoxBorderPart.Bottom).Repeat(panelWidth - GetBottomEdgeWidth(border)), borderStyle));
            result.Add(new Segment(border.GetPart(BoxBorderPart.BottomRight), borderStyle));
        }

        // TODO: Need a better name for this?
        // If we're rendering this as part of an inline parent renderable,
        // such as columns, we should not emit the last line break.
        if (!Inline)
        {
            result.Add(Segment.LineBreak);
        }

        return result;
    }

    private void AddTopBorder(
        List<Segment> result, RenderOptions options, BoxBorder border,
        Style borderStyle, int panelWidth)
    {
        var rule = new Rule
        {
            Style = borderStyle,
            Border = border,
            TitlePadding = 1,
            TitleSpacing = 0,
            Title = Header?.Text,
            Justification = Header?.Justification ?? Justify.Left,
        };

        // Top left border
        result.Add(new Segment(border.GetPart(BoxBorderPart.TopLeft), borderStyle));

        // Top border (and header text if specified)
        result.AddRange(((IRenderable)rule).Render(options, panelWidth - GetTopEdgeWidth(border)).Where(x => !x.IsLineBreak));

        // Top right border
        result.Add(new Segment(border.GetPart(BoxBorderPart.TopRight), borderStyle));
        result.Add(Segment.LineBreak);
    }

    /// <summary>
    /// Gets the combined width of the left and right edges.
    /// Custom borders may use edges of any width, including zero,
    /// so reserve enough space for the line with the widest edges.
    /// </summary>
    /// <param name="border">The border to measure.</param>
    /// <returns>The combined width of the left and right edges.</returns>
    private static int GetEdgeWidth(BoxBorder border)
    {
        return Math.Max(
            GetSideEdgeWidth(border),
            Math.Max(GetTopEdgeWidth(border), GetBottomEdgeWidth(border)));
    }

    private static int GetTopEdgeWidth(BoxBorder border)
    {
        return GetEdgeWidth(border, BoxBorderPart.TopLeft, BoxBorderPart.TopRight);
    }

    private static int GetSideEdgeWidth(BoxBorder border)
    {
        return GetEdgeWidth(border, BoxBorderPart.Left, BoxBorderPart.Right);
    }

    private static int GetBottomEdgeWidth(BoxBorder border)
    {
        return GetEdgeWidth(border, BoxBorderPart.BottomLeft, BoxBorderPart.BottomRight);
    }

    private static int GetEdgeWidth(BoxBorder border, BoxBorderPart left, BoxBorderPart right)
    {
        return border.GetPart(left).GetCellWidth() + border.GetPart(right).GetCellWidth();
    }
}

/// <summary>
/// Contains extension methods for <see cref="Panel"/>.
/// </summary>
public static class PanelExtensions
{
    /// <summary>
    /// Sets the panel header.
    /// </summary>
    /// <param name="panel">The panel.</param>
    /// <param name="text">The header text.</param>
    /// <param name="alignment">The header alignment.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Panel Header(this Panel panel, string text, Justify? alignment = null)
    {
        ArgumentNullException.ThrowIfNull(panel);
        ArgumentNullException.ThrowIfNull(text);

        alignment ??= panel.Header?.Justification;
        return Header(panel, new PanelHeader(text, alignment));
    }

    /// <summary>
    /// Sets the panel header alignment.
    /// </summary>
    /// <param name="panel">The panel.</param>
    /// <param name="alignment">The header alignment.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Panel HeaderAlignment(this Panel panel, Justify alignment)
    {
        ArgumentNullException.ThrowIfNull(panel);

        if (panel.Header != null)
        {
            // Update existing style
            panel.Header.Justification = alignment;
        }
        else
        {
            // Create header
            Header(panel, string.Empty, alignment);
        }

        return panel;
    }

    /// <summary>
    /// Sets the panel header.
    /// </summary>
    /// <param name="panel">The panel.</param>
    /// <param name="header">The header to use.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static Panel Header(this Panel panel, PanelHeader header)
    {
        ArgumentNullException.ThrowIfNull(panel);

        panel.Header = header;
        return panel;
    }
}