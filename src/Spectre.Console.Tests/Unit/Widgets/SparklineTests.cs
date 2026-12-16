namespace Spectre.Console.Tests.Unit;

[ExpectationPath("Widgets/Sparkline")]
public sealed class SparklineTests
{
    private static TestConsole CreateConsole(bool unicode = true)
    {
        return new TestConsole()
            .Width(80)
            .SupportsUnicode(unicode);
    }

    [Fact]
    public void Should_Render_Ascending_Values_Across_All_Levels()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([0, 1, 2, 3, 4, 5, 6, 7]));

        // Then
        console.Output.ShouldBe("▁▂▃▄▅▆▇█");
    }

    [Fact]
    public void Should_Render_Normal_Distribution()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([1, 4, 12, 24, 30, 24, 12, 4, 1]));

        // Then
        console.Output.ShouldBe("▁▁▄▇█▇▄▁▁");
    }

    [Fact]
    public void Should_Render_Float_Values()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([0f, 3.5f, 7f]));

        // Then
        console.Output.ShouldBe("▁▅█");
    }

    [Fact]
    public void Should_Render_Negative_Range()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([-7, -6, -5, -4, -3, -2, -1, 0]));

        // Then
        console.Output.ShouldBe("▁▂▃▄▅▆▇█");
    }

    [Fact]
    public void Should_Render_Range_Crossing_Zero()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([-10, 0, 10]));

        // Then
        console.Output.ShouldBe("▁▅█");
    }

    [Fact]
    public void Should_Render_Nothing_For_Empty_Data()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline());

        // Then
        console.Output.ShouldBeEmpty();
    }

    [Fact]
    public void Should_Render_All_Zero_Values_At_Lowest_Level()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([0, 0, 0, 0]));

        // Then
        console.Output.ShouldBe("▁▁▁▁");
    }

    [Fact]
    public void Should_Render_Flat_Values_At_Lowest_Level()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([42, 42, 42]));

        // Then
        console.Output.ShouldBe("▁▁▁");
    }

    [Fact]
    public void Should_Render_Single_Value()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([3.14]));

        // Then
        console.Output.ShouldBe("▁");
    }

    [Fact]
    public void Should_Render_Non_Finite_Values_As_Gaps()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline(
            [0, double.NaN, 7, double.PositiveInfinity, double.NegativeInfinity, 7]));

        // Then
        console.Output.ShouldBe("▁ █  █");
    }

    [Fact]
    public void Should_Render_Only_Gaps_When_No_Value_Is_Finite()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([double.NaN, double.NaN]));

        // Then
        console.Output.ShouldBe("  ");
    }

    [Fact]
    public void Should_Use_Fixed_Min_And_Max_Values()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([50, 100])
            .MinValue(0)
            .MaxValue(100));

        // Then
        console.Output.ShouldBe("▅█");
    }

    [Fact]
    public void Should_Clamp_Values_Outside_Fixed_Range()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([-50, 50, 150])
            .MinValue(0)
            .MaxValue(100));

        // Then
        console.Output.ShouldBe("▁▅█");
    }

    [Fact]
    public void Should_Keep_Range_Valid_When_Only_Max_Value_Is_Below_Data()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([10, 20]).MaxValue(0));

        // Then
        console.Output.ShouldBe("██");
    }

    [Fact]
    public void Should_Keep_Range_Valid_When_Only_Min_Value_Is_Above_Data()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([10, 20]).MinValue(100));

        // Then
        console.Output.ShouldBe("▁▁");
    }

    [Fact]
    public void Should_Truncate_To_Most_Recent_Values_By_Default()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([100, 100, 0, 1, 2, 3, 4, 5, 6, 7]).MaxWidth(8));

        // Then
        console.Output.ShouldBe("▁▂▃▄▅▆▇█");
    }

    [Fact]
    public void Should_Truncate_To_Console_Width()
    {
        // Given
        var console = CreateConsole().Width(4);

        // When
        console.Write(new Sparkline([7, 7, 0, 7, 0, 7]));

        // Then
        console.Output.ShouldBe("▁█▁█");
    }

    [Fact]
    public void Should_Resample_Values_When_Configured()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([0, 0, 4, 4, 8, 8])
            .MaxWidth(3)
            .Overflow(SparklineOverflow.Resample));

        // Then
        console.Output.ShouldBe("▁▅█");
    }

    [Fact]
    public void Should_Ignore_Non_Finite_Values_When_Resampling()
    {
        // Given
        var console = CreateConsole();

        // When
        console.Write(new Sparkline([0, double.NaN, double.NaN, double.NaN, 8, 8])
            .MaxWidth(3)
            .Overflow(SparklineOverflow.Resample));

        // Then
        console.Output.ShouldBe("▁ █");
    }

    [Fact]
    public void Should_Use_Ascii_Levels_When_Unicode_Is_Not_Supported()
    {
        // Given
        var console = CreateConsole(unicode: false);

        // When
        console.Write(new Sparkline([0, 1, 2, 3, 4, 5, 6, 7]));

        // Then
        console.Output.ShouldBe("_.-~=+*#");
    }

    [Fact]
    public void Should_Measure_Width_As_Number_Of_Values()
    {
        // Given
        var sparkline = new Sparkline([1, 2, 3, 4, 5]);
        var options = RenderOptions.Create(CreateConsole());

        // When
        var measurement = ((IRenderable)sparkline).Measure(options, 80);

        // Then
        measurement.Min.ShouldBe(5);
        measurement.Max.ShouldBe(5);
    }

    [Fact]
    public void Should_Render_Nothing_When_Width_Is_Zero()
    {
        // Given
        var sparkline = new Sparkline([1, 2, 3]);
        var options = RenderOptions.Create(CreateConsole());

        // When
        var segments = ((IRenderable)sparkline).Render(options, 0);

        // Then
        segments.ShouldBeEmpty();
    }

    [Fact]
    public void Should_Replace_Data()
    {
        // Given
        var sparkline = new Sparkline([1, 2, 3]);

        // When
        sparkline.Data(4, 5).AddValue(6);

        // Then
        sparkline.Data.ShouldBe([4, 5, 6]);
    }

    [Fact]
    [Expectation("Render_Colored")]
    public Task Should_Render_With_Color()
    {
        // Given
        var console = CreateConsole()
            .Colors(ColorSystem.Standard)
            .EmitAnsiSequences();

        // When
        console.Write(new Sparkline([0, 1, 2, 3, 4, 5, 6, 7]).Color(Color.Green));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("Render_Highlighted")]
    public Task Should_Highlight_High_And_Low_Values()
    {
        // Given
        var console = CreateConsole()
            .Colors(ColorSystem.Standard)
            .EmitAnsiSequences();

        // When
        console.Write(new Sparkline([3, 1, 4, 1, 5, 9, 2, 6])
            .Color(Color.Blue)
            .HighStyle(Color.Green)
            .LowStyle(Color.Red));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("Render_Flat_Not_Highlighted")]
    public Task Should_Not_Highlight_Flat_Values()
    {
        // Given
        var console = CreateConsole()
            .Colors(ColorSystem.Standard)
            .EmitAnsiSequences();

        // When
        console.Write(new Sparkline([5, 5, 5])
            .HighStyle(Color.Green)
            .LowStyle(Color.Red));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("Render_In_Table")]
    public Task Should_Render_Inside_Table()
    {
        // Given
        var console = CreateConsole();
        var table = new Table()
            .AddColumn("Service")
            .AddColumn("Latency")
            .AddColumn("Trend");

        // When
        table.AddRow(
            new Text("api"),
            new Text("42 ms"),
            new Sparkline([30, 32, 35, 41, 38, 45, 42]));
        table.AddRow(
            new Text("db"),
            new Text("8 ms"),
            new Sparkline([12, 11, 10, 9, 9, 8, 8]));
        console.Write(table);

        // Then
        return Verifier.Verify(console.Output);
    }
}