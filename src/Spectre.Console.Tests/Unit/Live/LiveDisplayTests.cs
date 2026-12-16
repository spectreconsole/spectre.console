using System.Threading;

namespace Spectre.Console.Tests.Unit;

public sealed class LiveDisplayTests
{
    [Fact]
    public async Task Should_Not_Deadlock_When_Refreshing_Concurrently_With_Console_Write()
    {
        // Given
        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.Yes,
            Interactive = InteractionSupport.Yes,
            Out = new AnsiConsoleOutput(TextWriter.Null),
            Enrichment = new ProfileEnrichment { UseDefaultEnrichers = false },
        });

        // When
        var run = console.Live(new Text("Initial")).StartAsync(async ctx =>
        {
            using var start = new ManualResetEventSlim(false);

            var updater = Task.Run(() =>
            {
                start.Wait();
                for (var i = 0; i < 200; i++)
                {
                    ctx.UpdateTarget(new Text($"Update {i}"));
                }
            });

            var logger = Task.Run(() =>
            {
                start.Wait();
                for (var i = 0; i < 200; i++)
                {
                    console.WriteLine($"Log {i}");
                }
            });

            start.Set();
            await Task.WhenAll(updater, logger).ConfigureAwait(false);
        });

        // Then
        await run.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Should_Not_Deadlock_When_Progress_Completes_Concurrently_With_Console_Write()
    {
        // Given
        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.Yes,
            Interactive = InteractionSupport.Yes,
            Out = new AnsiConsoleOutput(TextWriter.Null),
            Enrichment = new ProfileEnrichment { UseDefaultEnrichers = false },
        });

        using var cts = new CancellationTokenSource();
        var logger = Task.Run(() =>
        {
            var i = 0;
            while (!cts.IsCancellationRequested)
            {
                console.WriteLine($"Background log {i++}");
            }
        });

        try
        {
            // When
            var run = Task.Run(async () =>
            {
                for (var cycle = 0; cycle < 30; cycle++)
                {
                    await console.Progress()
                        .AutoRefresh(true)
                        .AutoClear(cycle % 2 == 0)
                        .StartAsync(ctx =>
                        {
                            var task = ctx.AddTask("Working");
                            task.Increment(50);
                            ctx.Refresh();
                            task.Increment(50);
                            return Task.CompletedTask;
                        }).ConfigureAwait(false);
                }
            });

            // Then
            await run.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            cts.Cancel();
            await logger.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }

    [Fact]
    public void Should_Render_Updated_Target_And_Overflow_On_Completion()
    {
        // Given
        using var writer = new StringWriter();
        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.Yes,
            Interactive = InteractionSupport.Yes,
            Out = new AnsiConsoleOutput(writer),
            Enrichment = new ProfileEnrichment { UseDefaultEnrichers = false },
        });
        console.Profile.Width = 40;
        console.Profile.Height = 2;

        // When
        console.Live(new Text("Initial"))
            .AutoClear(false)
            .Overflow(VerticalOverflow.Crop)
            .Start(ctx =>
            {
                ctx.UpdateTarget(new Text("Line 1\nLine 2\nLine 3"));
            });

        // Then
        var output = writer.ToString();
        output.ShouldContain("Line 1");
        output.ShouldContain("Line 2");
        output.ShouldContain("Line 3");
    }
}
