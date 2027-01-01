namespace Spectre.Console;

/// <summary>
/// Represents an output that knows the column of the cursor.
/// </summary>
internal interface ICursorPositionOutput
{
    /// <summary>
    /// Gets the zero-based column of the cursor, or zero if it's unknown.
    /// </summary>
    int CursorLeft { get; }
}
