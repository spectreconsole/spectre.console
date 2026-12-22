using System.Threading;

namespace Spectre.Console.Tests.Unit;

public sealed class SpinnerExtensionsTests
{
    private sealed class WideSpinner : Spinner
    {
        public override TimeSpan Interval => TimeSpan.FromSeconds(10);
        public override bool IsUnicode => true;

        // "＊＊" is 2 chars but 4 cells wide, "x" is 1 cell wide
        public override IReadOnlyList<string> Frames => new List<string> { "＊＊", "x" };
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/2261")]
    public async Task Should_Move_Cursor_By_Widest_Frame_Cell_Width()
    {
        // Given
        var console = new TestConsole()
            .Interactive()
            .EmitAnsiSequences();

        // When
        await Task.Delay(50).Spinner(new WideSpinner(), ansiConsole: console);

        // Then
        Regex.Matches(console.Output, @"\e\[(\d+)D")
            .Select(match => match.Groups[1].Value)
            .ShouldAllBe(columns => columns == "4");

        console.Output.ShouldEndWith("    \e[4D\e[?25h");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/1814")]
    public async Task Should_Complete_When_The_Spinner_Loop_Exits_Normally(bool returnsResult)
    {
        // Given
        // Completing the work task from Interval lets cancellation race with the
        // animation loop. A zero interval makes a normal loop exit likely, which
        // previously caused ContinueWith(..., OnlyOnCanceled) to throw.
        for (var iteration = 0; iteration < 250; iteration++)
        {
            var console = new TestConsole();
            var completion = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            var spinner = new CompletingSpinner(completion);

            // When
            if (returnsResult)
            {
                var result = await completion.Task.Spinner(spinner, ansiConsole: console)
                    .WaitAsync(TimeSpan.FromSeconds(5));

                // Then
                result.ShouldBe(42);
            }
            else
            {
                await ((Task)completion.Task).Spinner(spinner, ansiConsole: console)
                    .WaitAsync(TimeSpan.FromSeconds(5));
            }
        }
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/1814")]
    public async Task Should_Preserve_The_Task_Exception()
    {
        // Given
        var exception = new InvalidOperationException("Task failed");
        var console = new TestConsole();

        // When
        var actual = await Should.ThrowAsync<InvalidOperationException>(
            () => Task.FromException(exception).Spinner(ansiConsole: console));

        // Then
        actual.ShouldBeSameAs(exception);
    }

    [Fact]
    [GitHubIssue("https://github.com/spectreconsole/spectre.console/issues/1814")]
    public async Task Should_Preserve_Task_Cancellation()
    {
        // Given
        var console = new TestConsole();
        var token = new CancellationToken(canceled: true);

        // When
        var exception = await Should.ThrowAsync<TaskCanceledException>(
            () => Task.FromCanceled(token).Spinner(ansiConsole: console));

        // Then
        exception.CancellationToken.ShouldBe(token);
    }

    private sealed class CompletingSpinner(TaskCompletionSource<int> completion) : Spinner
    {
        public override TimeSpan Interval
        {
            get
            {
                completion.TrySetResult(42);
                return TimeSpan.Zero;
            }
        }

        public override bool IsUnicode => false;

        public override IReadOnlyList<string> Frames => ["."];
    }
}
