namespace Spectre.Console.Tests.Unit;

[ExpectationPath("Widgets/Padder")]
public sealed class PadderTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Should_Not_Throw_When_Panel_Gives_Less_Width_Than_The_Padding(int width)
    {
        // Given
        var console = new TestConsole().Width(width);
        var padder = new Padder(new Markup("Hello"), new Padding(2));

        // When
        var result = Record.Exception(() => console.Write(new Panel(padder)));

        // Then
        result.ShouldBeNull();
    }

    [Fact]
    [Expectation("Render")]
    public Task Should_Render_Padded_Object_Correctly()
    {
        // Given
        var console = new TestConsole().Width(60);
        var table = new Table();
        table.AddColumn("Foo");
        table.AddColumn("Bar");
        table.AddRow("Baz", "Qux");
        table.AddRow("Corgi", "Waldo");

        // When
        console.Write(new Padder(table).Padding(1, 2, 3, 4));

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("Render_Expanded")]
    public Task Should_Render_Expanded_Padded_Object_Correctly()
    {
        // Given
        var console = new TestConsole().Width(60);
        var table = new Table();
        table.AddColumn("Foo");
        table.AddColumn("Bar");
        table.AddRow("Baz", "Qux");
        table.AddRow("Corgi", "Waldo");

        // When
        console.Write(new Padder(table)
            .Padding(1, 2, 3, 4)
            .Expand());

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("Render_Nested")]
    public Task Should_Render_Padded_Object_Correctly_When_Nested_Within_Other_Object()
    {
        // Given
        var console = new TestConsole().Width(60);
        var table = new Table();
        table.AddColumn("Foo");
        table.AddColumn("Bar", c => c.PadLeft(0).PadRight(0));
        table.AddRow("Baz", "Qux");
        table.AddRow(new Text("Corgi"), new Padder(new Panel("Waldo"))
            .Padding(2, 1));

        // When
        console.Write(new Padder(table)
            .Padding(1, 2, 3, 4)
            .Expand());

        // Then
        return Verifier.Verify(console.Output);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Should_Not_Pass_A_Negative_Width_To_The_Child(int width)
    {
        // Given
        var console = new TestConsole().Width(width);
        var spy = new WidthSpy();
        var padder = new Padder(spy, new Padding(2));

        // When
        console.Write(new Panel(padder));

        // Then
        spy.MinimumSeen.ShouldNotBeNull();
        spy.MinimumSeen!.Value.ShouldBeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public void Should_Render_Aligned_Content_When_Panel_Is_Narrower_Than_Its_Padding()
    {
        // Given
        var console = new TestConsole().Width(3);
        var panel = new Panel(new Align(new Markup("abc"), HorizontalAlignment.Center));

        // When
        var result = Record.Exception(() => console.Write(panel));

        // Then
        result.ShouldBeNull();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Should_Not_Throw_When_The_Child_Is_A_Table_That_Does_Not_Fit(int width)
    {
        // Given
        var console = new TestConsole().Width(width);
        var table = new Table().AddColumns("Foo", "Bar");
        var padder = new Padder(table, new Padding(1));

        // When
        var result = Record.Exception(() => console.Write(padder));

        // Then
        result.ShouldBeNull();
    }

    private sealed class WidthSpy : Renderable
    {
        public int? MinimumSeen { get; private set; }

        protected override Measurement Measure(RenderOptions options, int maxWidth)
        {
            Track(maxWidth);
            return new Measurement(0, 0);
        }

        protected override IEnumerable<Segment> Render(RenderOptions options, int maxWidth)
        {
            Track(maxWidth);
            return [];
        }

        private void Track(int maxWidth)
        {
            MinimumSeen = MinimumSeen is null ? maxWidth : Math.Min(MinimumSeen.Value, maxWidth);
        }
    }
}
