namespace Spectre.Console.Tests.Unit;

public sealed class MarkupTests
{
    public sealed class TheLengthProperty
    {
        [Theory]
        [InlineData("Hello", 5)]
        [InlineData("Hello\nWorld", 11)]
        [InlineData("[yellow]Hello[/]", 5)]
        public void Should_Return_The_Number_Of_Characters(string input, int expected)
        {
            // Given
            var markup = new Markup(input);

            // When
            var result = markup.Length;

            // Then
            result.ShouldBe(expected);
        }
    }

    public sealed class TheLinesProperty
    {
        [Theory]
        [InlineData("Hello", 1)]
        [InlineData("Hello\nWorld", 2)]
        [InlineData("[yellow]Hello[/]\nWorld", 2)]
        public void Should_Return_The_Number_Of_Lines(string input, int expected)
        {
            // Given
            var markup = new Markup(input);

            // When
            var result = markup.Lines;

            // Then
            result.ShouldBe(expected);
        }
    }

    public sealed class TheEscapeMethod
    {
        [Theory]
        [InlineData("Hello World", "Hello World")]
        [InlineData("Hello World [", "Hello World [[")]
        [InlineData("Hello World ]", "Hello World ]]")]
        [InlineData("Hello [World]", "Hello [[World]]")]
        [InlineData("Hello [[World]]", "Hello [[[[World]]]]")]
        public void Should_Escape_Markup_As_Expected(string input, string expected)
        {
            // Given, When
            var result = Markup.Escape(input);

            // Then
            result.ShouldBe(expected);
        }
    }

    public sealed class TheRemoveMethod
    {
        [Theory]
        [InlineData("Hello World", "Hello World")]
        [InlineData("Hello [blue]World", "Hello World")]
        [InlineData("Hello [blue]World[/]", "Hello World")]
        public void Should_Remove_Markup_From_Text(string input, string expected)
        {
            // Given, When
            var result = Markup.Remove(input);

            // Then
            result.ShouldBe(expected);
        }

        [Theory]
        [InlineData("Hello", "World", "\x1B[38;5;11mHello\x1B[0m \x1B[38;5;9mWorld\x1B[0m 2021-02-03")]
        [InlineData("Hello", "World [", "\x1B[38;5;11mHello\x1B[0m \x1B[38;5;9mWorld [\x1B[0m 2021-02-03")]
        [InlineData("Hello", "World ]", "\x1B[38;5;11mHello\x1B[0m \x1B[38;5;9mWorld ]\x1B[0m 2021-02-03")]
        [InlineData("[Hello]", "World", "\x1B[38;5;11m[Hello]\x1B[0m \x1B[38;5;9mWorld\x1B[0m 2021-02-03")]
        [InlineData("[[Hello]]", "[World]", "\x1B[38;5;11m[[Hello]]\x1B[0m \x1B[38;5;9m[World]\x1B[0m 2021-02-03")]
        public void Should_Escape_Markup_When_Using_MarkupInterpolated(string input1, string input2, string expected)
        {
            // Given
            var console = new TestConsole().EmitAnsiSequences();
            var date = new DateTime(2021, 2, 3);

            // When
            console.MarkupInterpolated($"[yellow]{input1}[/] [red]{input2}[/] {date:yyyy-MM-dd}");

            // Then
            console.Output.ShouldBe(expected);
        }
    }

    [Theory]
    [InlineData("Hello [[ World ]")]
    [InlineData("Hello [[ World ] !")]
    public void Should_Throw_If_Closing_Tag_Is_Not_Properly_Escaped(string input)
    {
        // Given
        var console = new TestConsole();

        // When
        var result = Record.Exception(() => new Markup(input));

        // Then
        result.ShouldNotBeNull();
        result.ShouldBeOfType<InvalidOperationException>();
        result.Message.ShouldBe("Encountered unescaped ']' token at position 16");
    }

    [Fact]
    public void Should_Escape_Markup_Blocks_As_Expected()
    {
        // Given
        var console = new TestConsole();
        var markup = new Markup("Hello [[ World ]] !");

        // When
        console.Write(markup);

        // Then
        console.Output.ShouldBe("Hello [ World ] !");
    }

    [Theory]
    [InlineData("Hello [link=http://example.com]example.com[/]", "Hello example.com")]
    [InlineData("Hello [link=http://example.com]http://example.com[/]", "Hello http://example.com")]
    public void Should_Render_Links_As_Expected(string input, string output)
    {
        // Given
        var console = new TestConsole();
        var markup = new Markup(input);

        // When
        console.Write(markup);

        // Then
        console.Output.ShouldBe(output);
    }

    [Fact]
    public void Should_Not_Fail_With_Brackets_On_Calls_Without_Args()
    {
        // Given
        var console = new TestConsole();

        // When
        console.MarkupLine("{");

        // Then
        console.Output.NormalizeLineEndings()
            .ShouldBe("{\n");
    }

    [Fact]
    public void Can_Use_Interpolated_Markup_As_IRenderable()
    {
        // Given
        var console = new TestConsole();
        const string Num = "[value[";
        var table = new Table().AddColumns("First Column");
        table.AddRow(Markup.FromInterpolated($"Result: {Num}"));

        // When
        console.Write(table);

        // Then
        console.Output.NormalizeLineEndings().ShouldBe(@"┌─────────────────┐
│ First Column    │
├─────────────────┤
│ Result: [value[ │
└─────────────────┘
".NormalizeLineEndings());
    }
    [Fact]
    public void MarkupInterpolated_Should_Not_Throw_When_Object_ToString_Contains_Brackets()
    {
        // Given
        var console = new TestConsole();
        var obj = new CoolThing();

        // When
        Exception ex = Record.Exception(() => console.MarkupInterpolated($"This is a {obj}"));

        // Then
        ex.ShouldBeNull();
        console.Output.NormalizeLineEndings().ShouldBe("This is a This[contains, braces].");
    }

    [Fact]
    public void MarkupInterpolated_Should_Preserve_Null_For_Custom_Formatter()
    {
        // Given
        var console = new TestConsole();
        string? value = null;

        // When
        Exception ex = Record.Exception(() => console.MarkupInterpolated(new NullAwareFormatProvider(), $"Value: {value}"));

        // Then
        ex.ShouldBeNull();
        console.Output.NormalizeLineEndings().ShouldBe("Value: <null>");
    }

    [Fact]
    public void MarkupInterpolated_Should_Escape_Formattable_Arguments()
    {
        // Given
        var console = new TestConsole();
        var formattable = new BracketFormattable();

        // When
        Exception ex = Record.Exception(() => console.MarkupInterpolated($"This is a {formattable}"));

        // Then
        ex.ShouldBeNull();
        console.Output.NormalizeLineEndings().ShouldBe("This is a [brackets]");
    }

    [Fact]
    public void MarkupInterpolated_Should_Honour_Format_On_Formattable_Arguments()
    {
        // Given
        var console = new TestConsole();
        var formattable = new BracketFormattable();

        // When
        Exception ex = Record.Exception(() => console.MarkupInterpolated($"Value: {formattable:abc}"));

        // Then
        ex.ShouldBeNull();
        console.Output.NormalizeLineEndings().ShouldBe("Value: [abc]");
    }

    [Fact]
    public void MarkupInterpolated_Should_Not_Throw_When_Provider_Is_Null()
    {
        // Given
        var console = new TestConsole();
        var date = new DateTime(2021, 2, 3);

        // When
        Exception ex = Record.Exception(() => console.MarkupInterpolated(null!, $"Value: {date:yyyy-MM-dd}"));

        // Then
        ex.ShouldBeNull();
        console.Output.NormalizeLineEndings().ShouldBe("Value: 2021-02-03");
    }

    [Fact]
    public void MarkupInterpolated_Should_Fall_Back_To_Default_Formatting_When_Formatter_Returns_Null()
    {
        // Given
        var console = new TestConsole();

        // When
        Exception ex = Record.Exception(() => console.MarkupInterpolated(new NullReturningFormatProvider(), $"Value: {42}"));

        // Then
        ex.ShouldBeNull();
        console.Output.NormalizeLineEndings().ShouldBe("Value: 42");
    }

    [Fact]
    public void MarkupInterpolated_Should_Escape_Nested_Formattable_Strings()
    {
        // Given
        var console = new TestConsole().EmitAnsiSequences();
        FormattableString inner = $"[red]{42}[/]";

        // When
        Exception ex = Record.Exception(() => console.MarkupInterpolated($"Value: {inner}"));

        // Then
        ex.ShouldBeNull();
        console.Output.ShouldBe("Value: \u001b[38;5;9m42\u001b[0m");
    }

    private sealed class NullReturningFormatProvider : IFormatProvider, ICustomFormatter
    {
        public object? GetFormat(Type? formatType)
        {
            return formatType == typeof(ICustomFormatter) ? this : null;
        }

        public string Format(string? format, object? arg, IFormatProvider? formatProvider)
        {
            return null!;
        }
    }

    private sealed class BracketFormattable : IFormattable
    {
        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            return format == null ? "[brackets]" : $"[{format}]";
        }

        public override string ToString() => "[brackets]";
    }

    private class CoolThing
    {
        public override string ToString() => "This[contains, braces].";
    }

    private sealed class NullAwareFormatProvider : IFormatProvider, ICustomFormatter
    {
        public object? GetFormat(Type? formatType)
        {
            return formatType == typeof(ICustomFormatter) ? this : null;
        }

        public string Format(string? format, object? arg, IFormatProvider? formatProvider)
        {
            return arg is null ? "<null>" : arg.ToString() ?? string.Empty;
        }
    }
}
