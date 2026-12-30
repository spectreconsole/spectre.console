namespace Spectre.Console.Tests.Unit;

public sealed class ListPromptStateTests
{
    private ListPromptState<string> CreateListPromptState(int count, int pageSize, bool shouldWrap, bool searchEnabled, int initialIndex = 0, SelectionMode mode = SelectionMode.Independent)
        => new(
            Enumerable.Range(0, count).Select(i => new ListPromptItem<string>(i.ToString())).ToList(),
            text => text,
            pageSize, shouldWrap, mode, true, searchEnabled, initialIndex);

    private static ListPromptState<string> CreateListPromptStateFromItems(
        IReadOnlyList<string> items, bool searchEnabled, int initialIndex = 0)
        => new(
            items.Select(item => new ListPromptItem<string>(item)).ToList(),
            text => text,
            10, false, SelectionMode.Independent, true, searchEnabled, initialIndex);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Should_Have_Specified_Start_Index(int index)
    {
        // Given
        var state = CreateListPromptState(100, 10, false, false, initialIndex: index);

        // When
        /* noop */

        // Then
        state.Index.ShouldBe(index);
    }

    [Theory]
    [InlineData(ConsoleKey.UpArrow)]
    [InlineData(ConsoleKey.K)]
    public void Should_Decrease_Index(ConsoleKey key)
    {
        // Given
        var state = CreateListPromptState(100, 10, false, false);
        state.Update(ConsoleKey.End.ToConsoleKeyInfo());
        var index = state.Index;

        // When
        state.Update(key.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(index - 1);
    }

    [Theory]
    [InlineData(ConsoleKey.DownArrow, true)]
    [InlineData(ConsoleKey.DownArrow, false)]
    [InlineData(ConsoleKey.J, true)]
    [InlineData(ConsoleKey.J, false)]
    public void Should_Increase_Index(ConsoleKey key, bool wrap)
    {
        // Given
        var state = CreateListPromptState(100, 10, wrap, false);
        var index = state.Index;

        // When
        state.Update(key.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(index + 1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Should_Go_To_End(bool wrap)
    {
        // Given
        var state = CreateListPromptState(100, 10, wrap, false);

        // When
        state.Update(ConsoleKey.End.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(99);
    }

    [Theory]
    [InlineData(ConsoleKey.DownArrow)]
    [InlineData(ConsoleKey.J)]
    public void Should_Clamp_Index_If_No_Wrap(ConsoleKey key)
    {
        // Given
        var state = CreateListPromptState(100, 10, false, false);
        state.Update(ConsoleKey.End.ToConsoleKeyInfo());

        // When
        state.Update(key.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(99);
    }

    [Theory]
    [InlineData(ConsoleKey.DownArrow)]
    [InlineData(ConsoleKey.J)]
    public void Should_Wrap_Index_If_Wrap(ConsoleKey key)
    {
        // Given
        var state = CreateListPromptState(100, 10, true, false);
        state.Update(ConsoleKey.End.ToConsoleKeyInfo());

        // When
        state.Update(key.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(0);
    }

    [Theory]
    [InlineData(ConsoleKey.UpArrow)]
    [InlineData(ConsoleKey.K)]
    public void Should_Wrap_Index_If_Wrap_And_Down(ConsoleKey key)
    {
        // Given
        var state = CreateListPromptState(100, 10, true, false);

        // When
        state.Update(key.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(99);
    }

    [Fact]
    public void Should_Wrap_Index_If_Wrap_And_Page_Up()
    {
        // Given
        var state = CreateListPromptState(10, 100, true, false);

        // When
        state.Update(ConsoleKey.PageUp.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(0);
    }

    [Theory]
    [InlineData(ConsoleKey.UpArrow)]
    [InlineData(ConsoleKey.K)]
    public void Should_Wrap_Index_If_Wrap_And_Offset_And_Page_Down(ConsoleKey key)
    {
        // Given
        var state = CreateListPromptState(10, 100, true, false);
        state.Update(ConsoleKey.End.ToConsoleKeyInfo());
        state.Update(key.ToConsoleKeyInfo());

        // When
        state.Update(ConsoleKey.PageDown.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(8);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Not_Wrap_Page_Up_In_Leaf_Mode()
    {
        // Given
        var state = CreateListPromptState(10, 3, true, false, mode: SelectionMode.Leaf);

        // When
        state.Update(ConsoleKey.PageUp.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(0);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Not_Wrap_Page_Down_In_Leaf_Mode()
    {
        // Given
        var state = CreateListPromptState(10, 3, true, false, mode: SelectionMode.Leaf);
        state.Update(ConsoleKey.End.ToConsoleKeyInfo());

        // When
        state.Update(ConsoleKey.PageDown.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(9);
    }

    [Fact]
    public void Should_Jump_To_First_Matching_Item_When_Searching()
    {
        // Given
        var state = CreateListPromptState(10, 100, true, true);

        // When
        state.Update(ConsoleKey.D3.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(3);
    }

    [Fact]
    public void Should_Jump_Back_To_First_Item_When_Clearing_Search_Term()
    {
        // Given
        var state = CreateListPromptState(10, 100, true, true);

        // When
        state.Update(ConsoleKey.D3.ToConsoleKeyInfo());
        state.Update(ConsoleKey.Backspace.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(0);
    }

    [Fact]
    public void Should_Cycle_To_Next_Match_On_Tab()
    {
        // Given
        var state = CreateListPromptState(20, 10, shouldWrap: true, searchEnabled: true);

        // When
        state.Update(ConsoleKey.D1.ToConsoleKeyInfo());
        var moved = state.Update(ConsoleKey.Tab.ToConsoleKeyInfo());

        // Then
        moved.ShouldBeTrue();
        state.Index.ShouldBe(10);

        state.Update(ConsoleKey.Tab.ToConsoleKeyInfo());
        state.Index.ShouldBe(11);
    }

    [Fact]
    public void Should_Wrap_To_First_Match_On_Tab()
    {
        // Given
        var state = CreateListPromptState(20, 10, shouldWrap: true, searchEnabled: true);

        // When
        state.Update(ConsoleKey.D1.ToConsoleKeyInfo());

        state.Update(ConsoleKey.End.ToConsoleKeyInfo());
        state.Update(ConsoleKey.Tab.ToConsoleKeyInfo());

        // Then
        state.Index.ShouldBe(1);
    }

    [Fact]
    public void Should_Not_Cycle_When_Search_Disabled()
    {
        // Given
        var state = CreateListPromptState(20, 10, shouldWrap: true, searchEnabled: false);
        var start = state.Index;

        // When
        var moved = state.Update(ConsoleKey.Tab.ToConsoleKeyInfo());

        // Then
        moved.ShouldBeFalse();
        state.Index.ShouldBe(start);
    }

    [Fact]
    public void Should_Not_Cycle_When_Search_Empty()
    {
        // Given
        var state = CreateListPromptState(20, 10, shouldWrap: true, searchEnabled: true);
        var start = state.Index;

        // When
        var moved = state.Update(ConsoleKey.Tab.ToConsoleKeyInfo());

        // Then
        moved.ShouldBeFalse();
        state.Index.ShouldBe(start);
    }

    [Fact]
    public void Should_Not_Move_When_No_Matches_For_Search()
    {
        // Given
        var state = CreateListPromptState(10, 10, shouldWrap: true, searchEnabled: true);
        state.Update(ConsoleKey.End.ToConsoleKeyInfo());
        var indexBefore = state.Index;

        // When
        state.Update(ConsoleKey.X.ToConsoleKeyInfo());

        var moved = state.Update(ConsoleKey.Tab.ToConsoleKeyInfo());

        // Then
        moved.ShouldBeFalse();
        state.Index.ShouldBe(indexBefore);
    }

    [Fact]
    public void Should_Return_True_When_Tab_Changes_Index()
    {
        // Given
        var state = CreateListPromptState(20, 10, shouldWrap: true, searchEnabled: true);

        // When
        state.Update(ConsoleKey.D1.ToConsoleKeyInfo());
        var moved = state.Update(ConsoleKey.Tab.ToConsoleKeyInfo());

        // Then
        moved.ShouldBeTrue();
        state.Index.ShouldBe(10);
    }

    [Fact]
    public void Should_Return_False_When_Tab_Noop()
    {
        // Given
        var state = CreateListPromptState(20, 10, shouldWrap: true, searchEnabled: true);
        var start = state.Index;

        // When
        var moved = state.Update(ConsoleKey.Tab.ToConsoleKeyInfo());

        // Then
        moved.ShouldBeFalse();
        state.Index.ShouldBe(start);
    }

    [Theory]
    [InlineData(ConsoleKey.J)]
    [InlineData(ConsoleKey.K)]
    public void Should_Treat_J_And_K_As_Search_Text_When_Search_Is_Enabled(ConsoleKey key)
    {
        // Given
        var state = CreateListPromptStateFromItems(new[] { "alpha", "bravo", "charlie" }, searchEnabled: true, initialIndex: 1);

        // When
        state.Update(key.ToConsoleKeyInfo());

        // Then
        state.SearchText.ShouldBe(((char)key).ToString());
        state.Index.ShouldBe(1);
    }

    [Theory]
    [InlineData(ConsoleKey.J, 1)]
    [InlineData(ConsoleKey.K, 2)]
    public void Should_Jump_To_The_Match_Without_Also_Moving_The_Selection(ConsoleKey key, int expectedIndex)
    {
        // Given
        var state = CreateListPromptStateFromItems(new[] { "alpha", "jazz", "kite" }, searchEnabled: true);

        // When
        state.Update(key.ToConsoleKeyInfo());

        // Then
        state.SearchText.ShouldBe(((char)key).ToString());
        state.Index.ShouldBe(expectedIndex);
    }

    [Theory]
    [InlineData(ConsoleKey.J)]
    [InlineData(ConsoleKey.K)]
    public void Should_Not_Move_The_Selection_When_The_Search_Matches_Nothing(ConsoleKey key)
    {
        // Given
        var state = CreateListPromptStateFromItems(new[] { "alpha", "bravo", "charlie" }, searchEnabled: true, initialIndex: 2);
        state.Update(ConsoleKey.X.ToConsoleKeyInfo());
        var index = state.Index;

        // When
        state.Update(key.ToConsoleKeyInfo());

        // Then
        state.SearchText.ShouldBe("X" + (char)key);
        state.Index.ShouldBe(index);
    }

    [Theory]
    [InlineData(ConsoleKey.J)]
    [InlineData(ConsoleKey.K)]
    public void Should_Still_Navigate_With_J_And_K_When_Search_Is_Disabled(ConsoleKey key)
    {
        // Given
        var state = CreateListPromptStateFromItems(new[] { "alpha", "bravo", "charlie" }, searchEnabled: false, initialIndex: 1);

        // When
        state.Update(key.ToConsoleKeyInfo());

        // Then
        state.SearchText.ShouldBeEmpty();
        state.Index.ShouldBe(key == ConsoleKey.J ? 2 : 0);
    }

    [Theory]
    [InlineData(ConsoleKey.DownArrow, 2)]
    [InlineData(ConsoleKey.UpArrow, 0)]
    public void Should_Still_Navigate_With_Arrows_When_Search_Is_Enabled(ConsoleKey key, int expectedIndex)
    {
        // Given
        var state = CreateListPromptStateFromItems(new[] { "alpha", "bravo", "charlie" }, searchEnabled: true, initialIndex: 1);

        // When
        state.Update(key.ToConsoleKeyInfo());

        // Then
        state.SearchText.ShouldBeEmpty();
        state.Index.ShouldBe(expectedIndex);
    }
}
