using System.Text.Json;

namespace Spectre.Console.Tests.Unit;

[ExpectationPath("Widgets/Json")]
public sealed class JsonTextTests
{
    [Fact]
    [Expectation("Render_Json")]
    public Task Should_Render_Json()
    {
        // Given
        var console = new TestConsole().Size(new Size(80, 15));
        var json = EmbeddedResourceReader
            .LoadResourceStream("Spectre.Console.Tests/Data/example.json")
            .ReadText();

        // When
        console.Write(new Panel(new JsonText(json)).Header("Some JSON"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("Render_Compact_Json")]
    public Task Should_Render_Compact_Json()
    {
        // Given
        var console = new TestConsole().Size(new Size(80, 15));
        var json = EmbeddedResourceReader
            .LoadResourceStream("Spectre.Console.Tests/Data/example.json")
            .ReadText();

        // When
        console.Write(
            new Panel(
                    new JsonText(json)
                        .Indentation(" "))
                .Header("Some JSON"));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(40)]
    [InlineData(400)]
    public void Should_Write_Valid_Json_If_NoWrap_Is_Set(int width)
    {
        // Given
        var console = new TestConsole().Width(width);
        var value = $"{new string('x', 60)} \"[quoted]\" \\ {new string('y', 60)}";
        var json = JsonSerializer.Serialize(new { id = value, items = new[] { 1, 2 } });

        // When
        console.Write(new JsonText(json).NoWrap());

        // Then
        using var document = JsonDocument.Parse(console.Output);
        document.RootElement.GetProperty("id").GetString().ShouldBe(value);
        document.RootElement.GetProperty("items").GetArrayLength().ShouldBe(2);
    }

    [Fact]
    public void Should_Wrap_Long_Lines_By_Default()
    {
        // Given
        var console = new TestConsole().Width(40);

        // When
        console.Write(new JsonText($"{{\"id\":\"{new string('x', 100)}\"}}"));

        // Then
        console.Lines.ShouldAllBe(line => line.Length <= 40);
    }

    [Fact]
    public void Should_Render_Again_If_NoWrap_Changes()
    {
        // Given
        var console = new TestConsole().Width(40);
        var value = new string('x', 100);
        var json = new JsonText($"{{\"id\":\"{value}\"}}");
        console.Write(json);
        console.Output.ShouldNotContain(value);

        // When
        json.NoWrap = true;
        console.Write(json);

        // Then
        console.Output.ShouldContain(value);
    }

    [Fact]
    public void Should_Not_Pad_Beyond_The_Longest_Line_If_NoWrap_Is_Set()
    {
        // Given
        var console = new TestConsole().Width(40);
        var json = new JsonText($"{{\"id\":\"{new string('x', 100)}\"}}").NoWrap();

        // When
        var options = RenderOptions.Create(console) with { Justification = Justify.Right };
        var segments = ((IRenderable)json).Render(options, 40);

        // Then
        Segment.SplitLines(segments).Max(line => line.CellCount()).ShouldBe(111);
    }
}