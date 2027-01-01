namespace Spectre.Console;

/// <summary>
/// Represents a prompt.
/// </summary>
/// <typeparam name="T">The prompt result type.</typeparam>
public sealed class TextPrompt<T> : IPrompt<T>, IHasCulture
{
    private readonly string _prompt;
    private readonly StringComparer? _comparer;

    /// <summary>
    /// Gets or sets the prompt style.
    /// </summary>
    public Style? PromptStyle { get; set; }

    /// <summary>
    /// Gets the list of choices.
    /// </summary>
    public List<T> Choices { get; } = [];

    /// <summary>
    /// Gets or sets the culture to use when converting input to object.
    /// </summary>
    public CultureInfo? Culture { get; set; }

    /// <summary>
    /// Gets or sets the message for invalid choices.
    /// </summary>
    public string InvalidChoiceMessage { get; set; } = "[red]Please select one of the available options[/]";

    /// <summary>
    /// Gets or sets a value indicating whether input should
    /// be hidden in the console.
    /// </summary>
    public bool IsSecret { get; set; }

    /// <summary>
    /// Gets or sets the character to use while masking
    /// a secret prompt.
    /// </summary>
    public char? Mask { get; set; } = '*';

    /// <summary>
    /// Gets or sets the validation error message.
    /// </summary>
    public string ValidationErrorMessage { get; set; } = "[red]Invalid input[/]";

    /// <summary>
    /// Gets or sets a value indicating whether or not
    /// choices should be shown.
    /// </summary>
    public bool ShowChoices { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether or not
    /// default values should be shown.
    /// </summary>
    public bool ShowDefaultValue { get; set; } = true;

    /// <summary>
    /// Gets or sets the default value editable state that allows the injection of the DefaultValue in the text field.
    /// If true this places the DefaultValue in the input buffer which can then be edited by the user.
    /// </summary>
    public bool EditableDefaultValue { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether or not an empty result is valid.
    /// </summary>
    public bool AllowEmpty { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the prompt line
    /// should be cleared after a successful input.
    /// </summary>
    public bool ClearOnFinish { get; set; }

    /// <summary>
    /// Gets or sets the converter to get the display string for a choice. By default
    /// the corresponding <see cref="TypeConverter"/> is used.
    /// </summary>
    public Func<T, string>? Converter { get; set; } = TypeConverterHelper.ConvertToString;

    /// <summary>
    /// Gets or sets the validator.
    /// </summary>
    public Func<T, ValidationResult>? Validator { get; set; }

    /// <summary>
    /// Gets or sets the style in which the default value is displayed. Defaults to green when <see langword="null"/>.
    /// </summary>
    public Style? DefaultValueStyle { get; set; }

    /// <summary>
    /// Gets or sets the style in which the list of choices is displayed. Defaults to blue when <see langword="null"/>.
    /// </summary>
    public Style? ChoicesStyle { get; set; }

    internal DefaultPromptValue<T>? DefaultValue { get; set; }
    internal TextPromptInputHandler? InputHandler { get; set; }

    /// <summary>
    /// Gets or sets a Func that will be triggered if Cancel is triggered by the 'ESC' key.
    /// </summary>
    public Func<T>? CancelResult { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="TextPrompt{T}"/> class.
    /// </summary>
    /// <param name="prompt">The prompt markup text.</param>
    /// <param name="comparer">The comparer used for choices.</param>
    public TextPrompt(string prompt, StringComparer? comparer = null)
    {
        _prompt = prompt ?? throw new System.ArgumentNullException(nameof(prompt));
        _comparer = comparer ?? StringComparer.OrdinalIgnoreCase;
    }

    /// <summary>
    /// Shows the prompt and requests input from the user.
    /// </summary>
    /// <param name="console">The console to show the prompt in.</param>
    /// <returns>The user input converted to the expected type.</returns>
    /// <inheritdoc/>
    public T Show(IAnsiConsole console)
    {
        return ShowAsync(console, CancellationToken.None).GetAwaiter().GetResult();
    }

    /// <inheritdoc/>
    public async Task<T> ShowAsync(IAnsiConsole console, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(console);

        return await console.RunExclusive(async () =>
        {
            var promptStyle = PromptStyle ?? Style.Plain;
            var converter = Converter ?? TypeConverterHelper.ConvertToString;
            var choices = Choices.Select(choice => converter(choice)).ToList();
            var choiceMap = Choices.ToDictionary(choice => converter(choice), choice => choice, _comparer);
            var inputhandler = InputHandler ?? AnsiConsoleExtensions.ReadLine;
            var isCancelConfigured = CancelResult is not null;

            WritePrompt(console);

            while (true)
            {
                string? input;
                if (EditableDefaultValue && DefaultValue != null)
                {
                    input = await inputhandler(console, promptStyle, IsSecret, Mask, choices,
                            converter(DefaultValue.Value), isCancelConfigured, cancellationToken)
                        .ConfigureAwait(false);
                }
                else
                {
                    input = await inputhandler(console, promptStyle, IsSecret, Mask, choices,
                            null, isCancelConfigured, cancellationToken)
                        .ConfigureAwait(false);
                }

                // input == null => 'Esc' pressed
                if (input is null && isCancelConfigured)
                {
                    console.WriteLine();
                    ClearPromptLine(console);
                    return CancelResult!();
                }

                // Nothing entered?
                if (string.IsNullOrWhiteSpace(input))
                {
                    if (DefaultValue != null)
                    {
                        var defaultValue = converter(DefaultValue.Value);
                        console.Write(IsSecret ? defaultValue.Mask(Mask) : defaultValue, promptStyle);
                        console.WriteLine();

                        ClearPromptLine(console);
                        return DefaultValue.Value;
                    }

                    if (!AllowEmpty)
                    {
                        // Erase the whitespace that was echoed, so that the next
                        // input starts at the original cursor position.
                        if (!IsSecret || Mask != null)
                        {
                            // Masked input echoes one cell per character, otherwise use the cell width
                            // (a full-width space such as U+3000 takes two cells).
                            var cells = IsSecret ? input!.Length : Cell.GetCellLength(input!);
                            console.Write("\b \b".Repeat(cells), promptStyle);
                        }

                        continue;
                    }
                }

                console.WriteLine();

                T? result;
                if (Choices.Count > 0)
                {
                    if (choiceMap.TryGetValue(input!, out result) && result != null)
                    {
                        ClearPromptLine(console);
                        return result;
                    }
                    else
                    {
                        console.MarkupLine(InvalidChoiceMessage);
                        WritePrompt(console);
                        continue;
                    }
                }
                else if (!TypeConverterHelper.TryConvertFromStringWithCulture<T>(input!, Culture, out result) ||
                         (result == null && !(AllowEmpty && string.IsNullOrEmpty(input))))
                {
                    console.MarkupLine(ValidationErrorMessage);
                    WritePrompt(console);
                    continue;
                }

                // Run all validators
                if (!ValidateResult(result!, out var validationMessage))
                {
                    console.MarkupLine(validationMessage);
                    WritePrompt(console);
                    continue;
                }

                ClearPromptLine(console);
                return result!;
            }
        }).ConfigureAwait(false);
    }

    /// <summary>
    /// Writes the prompt to the console.
    /// </summary>
    /// <param name="console">The console to write the prompt to.</param>
    private void WritePrompt(IAnsiConsole console)
    {
        ArgumentNullException.ThrowIfNull(console);

        var builder = new StringBuilder();
        builder.Append(_prompt.TrimEnd());

        var hasPromptDetails = false;
        if (ShowChoices && Choices.Count > 0)
        {
            hasPromptDetails = true;
            var converter = Converter ?? TypeConverterHelper.ConvertToString;
            var choices = string.Join("/", Choices.Select(choice => converter(choice))).EscapeMarkup();
            var choicesStyle = ChoicesStyle?.ToMarkup() ?? "blue";
            builder.AppendFormat(CultureInfo.InvariantCulture, " [{0}][[{1}]][/]", choicesStyle, choices);
        }

        if (ShowDefaultValue && DefaultValue != null)
        {
            hasPromptDetails = true;
            var converter = Converter ?? TypeConverterHelper.ConvertToString;
            var defaultValueStyle = DefaultValueStyle?.ToMarkup() ?? "green";
            var defaultValue = converter(DefaultValue.Value);

            builder.AppendFormat(
                CultureInfo.InvariantCulture,
                " [{0}]({1})[/]",
                defaultValueStyle,
                (IsSecret ? defaultValue.Mask(Mask) : defaultValue).EscapeMarkup());
        }

        var markup = builder.ToString().Trim();
        if (ShouldAppendColon(markup, hasPromptDetails))
        {
            markup += ":";
        }

        console.Markup(markup + " ");
    }

    /// <summary>
    /// A colon should be appended when prompt details are rendered, or when a plain prompt does not already end with punctuation.
    /// </summary>
    /// <param name="markup">The prompt markup.</param>
    /// <param name="hasPromptDetails">Whether the prompt includes choices or a default value.</param>
    /// <returns>Whether a colon should be appended.</returns>
    private static bool ShouldAppendColon(string markup, bool hasPromptDetails)
    {
        if (hasPromptDetails)
        {
            return true;
        }

        var prompt = Markup.Remove(markup).TrimEnd();
        return prompt.Length > 0 && char.IsLetterOrDigit(prompt[^1]);
    }

    /// <summary>
    /// Clears the prompt line when enabled.
    /// </summary>
    /// <param name="console">The console to clear the prompt from.</param>
    private void ClearPromptLine(IAnsiConsole console)
    {
        if (!ClearOnFinish)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(console);

        if (!console.Profile.Capabilities.Ansi)
        {
            return;
        }

        console.Cursor.MoveUp();
        console.Write(ControlCode.Create(console, writer =>
        {
            writer.Write("\r");
            writer.EraseInLine(2);
        }));
    }

    private bool ValidateResult(T value, [NotNullWhen(false)] out string? message)
    {
        if (Validator != null)
        {
            var result = Validator(value);
            if (!result.Successful)
            {
                message = result.Message ?? ValidationErrorMessage;
                return false;
            }
        }

        message = null;
        return true;
    }
}
