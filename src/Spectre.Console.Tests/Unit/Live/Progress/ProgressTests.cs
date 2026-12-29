namespace Spectre.Console.Tests.Unit;

[ExpectationPath("Live/Progress")]
public sealed class ProgressTests
{
    [Fact]
    public void Should_Stop_Refresh_Thread_When_Disposed_Before_It_Starts()
    {
        for (var i = 0; i < 100; i++)
        {
            var console = new TestConsole();
            var renderer = new DefaultProgressRenderer(
                console,
                new List<ProgressColumn>(),
                TimeSpan.FromSeconds(10),
                false,
                false,
                (renderable, _) => renderable);
            var context = new ProgressContext(console, renderer, TimeProvider.System);
            var refresh = new ProgressRefreshThread(context, TimeSpan.FromSeconds(10));

            refresh.Dispose();

            Assert.False(refresh.IsAlive);
        }
    }

    [Fact]
    public void Should_Render_Task_Correctly()
    {
        // Given
        var console = new TestConsole()
            .Width(10)
            .Interactive()
            .EmitAnsiSequences();

        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(true);

        // When
        progress.Start(ctx => ctx.AddTask("foo"));

        // Then
        console.Output
            .NormalizeLineEndings()
            .ShouldBe(
                "\e[?25l" + // Hide cursor
                "          \n" + // Top padding
                "\e[38;5;8m━━━━━━━━━━\e[0m\n" + // Task
                "          " + // Bottom padding
                "\e[2K\e[1A\e[2K\e[1A\e[2K\e[?25h"); // Clear + show cursor
    }

    [Fact]
    public void Should_Render_Indeterminate_Task_Without_Percentage_In_Fallback_Mode()
    {
        // Given
        var console = new TestConsole();
        var time = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var progress = new Progress(console, time).AutoRefresh(false);

        // When
        progress.Start(ctx =>
        {
            var task = ctx.AddTask("foo");
            task.IsIndeterminate = true;
            task.Increment(50);

            ctx.Refresh();
            time.Advance(TimeSpan.FromSeconds(31));
            ctx.Refresh();
        });

        // Then
        console.Output.ShouldContain("foo: in progress");
        console.Output.ShouldNotContain("50%");
        console.Output.SplitLines().Count(line => line.Contains("foo: in progress")).ShouldBe(2);
    }

    [Fact]
    public void Should_Render_Percentage_When_Indeterminate_Task_Becomes_Determinate()
    {
        // Given
        var console = new TestConsole();
        var progress = new Progress(console).AutoRefresh(false);

        // When
        progress.Start(ctx =>
        {
            var task = ctx.AddTask("foo");
            task.IsIndeterminate = true;
            task.Increment(50);
            ctx.Refresh();

            task.IsIndeterminate = false;
            ctx.Refresh();
        });

        // Then
        console.Output.ShouldContain("foo: in progress");
        console.Output.ShouldContain("foo: 50%");
    }

    [Fact]
    public void Should_Not_Auto_Clear_If_Specified()
    {
        // Given
        var console = new TestConsole()
            .Width(10)
            .Interactive()
            .EmitAnsiSequences();

        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        progress.Start(ctx => ctx.AddTask("foo"));

        // Then
        console.Output
            .NormalizeLineEndings()
            .ShouldBe(
                "\e[?25l" + // Hide cursor
                "          \n" + // Top padding
                "\e[38;5;8m━━━━━━━━━━\e[0m\n" + // Task
                "          \n" + // Bottom padding
                "\e[?25h"); // show cursor
    }

    [Fact]
    [Expectation("Render_ReduceWidth")]
    public Task Should_Reduce_Width_If_Needed()
    {
        // Given
        var console = new TestConsole()
            .Width(20)
            .Interactive();

        var progress = new Progress(console)
            .Columns(new TaskDescriptionColumn(), new ProgressBarColumn(), new PercentageColumn(), new RemainingTimeColumn(), new SpinnerColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        progress.Start(ctx =>
        {
            ctx.AddTask("foo");
            ctx.AddTask("bar");
            ctx.AddTask("baz");
        });

        // Then
        return Verifier.Verify(console.Output);
    }

    [Fact]
    public void Setting_Max_Value_Should_Set_The_MaxValue_And_Cap_Value()
    {
        // Given
        var console = new TestConsole()
            .Interactive();

        var task = default(ProgressTask);
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo");
            task.Increment(100);
            task.MaxValue = 20;
        });

        // Then
        task.ShouldNotBeNull();
        task.MaxValue.ShouldBe(20);
        task.Value.ShouldBe(20);
    }

    [Fact]
    public void Setting_Max_Value_To_Zero_Should_Make_Percentage_OneHundred()
    {
        // Given
        var console = new TestConsole()
            .Interactive();

        var task = default(ProgressTask);
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo");
            task.MaxValue = 0;
        });

        // Then
        task.ShouldNotBeNull();
        task.Value.ShouldBe(0);
        task.Percentage.ShouldBe(100);
    }

    [Fact]
    public void Adding_Task_With_Negative_Max_Value_Should_Throw()
    {
        // Given
        var console = new TestConsole()
            .Interactive();

        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        var exception = Record.Exception(() =>
        {
            progress.Start(ctx =>
            {
                ctx.AddTask("foo", maxValue: -1);
            });
        });

        // Then
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Setting_Max_Value_To_Negative_Value_Should_Throw()
    {
        // Given
        var console = new TestConsole()
            .Interactive();

        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        var exception = Record.Exception(() =>
        {
            progress.Start(ctx =>
            {
                var task = ctx.AddTask("foo");
                task.MaxValue = -1;
            });
        });

        // Then
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Setting_Value_Should_Override_Incremented_Value()
    {
        // Given
        var console = new TestConsole()
            .Interactive();

        var task = default(ProgressTask);
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo");
            task.Increment(50);
            task.Value = 20;
        });

        // Then
        task.ShouldNotBeNull();
        task.MaxValue.ShouldBe(100);
        task.Value.ShouldBe(20);
    }

    [Fact]
    public void Setting_Value_To_MaxValue_Should_Finish_Task()
    {
        // Given
        var console = new TestConsole()
            .Interactive();

        var task = default(ProgressTask);
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo");
            task.Value = task.MaxValue;
        });

        // Then
        task.ShouldNotBeNull();
        task.IsFinished.ShouldBe(true);
    }

    [Fact]
    public void Should_Increment_Manually_Set_Value()
    {
        // Given
        var console = new TestConsole()
            .Interactive();

        var task = default(ProgressTask);
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo");
            task.Value = 50;
            task.Increment(10);
        });

        // Then
        task.ShouldNotBeNull();
        task.Value.ShouldBe(60);
    }

    [Fact]
    public void Should_Hide_Completed_Tasks()
    {
        // Given
        var console = new TestConsole()
            .Width(10)
            .Interactive()
            .EmitAnsiSequences();

        var taskFinished = default(ProgressTask);
        var taskInProgress1 = default(ProgressTask);
        var taskInProgress2 = default(ProgressTask);

        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false)
            .HideCompleted(true);

        // When
        progress.Start(ctx =>
        {
            taskInProgress1 = ctx.AddTask("foo");
            taskFinished = ctx.AddTask("bar");
            taskInProgress2 = ctx.AddTask("baz");
            taskInProgress2.Increment(20);
            taskFinished.Value = taskFinished.MaxValue;
        });

        // Then
        console.Output
            .NormalizeLineEndings()
            .ShouldBe(
                "\e[?25l" + // Hide cursor
                "          \n" + // top padding
                "\e[38;5;8m━━━━━━━━━━\e[0m\n" + // taskInProgress1
                "\e[38;5;11m━━\e[0m\e[38;5;8m━━━━━━━━\e[0m\n" + // taskInProgress2
                "          \n" + // bottom padding
                "\e[?25h"); // show cursor
    }

    [Fact]
    public void Should_Report_Max_Remaining_Time_For_Extremely_Small_Progress()
    {
        // Given
        var console = new TestConsole().Interactive();
        var task = default(ProgressTask);
        var time = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var progress = new Progress(console, time)
            .Columns(new RemainingTimeColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo");
            task.Increment(double.Epsilon);

            // Make sure that at least one millisecond has elapsed between the increments else the RemainingTime is null
            // when the last timestamp is equal to the first timestamp of the samples.
            time.Advance(TimeSpan.FromMilliseconds(1));

            task.Increment(double.Epsilon);
        });

        // Then
        task.ShouldNotBeNull();
        task.RemainingTime.ShouldBe(TimeSpan.MaxValue);
    }

    [Fact]
    public void Should_Render_Tasks_Added_Before_And_After_Correctly()
    {
        // Given
        var console = new TestConsole()
            .Width(10)
            .Interactive()
            .EmitAnsiSequences();

        var progress = new Progress(console)
            .Columns(new TaskDescriptionColumn())
            .AutoRefresh(false)
            .AutoClear(true);

        // When
        progress.Start(ctx =>
        {
            var foo1 = ctx.AddTask("foo1");
            var foo2 = ctx.AddTask("foo2");
            var foo3 = ctx.AddTask("foo3");

            var afterFoo1 = ctx.AddTaskAfter("afterFoo1", foo1);
            var beforeFoo3 = ctx.AddTaskBefore("beforeFoo3", foo3);
        });

        // Then
        console.Output.SplitLines().Select(x => x.Trim()).ToArray()
            .ShouldBeEquivalentTo(new[]
            {
                "\e[?25l", "foo1", "afterFoo1", "foo2", "beforeFoo3", "foo3",
                "\e[2K\e[1A\e[2K\e[1A\e[2K\e[1A\e[2K\e[1A\e[2K\e[1A\e[2K\e[1A\e[2K\e[?25h",
            });
    }

    [Fact]
    public void Should_Render_Tasks_At_Specified_Indexes_Correctly()
    {
        // Given
        var console = new TestConsole()
            .Width(10)
            .Interactive()
            .EmitAnsiSequences();

        var progress = new Progress(console)
            .Columns(new TaskDescriptionColumn())
            .AutoRefresh(false)
            .AutoClear(true);

        // When
        progress.Start(ctx =>
        {
            var foo1 = ctx.AddTask("foo1");
            var foo2 = ctx.AddTask("foo2");
            var foo3 = ctx.AddTask("foo3");

            var afterFoo1 = ctx.AddTaskAt("afterFoo1", 1);
            var beforeFoo3 = ctx.AddTaskAt("beforeFoo3", 3);
        });

        // Then
        console.Output.SplitLines().Select(x => x.Trim()).ToArray()
            .ShouldBeEquivalentTo(new[]
            {
                "\e[?25l", "foo1", "afterFoo1", "foo2", "beforeFoo3", "foo3",
                "[2K[1A[2K[1A[2K[1A[2K[1A[2K[1A[2K[1A[2K[?25h",
            });
    }

    [Fact]
    public void Should_Store_And_Retrieve_Task_Tag()
    {
        // Given
        var console = new TestConsole().Interactive();
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var task = default(ProgressTask);

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo");
            task.Tag = "my custom tag";
        });

        // Then
        task.ShouldNotBeNull();
        task.Tag.ShouldBe("my custom tag");
    }

    [Fact]
    public void Should_Expose_Task_Tag_In_RenderHook()
    {
        // Given
        var console = new TestConsole().Interactive();
        var tag = new object();
        object? capturedTag = null;

        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false)
            .UseRenderHook((renderable, tasks) =>
            {
                capturedTag = tasks.Single().Tag;
                return renderable;
            });

        // When
        progress.Start(ctx =>
        {
            var task = ctx.AddTask("foo");
            task.Tag = tag;
        });

        // Then
        capturedTag.ShouldBeSameAs(tag);
    }

    [Fact]
    public void Should_Remove_Task_From_Context()
    {
        // Given
        var console = new TestConsole().Interactive();
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When, Then
        progress.Start(ctx =>
        {
            var task = ctx.AddTask("foo");
            var removed = ctx.RemoveTask(task);
            removed.ShouldBeTrue();

            var removedAgain = ctx.RemoveTask(task);
            removedAgain.ShouldBeFalse();
        });
    }

    [Fact]
    public void Should_Not_Render_Removed_Task_From_Context()
    {
        // Given
        var console = new TestConsole()
            .Width(20)
            .Interactive()
            .EmitAnsiSequences();

        var progress = new Progress(console)
            .Columns(new TaskDescriptionColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        progress.Start(ctx =>
        {
            var removedTask = ctx.AddTask("removed");
            ctx.AddTask("kept");
            ctx.RemoveTask(removedTask).ShouldBeTrue();
        });

        // Then
        console.Output.ShouldContain("kept");
        console.Output.ShouldNotContain("removed");
    }

    [Fact]
    public void Should_Override_HideCompleted_On_Per_Task_Basis()
    {
        // Given
        var console = new TestConsole()
            .Width(10)
            .Interactive()
            .EmitAnsiSequences();

        var progress = new Progress(console)
            .Columns(new TaskDescriptionColumn())
            .AutoRefresh(false)
            .AutoClear(false)
            .HideCompleted(true);

        // When
        progress.Start(ctx =>
        {
            var task1 = ctx.AddTask("foo");
            task1.HideWhenCompleted = false;
            task1.Value = task1.MaxValue;

            var task2 = ctx.AddTask("bar");
            task2.Value = task2.MaxValue;
        });

        // Then
        console.Output.ShouldContain("foo");
        console.Output.ShouldNotContain("bar");
    }

    [Fact]
    public void Should_Override_HideCompleted_False_On_Per_Task_Basis()
    {
        // Given
        var console = new TestConsole()
            .Width(10)
            .Interactive()
            .EmitAnsiSequences();

        var progress = new Progress(console)
            .Columns(new TaskDescriptionColumn())
            .AutoRefresh(false)
            .AutoClear(false)
            .HideCompleted(false);

        // When
        progress.Start(ctx =>
        {
            var task1 = ctx.AddTask("foo");
            task1.HideWhenCompleted = true;
            task1.Value = task1.MaxValue;

            var task2 = ctx.AddTask("bar");
            task2.Value = task2.MaxValue;
        });

        // Then
        console.Output.ShouldNotContain("foo");
        console.Output.ShouldContain("bar");
    }

    [Fact]
    public void Should_Respect_MaxSamplesKept()
    {
        // Given
        var console = new TestConsole().Interactive();
        var time = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var progress = new Progress(console, time)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var task = default(ProgressTask);

        double? speed = 0;

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo", maxValue: 5000);
            task.MaxSamplesKept = 3;
            task.Increment(400);
            task.Increment(10);
            task.Increment(10);
            time.Advance(TimeSpan.FromMilliseconds(100));
            task.Increment(10);

            speed = task.Speed;
        });

        // Then
        task.ShouldNotBeNull();
        speed.ShouldNotBeNull();
        speed.Value.ShouldBe(300); // 30 over 100ms = 300 over 1 sec
    }

    [Fact]
    public void RemainingTimeColumn_Should_Return_Blank_For_Indeterminate_Task()
    {
        // Given
        var console = new TestConsole().Interactive().Width(10);
        var time = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var progress = new Progress(console, time)
            .Columns(new RemainingTimeColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        progress.Start(ctx =>
        {
            var task = ctx.AddTask("foo", autoStart: false);
            task.IsIndeterminate = true;
            task.StartTask();

            // Need to progress to make sure it tries to calculate remaining time
            task.Increment(10);
            time.Advance(TimeSpan.FromSeconds(10));
        });

        // Then
        console.Output.ShouldContain("**:**:**");
    }

    [Fact]
    public void Should_Drop_Samples_Older_Than_MaxSamplingAge()
    {
        // Given
        var console = new TestConsole().Interactive();
        var time = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var progress = new Progress(console, time)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var task = default(ProgressTask);

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo");
            task.MaxSamplingAge = TimeSpan.FromMilliseconds(10);
            task.Increment(10);
            time.Advance(TimeSpan.FromMilliseconds(50));
            task.Increment(10);
        });

        // Then
        task.ShouldNotBeNull();
        task.Speed.ShouldBeNull();
    }

    [Fact]
    public void Should_Calculate_Speed_When_Task_Stopped()
    {
        // Given
        var console = new TestConsole().Interactive();
        var time = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var progress = new Progress(console, time)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var task = default(ProgressTask);
        var speedBeforeStop = default(double?);

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo");
            task.Increment(10);
            time.Advance(TimeSpan.FromMilliseconds(100));
            task.Increment(10);
            task.Increment(10);
            time.Advance(TimeSpan.FromMilliseconds(100));
            task.Increment(10);

            speedBeforeStop = task.Speed;
            task.StopTask();
        });

        // Then
        task.ShouldNotBeNull();
        speedBeforeStop.ShouldNotBeNull();
        speedBeforeStop.Value.ShouldBe(200); // at 40/200ms  that is 200/s or so
    }

    [Fact]
    public void Should_Include_StartTime_In_Speed_Calculation()
    {
        // Given
        var console = new TestConsole().Interactive();
        var time = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var progress = new Progress(console, time)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var task = default(ProgressTask);

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo", autoStart: false);
            task.StartTask();
            time.Advance(TimeSpan.FromMilliseconds(50));
            task.Increment(10);
        });

        // Then
        task?.Speed
            .ShouldNotBeNull()
            .ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Should_Exclude_Vertical_Padding()
    {
        // Given
        var console = new TestConsole()
            .Width(10)
            .Interactive()
            .EmitAnsiSequences();

        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false)
            .ExcludeVerticalPadding();

        // When
        progress.Start(ctx => ctx.AddTask("foo"));

        // Then
        console.Output
            .NormalizeLineEndings()
            .ShouldBe(
                "\e[?25l" + // Hide cursor
                "\e[38;5;8m━━━━━━━━━━\e[0m\n" + // Task
                "\e[?25h"); // show cursor
    }

    [Fact]
    public void Should_Include_Vertical_Padding()
    {
        // Given
        var console = new TestConsole()
            .Width(10)
            .Interactive()
            .EmitAnsiSequences();

        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false)
            .IncludeVerticalPadding();

        // When
        progress.Start(ctx => ctx.AddTask("foo"));

        // Then
        console.Output
            .NormalizeLineEndings()
            .ShouldBe(
                "\e[?25l" + // Hide cursor
                "          \n" + // Top padding
                "\e[38;5;8m━━━━━━━━━━\e[0m\n" + // Task
                "          \n" + // Bottom padding
                "\e[?25h"); // show cursor
    }

    [Fact]
    public void IsFinished_Should_Be_True_When_No_Tasks_Exist()
    {
        // Given
        var console = new TestConsole().Interactive();
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var result = false;

        // When
        progress.Start(ctx =>
        {
            result = ctx.IsFinished;
        });

        // Then
        result.ShouldBeTrue();
    }

    [Fact]
    public void IsFinished_Should_Be_False_When_Task_Has_Not_Started()
    {
        // Given
        var console = new TestConsole().Interactive();
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var result = false;

        // When
        progress.Start(ctx =>
        {
            ctx.AddTask("foo", autoStart: false);
            result = ctx.IsFinished;
        });

        // Then
        result.ShouldBeFalse();
    }

    [Fact]
    public void IsFinished_Should_Be_True_When_Task_Has_Started_And_Finished()
    {
        // Given
        var console = new TestConsole().Interactive();
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var result = false;

        // When
        progress.Start(ctx =>
        {
            var task = ctx.AddTask("foo");
            task.Value = task.MaxValue;
            result = ctx.IsFinished;
        });

        // Then
        result.ShouldBeTrue();
    }

    [Fact]
    public void IsFinished_Should_Be_False_When_One_Of_Multiple_Tasks_Has_Not_Started()
    {
        // Given
        var console = new TestConsole().Interactive();
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var result = false;

        // When
        progress.Start(ctx =>
        {
            var started = ctx.AddTask("foo");
            started.Value = started.MaxValue;

            ctx.AddTask("bar", autoStart: false);

            result = ctx.IsFinished;
        });

        // Then
        result.ShouldBeFalse();
    }

    [Fact]
    public void IsFinished_Should_Be_True_When_Only_Unstarted_Indeterminate_Tasks_Exist()
    {
        // Given
        var console = new TestConsole().Interactive();
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var result = false;

        // When
        progress.Start(ctx =>
        {
            ctx.AddTask("foo", autoStart: false).IsIndeterminate();
            result = ctx.IsFinished;
        });

        // Then
        result.ShouldBeTrue();
    }

    [Fact]
    public void IsFinished_Should_Be_False_When_Unstarted_Indeterminate_And_Unstarted_Determinate_Tasks_Exist()
    {
        // Given
        var console = new TestConsole().Interactive();
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var result = false;

        // When
        progress.Start(ctx =>
        {
            ctx.AddTask("foo", autoStart: false).IsIndeterminate();
            ctx.AddTask("bar", autoStart: false);
            result = ctx.IsFinished;
        });

        // Then
        result.ShouldBeFalse();
    }

    [Fact]
    public void Indeterminate_Task_Should_Not_Be_Finished_When_Value_Reaches_MaxValue()
    {
        // Given
        var console = new TestConsole().Interactive();
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var task = default(ProgressTask);

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo");
            task.IsIndeterminate = true;
            task.Value = task.MaxValue;
        });

        // Then
        task.ShouldNotBeNull();
        task.IsFinished.ShouldBeFalse();
        task.Percentage.ShouldBe(0);

        // Also verify zero MaxValue stays unfinished
        task.MaxValue = 0;
        task.IsFinished.ShouldBeFalse();
        task.Percentage.ShouldBe(0);
    }

    [Fact]
    public void Indeterminate_Task_Should_Finish_When_Stopped()
    {
        // Given
        var console = new TestConsole().Interactive();
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var task = default(ProgressTask);

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo");
            task.IsIndeterminate = true;
            task.StopTask();
        });

        // Then
        task.ShouldNotBeNull();
        task.IsFinished.ShouldBeTrue();
        task.Percentage.ShouldBe(100);
    }

    [Fact]
    public void Indeterminate_Task_Should_Finish_When_Switched_To_Determinate_At_MaxValue()
    {
        // Given
        var console = new TestConsole().Interactive();
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var task = default(ProgressTask);
        var finishedWhileIndeterminate = true;

        // When
        progress.Start(ctx =>
        {
            task = ctx.AddTask("foo");
            task.IsIndeterminate = true;
            task.Value = task.MaxValue;
            finishedWhileIndeterminate = task.IsFinished;

            task.IsIndeterminate = false;
        });

        // Then
        task.ShouldNotBeNull();
        finishedWhileIndeterminate.ShouldBeFalse();
        task.IsFinished.ShouldBeTrue();
        task.Percentage.ShouldBe(100);
    }

    [Fact]
    public void Indeterminate_Task_Should_Not_Be_Hidden_By_HideCompleted_When_Value_Reaches_MaxValue()
    {
        // Given
        var console = new TestConsole()
            .Width(20)
            .Interactive()
            .EmitAnsiSequences();

        var progress = new Progress(console)
            .Columns(new TaskDescriptionColumn())
            .AutoRefresh(false)
            .AutoClear(false)
            .HideCompleted(true);

        // When
        progress.Start(ctx =>
        {
            var task = ctx.AddTask("foo");
            task.IsIndeterminate = true;
            task.Value = task.MaxValue;
        });

        // Then
        console.Output.ShouldContain("foo");
    }

    [Fact]
    public void Indeterminate_Task_Should_Be_Hidden_By_HideCompleted_When_Stopped()
    {
        // Given
        var console = new TestConsole()
            .Width(20)
            .Interactive()
            .EmitAnsiSequences();

        var progress = new Progress(console)
            .Columns(new TaskDescriptionColumn())
            .AutoRefresh(false)
            .AutoClear(false)
            .HideCompleted(true);

        // When
        progress.Start(ctx =>
        {
            var task = ctx.AddTask("foo");
            task.IsIndeterminate = true;
            task.StopTask();
        });

        // Then
        console.Output.ShouldNotContain("foo");
    }

    [Fact]
    public void Indeterminate_PercentageColumn_Should_Show_Zero_When_Value_Reaches_MaxValue_And_Hundred_When_Stopped()
    {
        // Given
        var runningConsole = new TestConsole().Width(20).Interactive();
        var runningProgress = new Progress(runningConsole)
            .Columns(new PercentageColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var stoppedConsole = new TestConsole().Width(20).Interactive();
        var stoppedProgress = new Progress(stoppedConsole)
            .Columns(new PercentageColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        // When
        runningProgress.Start(ctx =>
        {
            var task = ctx.AddTask("foo");
            task.IsIndeterminate = true;
            task.Value = task.MaxValue;
        });

        stoppedProgress.Start(ctx =>
        {
            var task = ctx.AddTask("foo");
            task.IsIndeterminate = true;
            task.StopTask();
        });

        // Then
        runningConsole.Output.ShouldContain("0%");
        runningConsole.Output.ShouldNotContain("100%");
        stoppedConsole.Output.ShouldContain("100%");
    }

    [Fact]
    public void Indeterminate_Task_Should_Remain_In_Progress_In_Fallback_Mode_When_Value_Reaches_MaxValue()
    {
        // Given
        var console = new TestConsole();
        var progress = new Progress(console).AutoRefresh(false);

        // When
        progress.Start(ctx =>
        {
            var task = ctx.AddTask("foo");
            task.IsIndeterminate = true;
            task.Value = task.MaxValue;
            ctx.Refresh();
        });

        // Then
        console.Output.ShouldContain("foo: in progress");
        console.Output.ShouldNotContain("100%");
    }

    [Fact]
    public void IsFinished_Should_Be_False_When_Started_Indeterminate_Task_Reaches_MaxValue()
    {
        // Given
        var console = new TestConsole().Interactive();
        var progress = new Progress(console)
            .Columns(new ProgressBarColumn())
            .AutoRefresh(false)
            .AutoClear(false);

        var finishedAtMaxValue = true;
        var finishedAfterStop = false;

        // When
        progress.Start(ctx =>
        {
            var task = ctx.AddTask("foo");
            task.IsIndeterminate = true;
            task.Value = task.MaxValue;
            finishedAtMaxValue = ctx.IsFinished;

            task.StopTask();
            finishedAfterStop = ctx.IsFinished;
        });

        // Then
        finishedAtMaxValue.ShouldBeFalse();
        finishedAfterStop.ShouldBeTrue();
    }
}