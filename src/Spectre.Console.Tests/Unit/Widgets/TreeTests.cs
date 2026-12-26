namespace Spectre.Console.Tests.Unit;

[ExpectationPath("Widgets/Tree")]
public class TreeTests
{
    [Fact]
    [Expectation("Render")]
    public Task Should_Render_Tree_Correctly()
    {
        // Given
        var console = new TestConsole();

        var tree = new Tree(new Text("Root node")).Guide(TreeGuide.DoubleLine);

        var nestedChildren = Enumerable.Range(0, 10).Select(x => new Text($"multiple\nline {x}"));
        var child2 = new TreeNode(new Text("child2"));
        var child2Child = new TreeNode(new Text("child2-1"));
        child2.AddNode(child2Child);
        child2Child.AddNode(new TreeNode(new Text("Child2-1-1\nchild")));
        var child3 = new TreeNode(new Text("child3"));
        var child3Child = new TreeNode(new Text("single leaf\nmultiline"));
        child3Child.AddNode(new TreeNode(new Calendar(2021, 01)));
        child3.AddNode(child3Child);

        tree.AddNode("child1").AddNodes(nestedChildren);
        tree.AddNode(child2);
        tree.AddNode(child3);
        tree.AddNode("child4");

        // When
        console.Write(tree);

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    [Expectation("Render_NoChildren")]
    public Task Should_Render_Tree_With_No_Child_Nodes_Correctly()
    {
        // Given
        var console = new TestConsole();
        var tree = new Tree(new Text("Root node"));

        // When
        console.Write(tree);

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    public void Should_Throw_If_Tree_Contains_Cycles()
    {
        // Given
        var console = new TestConsole();

        var child2 = new TreeNode(new Text("child 2"));
        var child3 = new TreeNode(new Text("child 3"));
        var child1 = new TreeNode(new Text("child 1"));
        child1.AddNodes(child2, child3);
        var root = new TreeNode(new Text("Branch Node"));
        root.AddNodes(child1);
        child2.AddNode(root);

        var tree = new Tree("root node");
        tree.AddNodes(root);

        // When
        var result = Record.Exception(() => console.Write(tree));

        // Then
        result.ShouldBeOfType<CircularTreeException>();
    }

    [Fact]
    [Expectation("Render_NoChildren_OfCollapsed")]
    public void Should_Render_Tree_With_No_Child_Of_Collapsed_Nodes_Correctly()
    {
        // Given
        var console = new TestConsole();
        var tree = new Tree(new Text("Root node"));
        var node1 = new TreeNode(new Text("Node level 1"));
        node1.AddNode(new TreeNode(new Text("Node level 2")));
        tree.AddNode(node1);
        node1.Expanded = false;

        // When
        console.Write(tree);

        // Then
        console.Output.SplitLines()
            .Select(x => x.Trim())
            .ToArray()
            .ShouldBeEquivalentTo(new[]
            {
                "Root node",
                "└── Node level 1",
                string.Empty,
            });
    }

    [Fact]
    [Expectation("Render_NoChildren_IfRouteCollapsed")]
    public void Should_Render_Tree_With_No_Child_If_Route_Collapsed_Correctly()
    {
        // Given
        var console = new TestConsole();
        var tree = new Tree(new Text("Root node"));
        var node1 = new TreeNode(new Text("Node level 1"));
        node1.AddNode(new TreeNode(new Text("Node level 2")));
        tree.AddNode(node1);
        tree.Expanded = false;

        // When
        console.Write(tree);

        // Then
        console.Output.SplitLines()
            .Select(x => x.Trim())
            .ToArray()
            .ShouldBeEquivalentTo(new[]
            {
                "Root node",
                string.Empty,
            });
    }

    [Fact]
    public void Should_Measure_Tree_By_Its_Content()
    {
        // Given
        var tree = new Tree(new Text("Root"));
        tree.AddNode(new Text("child"));

        // When
        var measurement = ((IRenderable)tree).Measure(
            new RenderOptions(new Capabilities(), new Size(80, 24)), 80);

        // Then
        // "Root" is 4 cells, and "child" is 4 cells of guide + 5 cells of text.
        measurement.Min.ShouldBe(9);
        measurement.Max.ShouldBe(9);
    }

    [Fact]
    public void Should_Not_Consume_The_Whole_Width_When_Measured_With_Unlimited_Width()
    {
        // Given
        var tree = new Tree(new Text("Root"));

        // When
        var measurement = ((IRenderable)tree).Measure(
            new RenderOptions(new Capabilities(), new Size(80, 24)), 80);

        // Then
        measurement.Max.ShouldBe(4);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Should_Not_Throw_When_The_Guides_Are_Wider_Than_The_Console(int width)
    {
        // Given
        var console = new TestConsole().Width(width);
        var tree = new Tree("Root");
        tree.AddNode(new Align(new Text("child"), HorizontalAlignment.Center));

        // When
        var result = Record.Exception(() => console.Write(tree));

        // Then
        result.ShouldBeNull();
    }
}
