using System.Threading;

namespace Spectre.Console.Tests.Unit;

public sealed class MultiSelectionPromptTests
{
    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2168")]
    public async Task Should_Clear_Prompt_And_Show_Cursor_When_Cancelled()
    {
        // Given
        var console = new TestConsole().EmitAnsiSequences();
        console.Profile.Capabilities.Interactive = true;
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var prompt = new MultiSelectionPrompt<string>().AddChoices("First", "Second");

        // When
        await Should.ThrowAsync<OperationCanceledException>(
            () => prompt.ShowAsync(console, cancellation.Token));

        // Then
        console.Output.ShouldContain("\e[?25l");
        console.Output.ShouldEndWith("\e[2K\e[?25h");
    }

    [Fact]
    public void Should_Not_Mark_Item_As_Selected_By_Default()
    {
        // Given
        var prompt = new MultiSelectionPrompt<int>();

        // When
        var choice = prompt.AddChoice(32);

        // Then
        choice.IsSelected.ShouldBeFalse();
    }

    [Fact]
    public void Should_Mark_Item_As_Selected()
    {
        // Given
        var prompt = new MultiSelectionPrompt<int>();
        var choice = prompt.AddChoice(32);

        // When
        prompt.Select(32);

        // Then
        choice.IsSelected.ShouldBeTrue();
    }

    [Fact]
    public void Should_Mark_Custom_Item_As_Selected_If_The_Same_Reference_Is_Used()
    {
        // Given
        var prompt = new MultiSelectionPrompt<CustomItem>();
        var item = new CustomItem { X = 18, Y = 32 };
        var choice = prompt.AddChoice(item);

        // When
        prompt.Select(item);

        // Then
        choice.IsSelected.ShouldBeTrue();
    }

    [Fact]
    public void Should_Mark_Custom_Item_As_Selected_If_A_Comparer_Is_Provided()
    {
        // Given
        var prompt = new MultiSelectionPrompt<CustomItem>(new CustomItem.Comparer());
        var choice = prompt.AddChoice(new CustomItem { X = 18, Y = 32 });

        // When
        prompt.Select(new CustomItem { X = 18, Y = 32 });

        // Then
        choice.IsSelected.ShouldBeTrue();
    }

    [Fact]
    public void Should_Get_The_Direct_Parent()
    {
        // Given
        var prompt = new MultiSelectionPrompt<string>();
        prompt.AddChoice("root").AddChild("level-1").AddChild("level-2").AddChild("item");

        // When
        var actual = prompt.GetParent("item");

        // Then
        actual.ShouldBe("level-2");
    }

    [Fact]
    public void Should_Get_The_List_Of_All_Parents()
    {
        // Given
        var prompt = new MultiSelectionPrompt<string>();
        prompt.AddChoice("root").AddChild("level-1").AddChild("level-2").AddChild("item");

        // When
        var actual = prompt.GetParents("item");

        // Then
        actual.ShouldBe(["root", "level-1", "level-2"]);
    }

    [Fact]
    public void Should_Get_An_Empty_List_Of_Parents_For_Root_Node()
    {
        // Given
        var prompt = new MultiSelectionPrompt<string>();
        prompt.AddChoice("root");

        // When
        var actual = prompt.GetParents("root");

        // Then
        actual.ShouldBeEmpty();
    }

    [Fact]
    public void Should_Get_Null_As_Direct_Parent_Of_Root_Node()
    {
        // Given
        var prompt = new MultiSelectionPrompt<string>();
        prompt.AddChoice("root");

        // When
        var actual = prompt.GetParent("root");

        // Then
        actual.ShouldBeNull();
    }

    [Fact]
    public void Should_Throw_When_Getting_Parents_Of_Non_Existing_Node()
    {
        // Given
        var prompt = new MultiSelectionPrompt<string>();
        prompt.AddChoice("root").AddChild("level-1").AddChild("level-2").AddChild("item");

        // When
        Action action = () => prompt.GetParents("non-existing");

        // Then
        action.ShouldThrow<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Should_Throw_Meaningful_Exception_For_Empty_Prompt()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);

        var prompt = new MultiSelectionPrompt<string>();

        // When
        Action action = () => prompt.Show(console);

        // Then
        var exception = action.ShouldThrow<InvalidOperationException>();
        exception.Message.ShouldBe(
            "Cannot show an empty selection prompt. Please call the AddChoice() method to configure the prompt.");
    }

    [Fact]
    public void Should_Return_All_Selected_Items()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new MultiSelectionPrompt<string>();
        prompt.AddChoices(["A", "B", "C", "D"]);
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(["A", "B"]);
    }

    [Fact]
    public void Should_Return_CancelResult_On_Cancel_FuncVersion()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Escape);

        // When
        var prompt = new MultiSelectionPrompt<string>();
        prompt.AddChoices(["A", "B", "C", "D"]);
        prompt.AddCancelResult(() => ["E"]);
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(["E"]);
    }

    [Fact]
    public void Should_Return_CancelResult_On_Cancel_ListVersion()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Escape);

        // When
        var prompt = new MultiSelectionPrompt<string>();
        prompt.AddChoices(["A", "B", "C", "D"]);
        prompt.AddCancelResult(["E", "F"]);
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(["E", "F"]);
    }

    [Fact]
    public void Should_Return_CancelResult_On_Cancel_ItemVersion()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Escape);

        // When
        var prompt = new MultiSelectionPrompt<string>();
        prompt.AddChoices(["A", "B", "C", "D"]);
        prompt.AddCancelResult("E");
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(["E"]);
    }

    [Fact]
    public void Should_Return_CancelResult_On_Cancel_EmptyVersion()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Escape);

        // When
        var prompt = new MultiSelectionPrompt<string>();
        prompt.AddChoices(["A", "B", "C", "D"]);
        prompt.AddCancelResult();
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe([]);
    }

    [Fact]
    public void Should_Initially_Select_The_First_Item_When_No_Default_Is_Specified()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new MultiSelectionPrompt<string>()
                .AddChoices("First", "Second", "Third");

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "> [ ] First                                 ",
            "  [ ] Second                                ",
            "  [ ] Third                                 ",
            "                                            ",
            "(Press <space> to select, <enter> to accept)> [X] First                                 ",
            "  [ ] Second                                ",
            "  [ ] Third                                 ",
            "                                            ",
            "(Press <space> to select, <enter> to accept)",
        ]);
    }

    [Fact]
    public void Should_Initially_Select_The_Default_Item_When_It_Exists_In_The_Choices()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new MultiSelectionPrompt<string>()
                .Title("Select one")
                .AddChoices("First", "Second", "Third")
                .DefaultValue("Second");

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one                                  ",
            "                                            ",
            "  [ ] First                                 ",
            "> [ ] Second                                ",
            "  [ ] Third                                 ",
            "                                            ",
            "(Press <space> to select, <enter> to accept)Select one                                  ",
            "                                            ",
            "  [ ] First                                 ",
            "> [X] Second                                ",
            "  [ ] Third                                 ",
            "                                            ",
            "(Press <space> to select, <enter> to accept)",]);
    }

    [Fact]
    public void Should_Initially_Select_The_First_Item_When_Default_Does_Not_Exist_In_The_Choices()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new MultiSelectionPrompt<string>()
                .Title("Select one")
                .AddChoices("First", "Second", "Third")
                .DefaultValue("Fourth");

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one                                  ",
            "                                            ",
            "> [ ] First                                 ",
            "  [ ] Second                                ",
            "  [ ] Third                                 ",
            "                                            ",
            "(Press <space> to select, <enter> to accept)Select one                                  ",
            "                                            ",
            "> [X] First                                 ",
            "  [ ] Second                                ",
            "  [ ] Third                                 ",
            "                                            ",
            "(Press <space> to select, <enter> to accept)",
        ]);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2097")]
    public void Should_Initially_Select_The_First_Item_When_No_Default_Is_Specified_For_Value_Type()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = new MultiSelectionPrompt<int>()
            .AddChoices(-1, 0, 1)
            .Show(console);

        // Then
        result.ShouldBe([-1]);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2097")]
    public void Should_Initially_Select_The_Default_Item_When_Default_Is_The_Default_Of_The_Value_Type()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = new MultiSelectionPrompt<int>()
            .AddChoices(-1, 0, 1)
            .DefaultValue(0)
            .Show(console);

        // Then
        result.ShouldBe([0]);
    }

    [Fact]
    public void Should_Initially_Select_The_Default_Item_When_Scrolling_Is_Required_And_Item_Is_Not_Last()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new MultiSelectionPrompt<string>()
                .Title("Select one")
                .AddChoices("First", "Second", "Third", "Fourth", "Fifth", "Sixth")
                .DefaultValue("Third")
                .PageSize(3);

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one                                  ",
            "                                            ",
            "  [ ] Second                                ",
            "> [ ] Third                                 ",
            "  [ ] Fourth                                ",
            "                                            ",
            "(Move up and down to reveal more choices)   ",
            "(Press <space> to select, <enter> to accept)Select one                                  ", "                                            ", "  [ ] Second                                ", "> [X] Third                                 ", "  [ ] Fourth                                ", "                                            ", "(Move up and down to reveal more choices)   ",
            "(Press <space> to select, <enter> to accept)",
        ]);
    }

    [Fact]
    public void Should_Initially_Select_The_Default_Item_When_Scrolling_Is_Required_And_Item_Is_Last()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new MultiSelectionPrompt<string>()
                .Title("Select one")
                .AddChoices("First", "Second", "Third", "Fourth", "Fifth", "Sixth")
                .DefaultValue("Sixth")
                .PageSize(3);

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one                                  ",
            "                                            ",
            "  [ ] Fourth                                ",
            "  [ ] Fifth                                 ",
            "> [ ] Sixth                                 ",
            "                                            ",
            "(Move up and down to reveal more choices)   ",
            "(Press <space> to select, <enter> to accept)Select one                                  ",
            "                                            ",
            "  [ ] Fourth                                ",
            "  [ ] Fifth                                 ",
            "> [X] Sixth                                 ",
            "                                            ",
            "(Move up and down to reveal more choices)   ",
            "(Press <space> to select, <enter> to accept)",
        ]);
    }

    [Fact]
    public void Should_Initially_Select_The_Default_Value_When_Skipping_Unselectable_Items_And_Default_Value_Is_Leaf()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new MultiSelectionPrompt<string>()
                .Title("Select one")
                .AddChoiceGroup("Group one", "First", "Second")
                .AddChoiceGroup("Group two", "Third", "Fourth")
                .Mode(SelectionMode.Leaf)
                .DefaultValue("Third");

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one                                  ",
            "                                            ",
            "  [ ] Group one                             ",
            "    [ ] First                               ",
            "    [ ] Second                              ",
            "  [ ] Group two                             ",
            "  > [ ] Third                               ",
            "    [ ] Fourth                              ",
            "                                            ",
            "(Press <space> to select, <enter> to accept)Select one                                  ",
            "                                            ",
            "  [ ] Group one                             ",
            "    [ ] First                               ",
            "    [ ] Second                              ",
            "  [ ] Group two                             ",
            "  > [X] Third                               ",
            "    [ ] Fourth                              ",
            "                                            ",
            "(Press <space> to select, <enter> to accept)",
        ]);
    }

    [Fact]
    public void Should_Initially_Select_The_First_Leaf_When_Skipping_Unselectable_Items_And_Default_Value_Is_Not_Leaf()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new MultiSelectionPrompt<string>()
                .Title("Select one")
                .AddChoiceGroup("Group one", "First", "Second")
                .AddChoiceGroup("Group two", "Third", "Fourth")
                .Mode(SelectionMode.Leaf)
                .DefaultValue("Group two");

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one                                  ",
            "                                            ",
            "  [ ] Group one                             ",
            "    [ ] First                               ",
            "    [ ] Second                              ",
            "> [ ] Group two                             ",
            "    [ ] Third                               ",
            "    [ ] Fourth                              ",
            "                                            ",
            "(Press <space> to select, <enter> to accept)Select one                                  ",
            "                                            ",
            "  [ ] Group one                             ",
            "    [ ] First                               ",
            "    [ ] Second                              ",
            "> [X] Group two                             ",
            "    [X] Third                               ",
            "    [X] Fourth                              ",
            "                                            ",
            "(Press <space> to select, <enter> to accept)",
        ]);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Ignore_Space_On_Disabled_Item()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        var prompt = new MultiSelectionPrompt<string>().Title("Select");
        prompt.AddChoice("First").Disable();
        prompt.AddChoice("Second");

        // When
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(["Second"]);
        console.Output.ShouldContain("[ ] First");
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Skip_Disabled_Children_When_Selecting_Group()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        var prompt = new MultiSelectionPrompt<string>().Title("Select");
        var group = prompt.AddChoice("Group");
        group.AddChild("First");
        group.AddChild("Second").Disable();
        group.AddChild("Third");

        // When
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(["First", "Third"]);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Render_Disabled_Item_With_Disabled_Style()
    {
        // Given
        var console = new TestConsole().EmitAnsiSequences();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        var prompt = new MultiSelectionPrompt<string>().Title("Select");
        prompt.DisabledStyle = new Style(foreground: Color.Red);
        prompt.AddChoice("First").Disable();
        prompt.AddChoice("Second");

        // When
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(["Second"]);
        console.Output.ShouldContain("\u001b[38;5;9m");
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Ignore_Space_On_Group_With_All_Children_Disabled()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        var prompt = new MultiSelectionPrompt<string>().Title("Select").Required();
        var group = prompt.AddChoice("Group");
        group.AddChild("First").Disable();
        group.AddChild("Second").Disable();
        prompt.AddChoice("Third");

        // When
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(["Third"]);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Clear_Selected_Children_When_Group_Is_Disabled()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        var prompt = new MultiSelectionPrompt<string>().Title("Select").NotRequired();
        var group = prompt.AddChoice("Group");
        group.AddChild("First");
        group.AddChild("Second");
        prompt.AddChoice("Third");
        prompt.Select("First");
        group.Disable();

        // When
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBeEmpty();
        console.Output.ShouldContain("[ ] First");
        console.Output.ShouldNotContain("[X] First");
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Throw_When_All_Choices_Are_Disabled()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;

        var prompt = new MultiSelectionPrompt<string>().Title("Select");
        prompt.AddChoice("First").Disable();
        prompt.AddChoice("Second").Disable();

        // When
        var exception = Should.Throw<InvalidOperationException>(() => prompt.Show(console));

        // Then
        exception.Message.ShouldContain("all choices are disabled");
    }

    [Theory]
    [InlineData(0, "Select one")]
    [InlineData(12, "\nSelect one")]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/1793")]
    public void Should_Start_On_Its_Own_Line(int cursorLeft, string expected)
    {
        // Given
        var console = new TestConsole().Interactive();
        console.Profile.Out = new CursorPositionOutput(console.Profile.Out.Writer, cursorLeft);
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        var prompt = new MultiSelectionPrompt<string>()
            .Title("Select one")
            .AddChoices("First", "Second");

        // When
        prompt.Show(console);

        // Then
        console.Output.ShouldStartWith(expected);
    }
}

file sealed class CustomItem
{
    public int X { get; set; }
    public int Y { get; set; }

    public class Comparer : IEqualityComparer<CustomItem>
    {
        public bool Equals(CustomItem? x, CustomItem? y)
        {
            if (x == null && y == null)
            {
                return true;
            }

            if (x == null || y == null)
            {
                return false;
            }

            return x.X == y.X && x.Y == y.Y;
        }

        public int GetHashCode(CustomItem obj)
        {
            throw new NotSupportedException();
        }
    }
}