using System.ComponentModel;

namespace Spectre.Console.Tests.Unit;

[ExpectationPath("Prompts/Text")]
public sealed class TextPromptTests
{
    [Fact]
    public void Should_Return_Entered_Text()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushTextWithEnter("Hello World");

        // When
        var result = console.Prompt(new TextPrompt<string>("Enter text:"));

        // Then
        result.ShouldBe("Hello World");
    }

    [Theory]
    [InlineData("   ", 3)]
    [InlineData(" ", 1)]
    [InlineData("\u3000", 2)]
    [InlineData(" \u3000 ", 4)]
    public void Should_Erase_Whitespace_And_Reprompt_On_Same_Line_If_Empty_Is_Not_Allowed(string whitespace, int cells)
    {
        // Given
        var console = new TestConsole();
        foreach (var character in whitespace)
        {
            // Pushed as space key presses, since the test input can't map characters such as U+3000.
            console.Input.PushKey(new ConsoleKeyInfo(character, ConsoleKey.Spacebar, false, false, false));
        }

        console.Input.PushKey(ConsoleKey.Enter);
        console.Input.PushTextWithEnter("Hello");

        // When
        var result = console.Prompt(new TextPrompt<string>("Enter text:"));

        // Then
        result.ShouldBe("Hello");
        console.Output.ShouldContain("Enter text: " + whitespace + "\b \b".Repeat(cells) + "Hello");
    }

    [Fact]
    public void Should_Escape_Markup_In_Default_Value()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = console.Prompt(
            new TextPrompt<string>("Query:")
                .DefaultValue("root['config'][0]"));

        // Then
        result.ShouldBe("root['config'][0]");
        console.Output.ShouldContain("(root['config'][0])");
    }

    [Fact]
    [Expectation("ConversionError")]
    public Task Should_Return_Validation_Error_If_Value_Cannot_Be_Converted()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushTextWithEnter("ninety-nine");
        console.Input.PushTextWithEnter("99");

        // When
        console.Prompt(new TextPrompt<int>("Age?"));

        // Then
        return Verifier.Verify(console.Lines);
    }

    [Fact]
    [Expectation("DefaultValue")]
    public Task Should_Chose_Default_Value_If_Nothing_Is_Entered()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(
            new TextPrompt<string>("Favorite fruit?")
                .AddChoice("Banana")
                .AddChoice("Orange")
                .DefaultValue("Banana"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("InvalidChoice")]
    public Task Should_Return_Error_If_An_Invalid_Choice_Is_Made()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushTextWithEnter("Apple");
        console.Input.PushTextWithEnter("Banana");

        // When
        console.Prompt(
            new TextPrompt<string>("Favorite fruit?")
                .AddChoice("Banana")
                .AddChoice("Orange")
                .DefaultValue("Banana"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("AcceptChoice")]
    public Task Should_Accept_Choice_In_List()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushTextWithEnter("Orange");

        // When
        console.Prompt(
            new TextPrompt<string>("Favorite fruit?")
                .AddChoice("Banana")
                .AddChoice("Orange")
                .DefaultValue("Banana"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    public void Should_Escape_Markup_In_Choices()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushTextWithEnter("[b]");

        // When
        var result = console.Prompt(
            new TextPrompt<string>("Option?")
                .AddChoice("[a]")
                .AddChoice("[b]"));

        // Then
        result.ShouldBe("[b]");
        console.Output.ShouldContain("[[a]/[b]]");
    }

    [Fact]
    [Expectation("AutoComplete_Empty")]
    public Task Should_Auto_Complete_To_First_Choice_If_Pressing_Tab_On_Empty_String()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushKey(ConsoleKey.Tab);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(
            new TextPrompt<string>("Favorite fruit?")
                .AddChoice("Banana")
                .AddChoice("Orange")
                .DefaultValue("Banana"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("AutoComplete_BestMatch")]
    public Task Should_Auto_Complete_To_Best_Match()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushText("Band");
        console.Input.PushKey(ConsoleKey.Tab);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(
            new TextPrompt<string>("Favorite fruit?")
                .AddChoice("Banana")
                .AddChoice("Bandana")
                .AddChoice("Orange"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("AutoComplete_NextChoice")]
    public Task Should_Auto_Complete_To_Next_Choice_When_Pressing_Tab_On_A_Match()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushText("Apple");
        console.Input.PushKey(ConsoleKey.Tab);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(
            new TextPrompt<string>("Favorite fruit?")
                .AddChoice("Apple")
                .AddChoice("Banana")
                .AddChoice("Orange"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("AutoComplete_PreviousChoice")]
    public Task Should_Auto_Complete_To_Previous_Choice_When_Pressing_ShiftTab_On_A_Match()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushText("Ban");
        console.Input.PushKey(ConsoleKey.Tab);
        console.Input.PushKey(ConsoleKey.Tab);
        var shiftTab = new ConsoleKeyInfo((char)ConsoleKey.Tab, ConsoleKey.Tab, true, false, false);
        console.Input.PushKey(shiftTab);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(
            new TextPrompt<string>("Favorite fruit?")
                .AddChoice("Banana")
                .AddChoice("Bandana")
                .AddChoice("Orange"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("CustomValidation")]
    public Task Should_Return_Error_If_Custom_Validation_Fails()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushTextWithEnter("22");
        console.Input.PushTextWithEnter("102");
        console.Input.PushTextWithEnter("ABC");
        console.Input.PushTextWithEnter("99");

        // When
        console.Prompt(
            new TextPrompt<int>("Guess number:")
                .ValidationErrorMessage("Invalid input")
                .Validate(age =>
                {
                    if (age < 99)
                    {
                        return ValidationResult.Error("Too low");
                    }
                    else if (age > 99)
                    {
                        return ValidationResult.Error("Too high");
                    }

                    return ValidationResult.Success();
                }));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("CustomConverter")]
    public Task Should_Use_Custom_Converter()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushTextWithEnter("Banana");

        // When
        var result = console.Prompt(
            new TextPrompt<(int, string)>("Favorite fruit?")
                .AddChoice((1, "Apple"))
                .AddChoice((2, "Banana"))
                .WithConverter(testData => testData.Item2));

        // Then
        result.Item1.ShouldBe(2);
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("SecretDefaultValue")]
    public Task Should_Choose_Masked_Default_Value_If_Nothing_Is_Entered_And_Prompt_Is_Secret()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(
            new TextPrompt<string>("Favorite fruit?")
                .Secret()
                .DefaultValue("Banana"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("SecretValueBackspaceNullMask")]
    public Task Should_Not_Erase_Prompt_Text_On_Backspace_If_Prompt_Is_Secret_And_Mask_Is_Null()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushText("Bananas");
        console.Input.PushKey(ConsoleKey.Backspace);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(
            new TextPrompt<string>("Favorite fruit?")
                .Secret(null));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("SecretDefaultValueCustomMask")]
    public Task Should_Choose_Custom_Masked_Default_Value_If_Nothing_Is_Entered_And_Prompt_Is_Secret_And_Mask_Is_Custom()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(
            new TextPrompt<string>("Favorite fruit?")
                .Secret('-')
                .DefaultValue("Banana"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("SecretDefaultValueNullMask")]
    public Task Should_Choose_Empty_Masked_Default_Value_If_Nothing_Is_Entered_And_Prompt_Is_Secret_And_Mask_Is_Null()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(
            new TextPrompt<string>("Favorite fruit?")
                .Secret(null)
                .DefaultValue("Banana"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("NoSuffix")]
    public Task Should_Not_Append_Questionmark_Or_Colon_If_No_Choices_Are_Set()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushTextWithEnter("Orange");

        // When
        console.Prompt(
            new TextPrompt<string>("Enter command$"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("Issue_1638")]
    public Task Should_Append_Colon_When_No_Default_Value_Is_Set()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushTextWithEnter("input");

        // When
        console.Prompt(
            new TextPrompt<string>("no default, with suffix"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("DefaultValueStyleNotSet")]
    public Task Uses_default_style_for_default_value_if_no_style_is_set()
    {
        // Given
        var console = new TestConsole
        {
            EmitAnsiSequences = true,
        };
        console.Input.PushTextWithEnter("Input");

        var prompt = new TextPrompt<string>("Enter Value:")
                .ShowDefaultValue()
                .DefaultValue("default");

        // When
        console.Prompt(prompt);

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("DefaultValueStyleSet")]
    public Task Uses_specified_default_value_style()
    {
        // Given
        var console = new TestConsole
        {
            EmitAnsiSequences = true,
        };
        console.Input.PushTextWithEnter("Input");

        var prompt = new TextPrompt<string>("Enter Value:")
                .ShowDefaultValue()
                .DefaultValue("default")
                .DefaultValueStyle(Color.Red);

        // When
        console.Prompt(prompt);

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("ChoicesStyleNotSet")]
    public Task Uses_default_style_for_choices_if_no_style_is_set()
    {
        // Given
        var console = new TestConsole
        {
            EmitAnsiSequences = true,
        };
        console.Input.PushTextWithEnter("Choice 2");

        var prompt = new TextPrompt<string>("Enter Value:")
                .ShowChoices()
                .AddChoice("Choice 1")
                .AddChoice("Choice 2");

        // When
        console.Prompt(prompt);

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("ChoicesStyleSet")]
    public Task Uses_the_specified_choices_style()
    {
        // Given
        var console = new TestConsole
        {
            EmitAnsiSequences = true,
        };
        console.Input.PushTextWithEnter("Choice 2");

        var prompt = new TextPrompt<string>("Enter Value:")
                .ShowChoices()
                .AddChoice("Choice 1")
                .AddChoice("Choice 2")
                .ChoicesStyle(Color.Red);

        // When
        console.Prompt(prompt);

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("InvalidDefaultChoice")]
    public Task Should_Return_Error_If_Default_Choice_Invalid()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushTextWithEnter("");
        console.Input.PushTextWithEnter("a");

        // When
        console.Prompt(
            new TextPrompt<string>("Favorite fruit?")
                .AddChoice("Banana")
                .AddChoice("Orange")
                .DefaultValue("Banan")
                .ShowDefaultValue(true)
                .EditableDefaultValue(true));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("ClearOnFinish")]
    public Task Should_Clear_Prompt_Line_When_ClearOnFinish_Is_Enabled()
    {
        // Given
        var console = new TestConsole
        {
            EmitAnsiSequences = true,
        };
        console.Input.PushTextWithEnter("secret-value");

        // When
        console.Prompt(
            new TextPrompt<string>("Enter a value")
                .Secret()
                .ClearOnFinish());

        // Then
        return Verifier.Verify(console.Output);
    }

    [Theory]
    [InlineData("yes")]
    [InlineData("Yes")]
    [InlineData("YES")]
    public async Task Uses_case_insensitive_comparison_when_no_comparer_is_passed(string input)
    {
        // Given
        var console = new TestConsole { EmitAnsiSequences = true, };
        console.Input.PushTextWithEnter(input);

        var prompt = new TextPrompt<string>("Was the tool helpful?")
            .AddChoices(["Yes", "Partially", "No"]);

        // When
        var result = await console.PromptAsync(prompt);

        // Then
        result.ShouldBe("Yes");
    }

    [Fact]
    public void Validate_BoolOverload_ShortCircuits()
    {
        // Given
        var prompt = new TextPrompt<string>("Enter:");
        var secondInvoked = false;

        prompt
            .Validate(s => s.Length >= 3, "too short")
            .Validate(s =>
            {
                secondInvoked = true;
                return s.Contains("a");
            }, "missing a");

        // When
        var result = prompt.Validator?.Invoke("ab");

        // Then
        result.ShouldBeEquivalentTo(ValidationResult.Error("too short"));
        secondInvoked.ShouldBeFalse();
    }

    [Fact]
    public void Validate_BoolOverload_Returns_Chained_Validation_Error()
    {
        // Given
        var prompt = new TextPrompt<string>("Enter:");
        var secondInvoked = false;

        prompt
            .Validate(s => s.Length >= 3, "too short")
            .Validate(s =>
            {
                secondInvoked = true;
                return s.Contains("a");
            }, "missing a");

        // When
        var result = prompt.Validator?.Invoke("bbc");

        // Then
        result.ShouldBeEquivalentTo(ValidationResult.Error("missing a"));
        secondInvoked.ShouldBeTrue();
    }

    [Fact]
    public void Validate_BoolOverload_Returns_Success_When_All_Validators_Pass()
    {
        // Given
        var prompt = new TextPrompt<string>("Enter:");

        prompt
            .Validate(s => s.Length >= 3, "too short")
            .Validate(s => s.Contains("a"), "missing a");

        // When
        var result = prompt.Validator?.Invoke("abc");

        // Then
        result.ShouldBeEquivalentTo(ValidationResult.Success());
    }

    [Fact]
    public void Validate_FuncOverload_ShortCircuits()
    {
        // Given
        var prompt = new TextPrompt<string>("Enter:");
        var secondInvoked = false;

        prompt
            .Validate(s => s.Length < 3 ? ValidationResult.Error("too short") : ValidationResult.Success())
            .Validate(s =>
            {
                secondInvoked = true;
                return s.Contains("a") ? ValidationResult.Success() : ValidationResult.Error("missing a");
            });

        // When
        var result = prompt.Validator?.Invoke("ab");

        // Then
        result.ShouldBeEquivalentTo(ValidationResult.Error("too short"));
        secondInvoked.ShouldBeFalse();
    }

    [Fact]
    public void Validate_FuncOverload_Returns_Chained_Validation_Error()
    {
        // Given
        var prompt = new TextPrompt<string>("Enter:");
        var secondInvoked = false;

        prompt
            .Validate(s => s.Length < 3 ? ValidationResult.Error("too short") : ValidationResult.Success())
            .Validate(s =>
            {
                secondInvoked = true;
                return s.Contains("a") ? ValidationResult.Success() : ValidationResult.Error("missing a");
            });

        // When
        var result = prompt.Validator?.Invoke("bbc");

        // Then
        result.ShouldBeEquivalentTo(ValidationResult.Error("missing a"));
        secondInvoked.ShouldBeTrue();
    }

    [Fact]
    public void Validate_FuncOverload_Returns_Success_When_All_Validators_Pass()
    {
        // Given
        var prompt = new TextPrompt<string>("Enter:");

        prompt
            .Validate(s => s.Length < 3 ? ValidationResult.Error("too short") : ValidationResult.Success())
            .Validate(s => s.Contains("a") ? ValidationResult.Success() : ValidationResult.Error("missing a"));

        // When
        var result = prompt.Validator?.Invoke("abc");

        // Then
        result.ShouldBeEquivalentTo(ValidationResult.Success());
    }

    [Fact]
    public void Validate_MixedOverloads_ShortCircuits()
    {
        // Given
        var prompt = new TextPrompt<string>("Enter:");
        var secondInvoked = false;

        prompt
            .Validate(s => s.Length >= 3, "too short")
            .Validate(s =>
            {
                secondInvoked = true;
                return s.Contains("a") ? ValidationResult.Success() : ValidationResult.Error("missing a");
            });

        // When
        var result = prompt.Validator?.Invoke("ab");

        // Then
        result.ShouldBeEquivalentTo(ValidationResult.Error("too short"));
        secondInvoked.ShouldBeFalse();
    }

    [Fact]
    public void Validate_MixedOverloads_Returns_Chained_Validation_Error()
    {
        // Given
        var prompt = new TextPrompt<string>("Enter:");
        var secondInvoked = false;

        prompt
            .Validate(s => s.Length >= 3, "too short")
            .Validate(s =>
            {
                secondInvoked = true;
                return s.Contains("a") ? ValidationResult.Success() : ValidationResult.Error("missing a");
            });

        // When
        var result = prompt.Validator?.Invoke("bbc");

        // Then
        result.ShouldBeEquivalentTo(ValidationResult.Error("missing a"));
        secondInvoked.ShouldBeTrue();
    }

    [Fact]
    public void Validate_MixedOverloads_Returns_Success_When_All_Validators_Pass()
    {
        // Given
        var prompt = new TextPrompt<string>("Enter:");

        prompt
            .Validate(s => s.Length >= 3, "too short")
            .Validate(s => s.Contains("a") ? ValidationResult.Success() : ValidationResult.Error("missing a"));

        // When
        var result = prompt.Validator?.Invoke("abc");

        // Then
        result.ShouldBeEquivalentTo(ValidationResult.Success());
    }

    [Fact]
    public void Validate_MixedOverloads_WithThreeValidators_Returns_ThirdValidationError()
    {
        // Given
        var prompt = new TextPrompt<string>("Enter:");
        var secondInvoked = false;
        var thirdInvoked = false;

        prompt
            .Validate(s => s.Length >= 3, "too short")
            .Validate(s =>
            {
                secondInvoked = true;
                return s.Contains("a")
                    ? ValidationResult.Success()
                    : ValidationResult.Error("missing a");
            })
            .Validate(s =>
            {
                thirdInvoked = true;
                return s.EndsWith("z");
            }, "must end with z");

        // When
        var result = prompt.Validator?.Invoke("abc");

        // Then
        result.ShouldBeEquivalentTo(ValidationResult.Error("must end with z"));
        secondInvoked.ShouldBeTrue();
        thirdInvoked.ShouldBeTrue();
    }

    [Fact]
    public void Validate_MixedOverloads_WithThreeValidators_Returns_Success_When_All_Validators_Pass()
    {
        // Given
        var prompt = new TextPrompt<string>("Enter:");
        var secondInvoked = false;
        var thirdInvoked = false;

        prompt
            .Validate(s => s.Length >= 3, "too short")
            .Validate(s =>
            {
                secondInvoked = true;
                return s.Contains("a")
                    ? ValidationResult.Success()
                    : ValidationResult.Error("missing a");
            })
            .Validate(s =>
            {
                thirdInvoked = true;
                return s.EndsWith("z");
            }, "must end with z");

        // When
        var result = prompt.Validator?.Invoke("abz");

        // Then
        result.ShouldBeEquivalentTo(ValidationResult.Success());
        secondInvoked.ShouldBeTrue();
        thirdInvoked.ShouldBeTrue();
    }

    [Fact]
    public void Should_Return_CancelResult_On_Cancel_DirectFuncVersion()
    {
        // Given
        const string Expected = "Cancelled";
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Escape);

        // When
        var prompt = new TextPrompt<string>("Title");

        prompt.CancelResult = () => Expected;

        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(Expected);
    }

    [Fact]
    public void Should_Return_CancelResult_On_Cancel_FuncVersion()
    {
        // Given
        const string Expected = "Cancelled";
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Escape);

        // When
        var prompt = new TextPrompt<string>("Title")
                .AddCancelResult(() => Expected);
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(Expected);
    }

    [Fact]
    public void Should_Return_CancelResult_On_Cancel_ValueVersion()
    {
        // Given
        const string Expected = "Cancelled";
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Escape);

        // When
        var prompt = new TextPrompt<string>("Title")
                .AddCancelResult(Expected);

        var result = prompt.Show(console);

        // Then
        result.ShouldBe(Expected);
    }

    [Fact]
    public void Should_Return_CancelResult_On_Cancel_ValueVersion_Null()
    {
        // Given
        const string? Expected = null;
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Escape);

        // When
        var prompt = new TextPrompt<string?>("Title")
                .AddCancelResult(Expected);

        var result = prompt.Show(console);

        // Then
        result.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    public void Should_Ignore_Escape_If_CancelResult_Not_Set(string input)
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushText(input);
        console.Input.PushKey(ConsoleKey.Escape);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new TextPrompt<string>("Title").AllowEmpty();
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(input);
    }

    [Fact]
    public void Should_Ignore_Escape_If_CancelResult_Not_Set_But_DefaultValue_Is()
    {
        // Given
        const string Expected = "default";
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Escape);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new TextPrompt<string>("Title").DefaultValue(Expected);
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(Expected);
    }

    [Fact]
    [Expectation("CancelResult")]
    public Task Should_Continue_On_NewLine_If_Cancel_Triggered()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushKey(ConsoleKey.Escape);

        // When
        console.Prompt(
            new TextPrompt<string?>("Cancel should set newline")
                .AddCancelResult((string?)null));
        console.WriteLine("On a new line?");

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2132")]
    public void Should_Accept_Non_Ascii_Default_Value_When_Editable()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = console.Prompt(
            new TextPrompt<string>("Enter text:")
                .DefaultValue("ㅎ")
                .EditableDefaultValue(true));

        // Then
        result.ShouldBe("ㅎ");
    }

    [Fact]
    public void Should_Backspace_Remove_Surrogate_Pair_As_Single_Rune_Leaving_Preceding_Char()
    {
        // Given
        var console = new TestConsole();
        PushUnicodeText(console, "a😀");
        console.Input.PushKey(ConsoleKey.Backspace);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = console.Prompt(new TextPrompt<string>("Enter:"));

        // Then
        result.ShouldBe("a");
    }

    [Fact]
    public void Should_Backspace_Remove_Lone_Emoji_Leaving_Empty_String()
    {
        // Given
        var console = new TestConsole();
        PushUnicodeText(console, "😀");
        console.Input.PushKey(ConsoleKey.Backspace);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = console.Prompt(new TextPrompt<string>("Enter:").AllowEmpty());

        // Then
        result.ShouldBe(string.Empty);
    }

    [Fact]
    public void Should_Backspace_Through_Mixed_Width_Sequence_Peeling_One_Rune_At_A_Time()
    {
        // Given
        var console = new TestConsole();
        PushUnicodeText(console, "a한😀");
        console.Input.PushKey(ConsoleKey.Backspace);
        console.Input.PushKey(ConsoleKey.Backspace);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = console.Prompt(new TextPrompt<string>("Enter:"));

        // Then
        result.ShouldBe("a");
    }

    [Fact]
    [Expectation("SecretValueBackspaceWideChar")]
    public Task Should_Erase_One_Mask_Cell_Per_Backspace_For_Wide_Char_In_Secret_Mode()
    {
        // Given
        var console = new TestConsole();
        PushUnicodeText(console, "한");
        console.Input.PushKey(ConsoleKey.Backspace);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(new TextPrompt<string>("Enter:").Secret().AllowEmpty());

        // Then
        return Verifier.Verify(console.Output);
    }

    [Theory]
    [InlineData("한", 1)]
    [InlineData("😀", 2)]
    public void Should_Erase_Every_Mask_Of_The_Last_Character_In_Secret_Mode(string input, int masks)
    {
        // Given
        var console = new TestConsole();
        PushUnicodeText(console, input);
        console.Input.PushKey(ConsoleKey.Backspace);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(new TextPrompt<string>("Enter:").Secret().AllowEmpty());

        // Then
        console.Output.Count(c => c == '*').ShouldBe(masks);
        console.Output.Count(c => c == '\b').ShouldBe(masks * 2);
    }

    [Fact]
    [Expectation("AutocompleteWideCharErase")]
    public Task Should_Erase_By_Cell_Width_When_Autocomplete_Replaces_Wide_Char_Text()
    {
        // Given
        var console = new TestConsole();
        PushUnicodeText(console, "한");
        console.Input.PushKey(ConsoleKey.Tab);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(
            new TextPrompt<string>("Choose:")
                .AddChoice("한국어")
                .AddChoice("English"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    public void Should_Erase_One_Mask_Per_Character_When_Autocomplete_Replaces_Secret_Text()
    {
        // Given
        var console = new TestConsole();
        PushUnicodeText(console, "한");
        console.Input.PushKey(ConsoleKey.Tab);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        console.Prompt(new TextPrompt<string>("Choose:").Secret().AddChoice("한국어"));

        // Then
        console.Output.Count(c => c == '\b').ShouldBe(2);
    }

    [Fact]
    public void Should_Return_Null_For_Empty_Input_If_Nullable_Value_Type_Allows_Empty()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = console.Prompt(new TextPrompt<int?>("Age?").AllowEmpty());

        // Then
        result.ShouldBeNull();
        console.Output.ShouldNotContain("Invalid input");
    }

    [Fact]
    public void Should_Return_Null_For_Empty_Input_If_Reference_Type_Allows_Empty()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = console.Prompt(new TextPrompt<Uri?>("Url?").AllowEmpty());

        // Then
        result.ShouldBeNull();
        console.Output.ShouldNotContain("Invalid input");
    }

    [Fact]
    public void Should_Run_Validator_With_Null_For_Empty_Input()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushKey(ConsoleKey.Enter);
        console.Input.PushTextWithEnter("42");
        var values = new List<int?>();

        // When
        var result = console.Prompt(
            new TextPrompt<int?>("Age?")
                .AllowEmpty()
                .Validate(value =>
                {
                    values.Add(value);
                    return value != null;
                }, "Age is required"));

        // Then
        result.ShouldBe(42);
        values.ShouldBe([null, 42]);
        console.Output.ShouldContain("Age is required");
    }

    [Fact]
    public void Should_Return_Validation_Error_For_Empty_Input_If_Type_Cannot_Be_Null()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushKey(ConsoleKey.Enter);
        console.Input.PushTextWithEnter("42");

        // When
        var result = console.Prompt(new TextPrompt<int>("Age?").AllowEmpty());

        // Then
        result.ShouldBe(42);
        console.Output.ShouldContain("Invalid input");
    }

    [Fact]
    public void Should_Return_Validation_Error_If_Non_Empty_Input_Is_Converted_To_Null()
    {
        // Given
        var console = new TestConsole();
        console.Input.PushTextWithEnter("nothing");
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = console.Prompt(new TextPrompt<AlwaysNull?>("Value?").AllowEmpty());

        // Then
        result.ShouldBeNull();
        console.Output.ShouldContain("Invalid input");
    }

    private static void PushUnicodeText(TestConsole console, string text)
    {
        foreach (var character in text)
        {
            console.Input.PushKey(new ConsoleKeyInfo(character, ConsoleKey.Packet, false, false, false));
        }
    }

    [TypeConverter(typeof(AlwaysNullConverter))]
    public sealed class AlwaysNull
    {
    }

    public sealed class AlwaysNullConverter : TypeConverter
    {
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            return null;
        }
    }
}