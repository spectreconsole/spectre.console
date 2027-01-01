using System.Text;

namespace Spectre.Console.Tests;

internal sealed class CursorPositionOutput(TextWriter writer, int cursorLeft)
    : IAnsiConsoleOutput, ICursorPositionOutput
{
    public TextWriter Writer { get; } = writer;
    public bool IsTerminal => true;
    public int Width => 80;
    public int Height => 24;
    public int CursorLeft { get; } = cursorLeft;

    public void SetEncoding(Encoding encoding)
    {
    }
}
