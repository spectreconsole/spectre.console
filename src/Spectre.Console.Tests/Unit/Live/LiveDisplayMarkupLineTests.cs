namespace Spectre.Console.Tests.Unit;

public sealed class LiveDisplayMarkupLineTests
{
    private const int Width = 24;

    private sealed class DummySpinner : Spinner
    {
        public override TimeSpan Interval => TimeSpan.FromMilliseconds(100);
        public override bool IsUnicode => true;
        public override IReadOnlyList<string> Frames => new List<string> { "*" };
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/1146")]
    public void Status_Should_Not_Mix_Live_Frame_Into_Wrapped_MarkupLine()
    {
        // Given
        var expected = RenderMarkupLines(new string('x', 29));
        var console = CreateConsole();
        var status = new Status(console)
        {
            AutoRefresh = false,
            Spinner = new DummySpinner(),
        };

        // When
        status.Start("DESCRIPTION", ctx =>
        {
            ctx.Refresh();
            console.MarkupLine(new string('x', 29));
        });

        // Then
        GetVisibleLines(console).ShouldBe(expected);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/1146")]
    public void Progress_Should_Not_Mix_Live_Frame_Into_Wrapped_MarkupLine()
    {
        // Given
        var console = CreateConsole();
        var progress = new Progress(console)
            .Columns(new TaskDescriptionColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        progress.Start(ctx =>
        {
            ctx.AddTask("DESCRIPTION");
            ctx.Refresh();
            console.MarkupLine(new string('x', 29));
        });

        // Then
        var lines = GetVisibleLines(console);
        lines[0].ShouldBe(new string('x', 24));
        lines[1].ShouldBe("xxxxx");
        lines.ShouldContain("DESCRIPTION");
        lines.ShouldNotContain(line => line.Contains("xxxxx", StringComparison.Ordinal) && line.Contains("IPTION", StringComparison.Ordinal));
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/1146")]
    public void Live_Should_Not_Mix_Live_Frame_Into_Wrapped_MarkupLine()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Live(new Rows(new Markup("HEADER"), new Markup("DESCRIPTION")))
            .AutoClear(false)
            .Start(ctx =>
            {
                ctx.Refresh();
                console.MarkupLine(new string('x', 29));
            });

        // Then
        var lines = GetVisibleLines(console);
        lines[0].ShouldBe(new string('x', 24));
        lines[1].ShouldBe("xxxxx");
        lines.ShouldContain("HEADER");
        lines.ShouldContain("DESCRIPTION");
        lines.ShouldNotContain(line => line.Contains("xxxxx", StringComparison.Ordinal) && line.Contains("IPTION", StringComparison.Ordinal));
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/1146")]
    public void Live_Should_Not_Leave_Live_Frame_Characters_After_Short_MarkupLine()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Live(new Markup("DESCRIPTION"))
            .AutoClear(false)
            .Start(ctx =>
            {
                ctx.Refresh();
                console.MarkupLine("hello");
            });

        // Then
        var lines = GetVisibleLines(console);
        lines[0].ShouldBe("hello");
        lines.ShouldContain("DESCRIPTION");
        lines.ShouldNotContain(line => line.Contains("hello", StringComparison.Ordinal) && line.Contains("IPTION", StringComparison.Ordinal));
    }

    private static TestConsole CreateConsole()
    {
        return new TestConsole()
            .Width(Width)
            .Interactive()
            .EmitAnsiSequences();
    }

    private static List<string> RenderMarkupLines(string text)
    {
        var console = CreateConsole();
        console.MarkupLine(text);
        return GetVisibleLines(console);
    }

    private static List<string> GetVisibleLines(TestConsole console)
    {
        var lines = RenderScreen(console.Output, Width)
            .Select(line => line.TrimEnd())
            .ToList();

        while (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return lines;
    }

    private static List<string> RenderScreen(string output, int width)
    {
        var rows = new List<char[]>();
        var row = 0;
        var col = 0;

        EnsureRow(rows, row, width);

        for (var i = 0; i < output.Length; i++)
        {
            var c = output[i];
            if (c == '\u001b')
            {
                i = ConsumeEscape(output, i, rows, width, ref row, ref col);
                continue;
            }

            if (c == '\r')
            {
                col = 0;
                continue;
            }

            if (c == '\n')
            {
                row++;
                col = 0;
                EnsureRow(rows, row, width);
                continue;
            }

            if (c == '\b')
            {
                col = Math.Max(0, col - 1);
                continue;
            }

            EnsureRow(rows, row, width);
            if (col >= width)
            {
                row++;
                col = 0;
                EnsureRow(rows, row, width);
            }

            rows[row][col] = c;
            col++;
        }

        return rows.ConvertAll(chars => new string(chars));
    }

    private static int ConsumeEscape(string output, int index, List<char[]> rows, int width, ref int row, ref int col)
    {
        if (index + 1 >= output.Length)
        {
            return index;
        }

        if (output[index + 1] == ']')
        {
            var end = output.IndexOf('\u0007', index + 2);
            var st = output.IndexOf("\u001b\\", index + 2, StringComparison.Ordinal);
            if (end < 0 || (st >= 0 && st < end))
            {
                end = st >= 0 ? st + 1 : output.Length - 1;
            }

            return end;
        }

        if (output[index + 1] != '[')
        {
            return index + 1;
        }

        var cursor = index + 2;
        while (cursor < output.Length && (char.IsDigit(output[cursor]) || output[cursor] is ';' or '?'))
        {
            cursor++;
        }

        if (cursor >= output.Length)
        {
            return output.Length - 1;
        }

        var args = output[(index + 2)..cursor];
        var command = output[cursor];
        var numeric = ParseFirstNumber(args);

        switch (command)
        {
            case 'A':
                row = Math.Max(0, row - Math.Max(1, numeric));
                break;
            case 'B':
                row += Math.Max(1, numeric);
                EnsureRow(rows, row, width);
                break;
            case 'C':
                col = Math.Min(width, col + Math.Max(1, numeric));
                break;
            case 'D':
                col = Math.Max(0, col - Math.Max(1, numeric));
                break;
            case 'G':
                col = Math.Max(0, Math.Max(1, numeric) - 1);
                break;
            case 'H':
            case 'f':
                row = 0;
                col = 0;
                break;
            case 'K':
                EnsureRow(rows, row, width);
                EraseLine(rows[row], col, width, numeric);
                break;
            case 'J':
                EraseDisplay(rows, row, col, width, numeric);
                break;
        }

        return cursor;
    }

    private static int ParseFirstNumber(string args)
    {
        if (string.IsNullOrEmpty(args) || args == "?")
        {
            return 0;
        }

        var value = args.TrimStart('?');
        var separator = value.IndexOf(';');
        if (separator >= 0)
        {
            value = value[..separator];
        }

        return int.TryParse(value, out var number) ? number : 0;
    }

    private static void EraseLine(char[] line, int col, int width, int mode)
    {
        var start = mode == 1 ? 0 : col;
        var end = mode == 1 ? Math.Min(col + 1, width) : width;
        if (mode == 2)
        {
            start = 0;
            end = width;
        }

        for (var i = start; i < end; i++)
        {
            line[i] = ' ';
        }
    }

    private static void EraseDisplay(List<char[]> rows, int row, int col, int width, int mode)
    {
        if (mode == 2 || mode == 3)
        {
            foreach (var line in rows)
            {
                Array.Fill(line, ' ');
            }

            return;
        }

        EnsureRow(rows, row, width);
        EraseLine(rows[row], col, width, 0);
        for (var r = row + 1; r < rows.Count; r++)
        {
            Array.Fill(rows[r], ' ');
        }
    }

    private static void EnsureRow(List<char[]> rows, int row, int width)
    {
        while (rows.Count <= row)
        {
            rows.Add(CreateBlankLine(width));
        }
    }

    private static char[] CreateBlankLine(int width)
    {
        var line = new char[width];
        Array.Fill(line, ' ');
        return line;
    }
}
