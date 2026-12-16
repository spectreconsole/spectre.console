namespace Spectre.Console.Tests.Unit;

public sealed class ProgressTaskTests
{
    [Fact]
    public void StartTime_Is_Set_From_TimeProvider_When_AutoStart_Is_True()
    {
        // Given
        var timeProvider = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var expectedStartTime = timeProvider.GetLocalNow().LocalDateTime;

        // When
        var task = new ProgressTask(1, "Foo", 100, autoStart: true, timeProvider);

        // Then
        task.StartTime.ShouldBe(expectedStartTime);
    }

    [Fact]
    public void StartTime_Is_Null_When_AutoStart_Is_False()
    {
        // Given
        var timeProvider = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));

        // When
        var task = new ProgressTask(1, "Foo", 100, autoStart: false, timeProvider);

        // Then
        task.StartTime.ShouldBeNull();
    }

    [Fact]
    public void StartTask_Uses_TimeProvider()
    {
        // Given
        var timeProvider = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var task = new ProgressTask(1, "Foo", 100, autoStart: false, timeProvider);
        var expectedStartTime = timeProvider.GetLocalNow().LocalDateTime;

        // When
        task.StartTask();

        // Then
        task.StartTime.ShouldBe(expectedStartTime);
    }

    [Fact]
    public void StopTask_Uses_TimeProvider()
    {
        // Given
        var timeProvider = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var task = new ProgressTask(1, "Foo", 100, autoStart: true, timeProvider);
        timeProvider.Advance(TimeSpan.FromSeconds(30));
        var expectedStopTime = timeProvider.GetLocalNow().LocalDateTime;

        // When
        task.StopTask();

        // Then
        task.StopTime.ShouldBe(expectedStopTime);
    }

    [Fact]
    public void ElapsedTime_Uses_TimeProvider()
    {
        // Given
        var timeProvider = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var task = new ProgressTask(1, "Foo", 100, autoStart: true, timeProvider);

        // When
        timeProvider.Advance(TimeSpan.FromSeconds(42));

        // Then
        task.ElapsedTime.ShouldBe(TimeSpan.FromSeconds(42));
    }

    [Fact]
    public void ElapsedTime_Is_Fixed_After_StopTask()
    {
        // Given
        var timeProvider = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var task = new ProgressTask(1, "Foo", 100, autoStart: true, timeProvider);
        timeProvider.Advance(TimeSpan.FromSeconds(10));
        task.StopTask();

        // When
        timeProvider.Advance(TimeSpan.FromSeconds(100));

        // Then
        task.ElapsedTime.ShouldBe(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void Speed_Uses_TimeProvider()
    {
        // Given
        var timeProvider = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var task = new ProgressTask(1, "Foo", 100, autoStart: true, timeProvider);

        // When
        task.Increment(25);
        timeProvider.Advance(TimeSpan.FromSeconds(5));
        task.Increment(25);

        // Then
        task.Speed.ShouldNotBeNull();
        task.Speed!.Value.ShouldBe(10.0, tolerance: 0.001);
    }

    [Fact]
    public void RemainingTime_Should_Be_Null_When_Speed_Is_Slightly_Negative()
    {
        // Given
        var timeProvider = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var task = new ProgressTask(1, "Foo", 100, autoStart: true, timeProvider);
        task.Value = 10;
        timeProvider.Advance(TimeSpan.FromSeconds(31));

        // When
        task.Value = 10 - 1e-10;
        timeProvider.Advance(TimeSpan.FromSeconds(2));

        // Then
        task.RemainingTime.ShouldBeNull();
    }

    [Fact]
    public void RemainingTime_Should_Be_Null_When_Speed_Is_Negative()
    {
        // Given
        var timeProvider = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var task = new ProgressTask(1, "Foo", 100, autoStart: true, timeProvider);
        task.Value = 50;
        timeProvider.Advance(TimeSpan.FromSeconds(31));

        // When
        task.Value = 20;
        timeProvider.Advance(TimeSpan.FromSeconds(2));

        // Then
        task.RemainingTime.ShouldBeNull();
    }

    [Fact]
    public void RemainingTime_Should_Clamp_To_MaxValue_At_Overflow_Boundary()
    {
        // Given
        var timeProvider = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var tinyStep = 100.0 / TimeSpan.MaxValue.TotalSeconds;
        var task = new ProgressTask(1, "Foo", 100.0 + tinyStep, autoStart: true, timeProvider);

        // When
        task.Increment(tinyStep);
        timeProvider.Advance(TimeSpan.FromSeconds(1));
        task.Increment(0);

        // Then
        task.RemainingTime.ShouldBe(TimeSpan.MaxValue);
    }

    [Fact]
    public void Speed_And_RemainingTime_Should_Be_Null_When_Clock_Moves_Backward()
    {
        // Given
        var timeProvider = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var task = new ProgressTask(1, "Foo", 100, autoStart: true, timeProvider);
        task.Increment(10);

        // When
        timeProvider.Advance(TimeSpan.FromSeconds(-5));
        task.Increment(10);

        // Then
        task.Speed.ShouldBeNull();
        task.RemainingTime.ShouldBeNull();
    }

    [Fact]
    public void RemainingTime_Should_Return_Expected_Estimate_When_Speed_Is_Positive()
    {
        // Given
        var timeProvider = new FakeTimeProvider(new DateTime(2024, 1, 1, 12, 0, 0));
        var task = new ProgressTask(1, "Foo", 100, autoStart: true, timeProvider);

        // When
        task.Increment(25);
        timeProvider.Advance(TimeSpan.FromSeconds(5));
        task.Increment(25);

        // Then
        task.RemainingTime.ShouldBe(TimeSpan.FromSeconds(5));
    }
}
