using System.Threading;

namespace Spectre.Console.Tests.Unit;

public sealed class SelectionPromptTests
{
    private const string ESC = "\u001b";

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2168")]
    public async Task Should_Clear_Prompt_And_Show_Cursor_When_Cancelled()
    {
        // Given
        var console = new TestConsole().EmitAnsiSequences();
        console.Profile.Capabilities.Interactive = true;
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var prompt = new SelectionPrompt<string>().AddChoices("First", "Second");

        // When
        await Should.ThrowAsync<OperationCanceledException>(
            () => prompt.ShowAsync(console, cancellation.Token));

        // Then
        console.Output.ShouldContain($"{ESC}[?25l");
        console.Output.ShouldEndWith($"{ESC}[2K{ESC}[?25h");
    }

    [Fact]
    public void Should_Not_Apply_Link_To_Text_After_Link_Close_Tag()
    {
        // Given
        var console = new TestConsole()
            .SupportsAnsi(true)
            .EmitAnsiSequences();

        // When - text after the [/] closing tag should NOT have the link
        console.Markup("Before [link=https://example.com]LINK[/] After");

        // Then
        var output = console.Output;

        // Link pattern: \e]8;id=xxx;url\e\\ text \e]8;;\e\\
        // "Before " should not be in a link
        // "LINK" should be in a link
        // " After" should not be in a link

        // The output should have exactly one link start and one link end
        var linkStartRegex = new System.Text.RegularExpressions.Regex(@"\x1b\]8;id=\d+;[^\x1b]+\x1b\\");
        var linkEndRegex = new System.Text.RegularExpressions.Regex(@"\x1b\]8;;\x1b\\");

        var linkStarts = linkStartRegex.Matches(output);
        var linkEnds = linkEndRegex.Matches(output);

        linkStarts.Count.ShouldBe(1, $"Expected 1 link start. Output:\n{output.Replace(ESC, "\\e")}");
        linkEnds.Count.ShouldBe(1, $"Expected 1 link end. Output:\n{output.Replace(ESC, "\\e")}");

        // Verify " After" appears AFTER the link end
        var linkEndIndex = linkEnds[0].Index;
        var afterIndex = output.IndexOf(" After");

        afterIndex.ShouldBeGreaterThan(linkEndIndex, $"' After' should appear after link end. Output:\n{output.Replace(ESC, "\\e")}");
    }

    [Fact]
    public void Should_Properly_Close_Links_In_Selection_Items()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Profile.Capabilities.Links = true;
        console.EmitAnsiSequences();
        // Navigate down to second item and then select it
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
            .Title("Select one")
            .AddChoices(
                "[link=https://example.com]Link 1[/]",
                "[link=https://example.org]Link 2[/]");
        prompt.Show(console);

        // Then
        // Each link should be properly closed with the OSC 8 terminator (ESC]8;;ESC\)
        // Count occurrences of link starts vs link ends
        var output = console.Output;
        var linkStartPattern = $"{ESC}]8;id=";
        var linkEndPattern = $"{ESC}]8;;{ESC}\\";

        var linkStarts = System.Text.RegularExpressions.Regex.Matches(output, System.Text.RegularExpressions.Regex.Escape(linkStartPattern)).Count;
        var linkEnds = System.Text.RegularExpressions.Regex.Matches(output, System.Text.RegularExpressions.Regex.Escape(linkEndPattern)).Count;

        // Every link start should have a corresponding link end
        linkStarts.ShouldBe(linkEnds, $"Link starts ({linkStarts}) should equal link ends ({linkEnds}). Output:\n{output.Replace(ESC, "\\e")}");
    }

    [Fact]
    public void Should_Close_Links_Before_Line_Clear_Operations()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Profile.Capabilities.Links = true;
        console.EmitAnsiSequences();
        // Navigate down to second item and then select it
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
            .Title("Select one")
            .AddChoices(
                "[link=https://example.com]Link 1[/]",
                "[link=https://example.org]Link 2[/]");
        prompt.Show(console);

        // Then
        // The output should never have a link start followed by erase-in-line (CSI K) without
        // first closing the link. This pattern causes the link to "bleed" into erased content.
        var output = console.Output;

        // Pattern: link start ... erase-in-line without intervening link end
        // Link start: ESC]8;id=...;url ESC\
        // Erase in line: ESC[K or ESC[0K or ESC[1K or ESC[2K
        // Link end: ESC]8;;ESC\
        var linkStartRegex = new System.Text.RegularExpressions.Regex($@"\x1b\]8;id=\d+;[^\x1b]+\x1b\\");
        var linkEndRegex = new System.Text.RegularExpressions.Regex($@"\x1b\]8;;\x1b\\");
        var eraseInLineRegex = new System.Text.RegularExpressions.Regex($@"\x1b\[\d?K");

        var allMatches = new List<(int Index, string Type, string Value)>();
        foreach (System.Text.RegularExpressions.Match m in linkStartRegex.Matches(output))
        {
            allMatches.Add((m.Index, "START", m.Value));
        }

        foreach (System.Text.RegularExpressions.Match m in linkEndRegex.Matches(output))
        {
            allMatches.Add((m.Index, "END", m.Value));
        }

        foreach (System.Text.RegularExpressions.Match m in eraseInLineRegex.Matches(output))
        {
            allMatches.Add((m.Index, "ERASE", m.Value));
        }

        allMatches.Sort((a, b) => a.Index.CompareTo(b.Index));

        // Check that no ERASE comes after START without END in between
        var linkOpen = false;
        foreach (var (index, type, value) in allMatches)
        {
            if (type == "START")
            {
                linkOpen = true;
            }
            else if (type == "END")
            {
                linkOpen = false;
            }
            else if (type == "ERASE" && linkOpen)
            {
                Assert.Fail($"Found erase-in-line operation while link was still open at index {index}. " +
                           $"This can cause links to 'bleed' into subsequent content.\n" +
                           $"Output (escaped): {output.Replace(ESC, "\\e")}");
            }
        }
    }

    [Fact]
    public void Should_Terminate_Links_At_End_Of_Line()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Profile.Capabilities.Links = true;
        console.EmitAnsiSequences();
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
            .Title("Select one")
            .AddChoices(
                "[link=https://example.com]Link 1[/]",
                "[link=https://example.org]Link 2[/]");
        prompt.Show(console);

        // Then
        // Verify that links don't cross line boundaries - each line's link should be
        // closed before the newline or before any cursor movement
        var output = console.Output;

        // Find all link sequences and line terminators
        var linkStartRegex = new System.Text.RegularExpressions.Regex($@"\x1b\]8;id=\d+;[^\x1b]+\x1b\\");
        var linkEndRegex = new System.Text.RegularExpressions.Regex($@"\x1b\]8;;\x1b\\");
        var newlineRegex = new System.Text.RegularExpressions.Regex($@"\r?\n");
        var cursorUpRegex = new System.Text.RegularExpressions.Regex($@"\x1b\[\d*A");

        var allMatches = new List<(int Index, string Type, string Value)>();
        foreach (System.Text.RegularExpressions.Match m in linkStartRegex.Matches(output))
        {
            allMatches.Add((m.Index, "START", m.Value));
        }

        foreach (System.Text.RegularExpressions.Match m in linkEndRegex.Matches(output))
        {
            allMatches.Add((m.Index, "END", m.Value));
        }

        foreach (System.Text.RegularExpressions.Match m in newlineRegex.Matches(output))
        {
            allMatches.Add((m.Index, "NEWLINE", m.Value));
        }

        foreach (System.Text.RegularExpressions.Match m in cursorUpRegex.Matches(output))
        {
            allMatches.Add((m.Index, "CURSOR_UP", m.Value));
        }

        allMatches.Sort((a, b) => a.Index.CompareTo(b.Index));

        // Check that no NEWLINE or CURSOR_UP comes after START without END in between
        var linkOpen = false;
        foreach (var (index, type, value) in allMatches)
        {
            if (type == "START")
            {
                linkOpen = true;
            }
            else if (type == "END")
            {
                linkOpen = false;
            }
            else if ((type == "NEWLINE" || type == "CURSOR_UP") && linkOpen)
            {
                Assert.Fail($"Found {type} while link was still open at index {index}. " +
                           $"Links should be closed before line/cursor changes.\n" +
                           $"Output (escaped): {output.Replace(ESC, "\\e")}");
            }
        }
    }

    [Fact]
    public void Should_Not_Throw_When_Selecting_An_Item_With_Escaped_Markup()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);
        var input = "[red]This text will never be red[/]".EscapeMarkup();

        // When
        var prompt = new SelectionPrompt<string>()
                .Title("Select one")
                .AddChoices(input);
        prompt.Show(console);

        // Then
        console.Output.ShouldContain(@"[red]This text will never be red[/]");
    }

    [Fact]
    public void Should_Select_The_First_Leaf_Item()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
                .Title("Select one")
                .Mode(SelectionMode.Leaf)
                .AddChoiceGroup("Group one", "A", "B")
                .AddChoiceGroup("Group two", "C", "D");
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe("A");
    }

    [Fact]
    public void Should_Select_The_Last_Leaf_Item_When_Wrapping_Around()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.UpArrow);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
            .Title("Select one")
            .Mode(SelectionMode.Leaf)
            .WrapAround()
            .AddChoiceGroup("Group one", "A", "B")
            .AddChoiceGroup("Group two", "C", "D");
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe("D");
    }

    [Fact]
    public void Should_Highlight_Search_Term()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.EmitAnsiSequences();
        console.Input.PushText("1");
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
            .Title("Select one")
            .EnableSearch()
            .AddChoices("Item 1");
        prompt.Show(console);

        // Then
        console.Output.ShouldContain($"{ESC}[38;5;12m> Item {ESC}[0m{ESC}[1;38;5;12;48;5;11m1{ESC}[0m");
    }

    [Fact]
    public void Should_Search_In_Remapped_Result()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.EmitAnsiSequences();
        console.Input.PushText("2");
        console.Input.PushKey(ConsoleKey.Enter);

        var choices = new List<CustomSelectionItem>
        {
            new(33, "Item 1"),
            new(34, "Item 2"),
        };

        var prompt = new SelectionPrompt<CustomSelectionItem>()
            .Title("Select one")
            .EnableSearch()
            .UseConverter(o => o.Name)
            .AddChoices(choices);

        // When
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe(choices[1]);
    }

    [Fact]
    public void Should_Throw_Meaningful_Exception_For_Empty_Prompt()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;

        var prompt = new SelectionPrompt<string>();

        // When
        Action action = () => prompt.Show(console);

        // Then
        var exception = action.ShouldThrow<InvalidOperationException>();
        exception.Message.ShouldBe("Cannot show an empty selection prompt. Please call the AddChoice() method to configure the prompt.");
    }

    [Fact]
    public void Should_Append_Space_To_Search_If_Search_Is_Enabled()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.EmitAnsiSequences();
        console.Input.PushText("Item");
        console.Input.PushKey(ConsoleKey.Spacebar);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
            .Title("Search for something with space")
            .EnableSearch()
            .AddChoices("Item1")
            .AddChoices("Item 2");
        string result = prompt.Show(console);

        // Then
        result.ShouldBe("Item 2");
        console.Output.ShouldContain($"{ESC}[38;5;12m> {ESC}[0m{ESC}[1;38;5;12;48;5;11mItem {ESC}[0m{ESC}[38;5;12m2{ESC}[0m ");
    }

    [Theory]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2296")]
    [InlineData('j', ConsoleKey.J)]
    [InlineData('k', ConsoleKey.K)]
    public void Should_Not_Move_Selection_When_Search_With_J_Or_K_Has_No_Match(char character, ConsoleKey key)
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.EmitAnsiSequences();
        console.Input.PushKey(new ConsoleKeyInfo('b', ConsoleKey.B, false, false, false));
        console.Input.PushKey(new ConsoleKeyInfo(character, key, false, false, false));
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
            .Title("Select one")
            .EnableSearch()
            .AddChoices("Apple", "Banana", "Cherry");
        var result = prompt.Show(console);

        // Then
        result.ShouldBe("Banana");
    }

    [Fact]
    public void Should_Return_CancelResult_On_Cancel_FuncVersion()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Escape);

        // When
        var prompt = new SelectionPrompt<string>()
                .Title("Select one")
                .Mode(SelectionMode.Leaf)
                .AddChoiceGroup("Group one", "A", "B")
                .AddChoiceGroup("Group two", "C", "D")
                .AddCancelResult(() => "E");
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe("E");
    }

    [Fact]
    public void Should_Return_CancelResult_On_Cancel_ValueVersion()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Escape);

        // When
        var prompt = new SelectionPrompt<string>()
                .Title("Select one")
                .Mode(SelectionMode.Leaf)
                .AddChoiceGroup("Group one", "A", "B")
                .AddChoiceGroup("Group two", "C", "D")
                .AddCancelResult("E");
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe("E");
    }

    [Fact]
    public void Should_Ignore_Escape_If_CancelResult_Not_Set()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Escape);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
                .Title("Select one")
                .Mode(SelectionMode.Leaf)
                .AddChoiceGroup("Group one", "A", "B")
                .AddChoiceGroup("Group two", "C", "D");
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe("A");
    }

    [Fact]
    public void Should_Not_Throw_When_Searching_With_Escaped_Brackets_In_Choices()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushText("M");
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
            .Title("Select a subscription")
            .UseConverter(s => s.EscapeMarkup())
            .EnableSearch()
            .AddChoices(
                "MSFT-Provisioning-01[Prod] (guid-1)",
                "Normal Subscription (guid-2)");
        var result = prompt.Show(console);

        // Then
        result.ShouldBe("MSFT-Provisioning-01[Prod] (guid-1)");
    }

    [Fact]
    public void Should_Search_And_Select_Item_With_Brackets()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushText("Dev");
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
            .Title("Select")
            .UseConverter(s => s.EscapeMarkup())
            .EnableSearch()
            .AddChoices(
                "[Prod] Production",
                "[Dev] Development",
                "Staging");
        var result = prompt.Show(console);

        // Then
        result.ShouldBe("[Dev] Development");
    }

    [Theory]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/1653")]
    [InlineData("[Dev] W", "[[Dev]] App", "[[Dev]] Web")]
    [InlineData("Save all", "Save", "[bold]Save[/] all")]
    [InlineData("red", "[red]Stop[/]", "Reduce")]
    public void Should_Search_Displayed_Text_Instead_Of_Markup(string search, string first, string expected)
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushText(search);
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
            .Title("Select one")
            .EnableSearch()
            .AddChoices(first, expected);
        var result = prompt.Show(console);

        // Then
        result.ShouldBe(expected);
    }

    [Fact]
    public void Should_Initially_Select_The_First_Item_When_No_Default_Is_Specified()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
                .Title("Select one")
                .AddChoices("First", "Second", "Third");

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one",
            "          ",
            "> First   ",
            "  Second  ",
            "  Third   ",
        ]);
    }

    [Fact]
    public void Should_Initially_Select_The_Default_Item_When_It_Exists_In_The_Choices()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
                .Title("Select one")
                .AddChoices("First", "Second", "Third")
                .DefaultValue("Second");

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one",
            "          ",
            "  First   ",
            "> Second  ",
            "  Third   ",
        ]);
    }

    [Fact]
    public void Should_Initially_Select_The_First_Item_When_Default_Does_Not_Exist_In_The_Choices()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
                .Title("Select one")
                .AddChoices("First", "Second", "Third")
                .DefaultValue("Fourth");

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one",
            "          ",
            "> First   ",
            "  Second  ",
            "  Third   ",
        ]);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2097")]
    public void Should_Initially_Select_The_First_Item_When_No_Default_Is_Specified_For_Value_Type()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = new SelectionPrompt<int>()
            .AddChoices(-1, 0, 1)
            .Show(console);

        // Then
        result.ShouldBe(-1);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2097")]
    public void Should_Initially_Select_The_First_Item_When_No_Default_Is_Specified_For_Enum()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = new SelectionPrompt<DayOfWeek>()
            .AddChoices(DayOfWeek.Monday, DayOfWeek.Sunday)
            .Show(console);

        // Then
        result.ShouldBe(DayOfWeek.Monday);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2097")]
    public void Should_Initially_Select_The_Default_Item_When_Default_Is_The_Default_Of_The_Value_Type()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var result = new SelectionPrompt<int>()
            .AddChoices(-1, 0, 1)
            .DefaultValue(0)
            .Show(console);

        // Then
        result.ShouldBe(0);
    }

    [Fact]
    public void Should_Initially_Select_The_Default_Item_When_Scrolling_Is_Required_And_Item_Is_Not_Last()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
                .Title("Select one")
                .AddChoices("First", "Second", "Third", "Fourth", "Fifth", "Sixth")
                .DefaultValue("Third")
                .PageSize(3);

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one                               ",
            "                                         ",
            "  Second                                 ",
            "> Third                                  ",
            "  Fourth                                 ",
            "                                         ",
            "(Move up and down to reveal more choices)",
        ]);
    }

    [Fact]
    public void Should_Initially_Select_The_Default_Item_When_Scrolling_Is_Required_And_Item_Is_Last()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
                .Title("Select one")
                .AddChoices("First", "Second", "Third", "Fourth", "Fifth", "Sixth")
                .DefaultValue("Sixth")
                .PageSize(3);

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one                               ",
            "                                         ",
            "  Fourth                                 ",
            "  Fifth                                  ",
            "> Sixth                                  ",
            "                                         ",
            "(Move up and down to reveal more choices)",
        ]);
    }

    [Fact]
    public void Should_Initially_Select_The_Default_Value_When_Skipping_Unselectable_Items_And_Default_Value_Is_Leaf()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
                .Title("Select one")
                .AddChoiceGroup("Group one", "First", "Second")
                .AddChoiceGroup("Group two", "Third", "Fourth")
                .Mode(SelectionMode.Leaf)
                .DefaultValue("Third");

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one  ",
            "            ",
            "  Group one ",
            "    First   ",
            "    Second  ",
            "  Group two ",
            "  > Third   ",
            "    Fourth  ",
        ]);
    }

    [Fact]
    public void Should_Initially_Select_The_First_Leaf_When_Skipping_Unselectable_Items_And_Default_Value_Is_Not_Leaf()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        // When
        var prompt = new SelectionPrompt<string>()
                .Title("Select one")
                .AddChoiceGroup("Group one", "First", "Second")
                .AddChoiceGroup("Group two", "Third", "Fourth")
                .Mode(SelectionMode.Leaf)
                .DefaultValue("Group two");

        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one  ",
            "            ",
            "  Group one ",
            "  > First   ",
            "    Second  ",
            "  Group two ",
            "    Third   ",
            "    Fourth  ",
        ]);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Skip_Disabled_Item_When_Navigating_Down()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Enter);

        var prompt = new SelectionPrompt<string>().Title("Select one");
        prompt.AddChoice("First");
        prompt.AddChoice("Second").Disable();
        prompt.AddChoice("Third");

        // When
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe("Third");
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Skip_Disabled_Item_When_Navigating_Up_With_WrapAround()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.UpArrow);
        console.Input.PushKey(ConsoleKey.Enter);

        var prompt = new SelectionPrompt<string>().Title("Select one").WrapAround();
        prompt.AddChoice("First");
        prompt.AddChoice("Second");
        prompt.AddChoice("Third").Disable();

        // When
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe("Second");
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Not_Search_Match_A_Disabled_Item()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushText("Del");
        console.Input.PushKey(ConsoleKey.Enter);

        var prompt = new SelectionPrompt<string>().Title("Select one").EnableSearch();
        prompt.AddChoice("Zeta");
        prompt.AddChoice("Delta").Disable();
        prompt.AddChoice("Della");

        // When
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe("Della");
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Fall_Back_To_First_Enabled_Item_When_Default_Value_Is_Disabled()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.Enter);

        var prompt = new SelectionPrompt<string>().Title("Select one").DefaultValue("Second");
        prompt.AddChoice("First");
        prompt.AddChoice("Second").Disable();
        prompt.AddChoice("Third");

        // When
        prompt.Show(console);

        // Then
        console.Lines.ShouldBe([
            "Select one",
            "          ",
            "> First   ",
            "  Second  ",
            "  Third   ",
        ]);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Throw_When_All_Choices_Are_Disabled()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;

        var prompt = new SelectionPrompt<string>().Title("Select one");
        prompt.AddChoice("First").Disable();
        prompt.AddChoice("Second").Disable();

        // When
        var exception = Should.Throw<InvalidOperationException>(() => prompt.Show(console));

        // Then
        exception.Message.ShouldContain("all choices are disabled");
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Skip_Disabled_Item_In_Independent_Mode()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Enter);

        var prompt = new SelectionPrompt<string>()
            .Title("Select one")
            .Mode(SelectionMode.Independent);
        prompt.AddChoice("First");
        prompt.AddChoice("Second").Disable();
        prompt.AddChoice("Group").AddChild("Child");

        // When
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe("Group");
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2180")]
    public void Should_Skip_Children_Of_Disabled_Group_In_Leaf_Mode()
    {
        // Given
        var console = new TestConsole();
        console.Profile.Capabilities.Interactive = true;
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Enter);

        var prompt = new SelectionPrompt<string>()
            .Title("Select one")
            .Mode(SelectionMode.Leaf);
        prompt.AddChoice("First");
        var group = prompt.AddChoice("Group");
        group.AddChild("Child one");
        group.AddChild("Child two");
        group.Disable();
        prompt.AddChoice("Last");

        // When
        var selection = prompt.Show(console);

        // Then
        selection.ShouldBe("Last");
    }
}

file sealed class CustomSelectionItem
{
    public int Value { get; }
    public string Name { get; }

    public CustomSelectionItem(int value, string name)
    {
        Value = value;
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }
}