namespace Spectre.Console;

/// <summary>
/// Contains extension methods for <see cref="IAnsiConsole"/>.
/// </summary>
public static partial class AnsiConsoleExtensions
{
    internal static async Task<string?> ReadLine(this IAnsiConsole console, Style? style, bool secret, char? mask,
        IEnumerable<string>? items = null, string? initialInput = null, bool cancelConfigured = false, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(console);

        style ??= Style.Plain;
        var text = string.Empty;

        var autocomplete = new List<string>(items ?? []);

        Queue<ConsoleKeyInfo>? injectedQueue = null;
        if (!string.IsNullOrEmpty(initialInput))
        {
            injectedQueue = new Queue<ConsoleKeyInfo>();
            foreach (var ch in initialInput)
            {
                // Console keys must be between 0 and 255
                var consoleKey = ch <= 0xFF ? (ConsoleKey)ch : ConsoleKey.Packet;
                injectedQueue.Enqueue(new ConsoleKeyInfo(ch, consoleKey, false, false, false));
            }
        }

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ConsoleKeyInfo? rawKey;
            if (injectedQueue != null && injectedQueue.Count > 0)
            {
                rawKey = injectedQueue.Dequeue();
            }
            else
            {
                rawKey = await console.Input.ReadKeyAsync(true, cancellationToken).ConfigureAwait(false);
            }

            if (rawKey == null)
            {
                continue;
            }

            var key = rawKey.Value;
            if (cancelConfigured && key.Key == ConsoleKey.Escape)
            {
                return null;
            }

            if (key.Key == ConsoleKey.Enter)
            {
                return text;
            }

            if (key.Key == ConsoleKey.Tab && autocomplete.Count > 0)
            {
                var autoCompleteDirection = key.Modifiers.HasFlag(ConsoleModifiers.Shift)
                    ? AutoCompleteDirection.Backward
                    : AutoCompleteDirection.Forward;
                var replace = AutoComplete(autocomplete, text, autoCompleteDirection);
                if (!string.IsNullOrEmpty(replace))
                {
                    // Render the suggestion
                    console.Write("\b \b".Repeat(GetEchoedWidth(text, secret)), style);
                    console.Write(replace);
                    text = replace;
                    continue;
                }
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (text.Length > 0)
                {
                    // Remove both halves of a surrogate pair
                    var isSurrogatePair = text.Length > 1 && char.IsSurrogatePair(text, text.Length - 2);
                    var removed = text.Substring(text.Length - (isSurrogatePair ? 2 : 1));
                    text = text.Substring(0, text.Length - removed.Length);

                    if (mask != null)
                    {
                        console.Write("\b \b".Repeat(GetEchoedWidth(removed, secret)));
                    }
                }

                continue;
            }

            if (!char.IsControl(key.KeyChar))
            {
                text += key.KeyChar.ToString();
                var output = key.KeyChar.ToString();
                console.Write(secret ? output.Mask(mask) : output, style);
            }
        }
    }

    private static int GetEchoedWidth(string text, bool secret)
    {
        // Secrets are echoed as one mask per character, no matter how wide the character is
        return secret ? text.Length : Cell.GetCellLength(text);
    }

    private static string AutoComplete(List<string> autocomplete, string text,
        AutoCompleteDirection autoCompleteDirection)
    {
        var found = autocomplete.Find(i => i == text);
        var replace = string.Empty;

        if (found == null)
        {
            // Get the closest match
            var next = autocomplete.Find(i => i.StartsWith(text, true, CultureInfo.InvariantCulture));
            if (next != null)
            {
                replace = next;
            }
            else if (string.IsNullOrEmpty(text))
            {
                // Use the first item
                replace = autocomplete[0];
            }
        }
        else
        {
            // Get the next match
            replace = GetAutocompleteValue(autoCompleteDirection, autocomplete, found);
        }

        return replace;
    }

    private static string GetAutocompleteValue(AutoCompleteDirection autoCompleteDirection, IList<string> autocomplete,
        string found)
    {
        var foundAutocompleteIndex = autocomplete.IndexOf(found);
        var index = autoCompleteDirection switch
        {
            AutoCompleteDirection.Forward => foundAutocompleteIndex + 1,
            AutoCompleteDirection.Backward => foundAutocompleteIndex - 1,
            _ => throw new ArgumentOutOfRangeException(nameof(autoCompleteDirection), autoCompleteDirection, null),
        };

        if (index >= autocomplete.Count)
        {
            index = 0;
        }

        if (index < 0)
        {
            index = autocomplete.Count - 1;
        }

        return autocomplete[index];
    }

    private enum AutoCompleteDirection
    {
        Forward,
        Backward,
    }
}