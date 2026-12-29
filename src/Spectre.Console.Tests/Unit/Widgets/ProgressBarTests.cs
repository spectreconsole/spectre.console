namespace Spectre.Console.Tests.Unit;

[ExpectationPath("Widgets/ProgressBar")]
public class ProgressBarTests
{
    [Fact]
    [Expectation("Render")]
    public async Task Should_Render_Correctly()
    {
        // Given
        var console = new TestConsole();

        var bar = new ProgressBar()
        {
            Width = 60,
            Value = 9000,
            MaxValue = 9000,
            ShowValue = true,
        };

        // When
        console.Write(bar);

        // Then
        await Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("Formatted")]
    public async Task Should_Render_ValueFormatted()
    {
        // Given
        var console = new TestConsole();

        var bar = new ProgressBar()
        {
            Width = 60,
            Value = 9000,
            MaxValue = 9000,
            ShowValue = true,
            ValueFormatter = (value, _) => value.ToString("N0", CultureInfo.InvariantCulture),
        };

        // When
        console.Write(bar);

        // Then
        await Verifier.Verify(console.Output);
    }

    [Fact]
    public void Should_Remain_Indeterminate_When_Value_Reaches_MaxValue_And_Not_Finished()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.ColorSystem = ColorSystem.TrueColor;

        var bar = new ProgressBar
        {
            Width = 10,
            Value = 100,
            MaxValue = 100,
            IsIndeterminate = true,
            IsFinished = false,
            FinishedStyle = Color.Green,
        };

        // When
        var segments = ((IRenderable)bar).Render(RenderOptions.Create(console), 10).ToList();

        // Then
        segments.Sum(s => s.Text.Length).ShouldBe(10);
        segments.ShouldAllBe(s => s.Style != Color.Green);
    }

    [Fact]
    public void Should_Render_Finished_Bar_When_Indeterminate_And_Finished()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Unicode = true;

        var bar = new ProgressBar
        {
            Width = 10,
            Value = 0,
            MaxValue = 100,
            IsIndeterminate = true,
            IsFinished = true,
            FinishedStyle = Color.Green,
        };

        // When
        var segments = ((IRenderable)bar).Render(RenderOptions.Create(console), 10).ToList();

        // Then
        segments.Count.ShouldBe(1);
        segments[0].Text.ShouldBe(new string('━', 10));
        segments[0].Style.ShouldBe(Color.Green);
    }

    [Fact]
    public void Should_Render_Finished_Bar_When_Indeterminate_And_Finished_With_Zero_MaxValue()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Unicode = true;

        var bar = new ProgressBar
        {
            Width = 10,
            Value = 0,
            MaxValue = 0,
            IsIndeterminate = true,
            IsFinished = true,
            FinishedStyle = Color.Green,
        };

        // When
        var segments = ((IRenderable)bar).Render(RenderOptions.Create(console), 10).ToList();

        // Then
        segments.Count.ShouldBe(1);
        segments[0].Text.ShouldBe(new string('━', 10));
        segments[0].Style.ShouldBe(Color.Green);
    }
}