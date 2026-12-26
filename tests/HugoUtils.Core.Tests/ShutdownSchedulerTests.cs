using HugoUtils.Core.Shutdown;
using Microsoft.Extensions.Time.Testing;

namespace HugoUtils.Core.Tests;

[TestClass]
public sealed class ShutdownSchedulerTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 1, 15, 22, 0, 0, TimeSpan.Zero));
    private readonly FakeBackend _backend = new();

    [TestMethod]
    public async Task Schedule_SetsDeadlineAndCountsDown()
    {
        using ShutdownScheduler scheduler = new(_backend, _time);
        await scheduler.ScheduleAsync(TimeSpan.FromMinutes(30));
        _time.Advance(TimeSpan.FromMinutes(10));

        Assert.AreEqual(TimeSpan.FromMinutes(20), scheduler.Remaining);
        Assert.AreEqual(TimeSpan.FromMinutes(30), _backend.Scheduled);
        Assert.AreEqual(scheduler.Deadline, _backend.Deadline);
    }

    [TestMethod]
    public async Task Schedule_WarnsOnceAtFiveAndOneMinutes()
    {
        using ShutdownScheduler scheduler = new(_backend, _time);
        List<TimeSpan> warnings = [];
        scheduler.Warning += (_, e) => warnings.Add(e.Remaining);
        await scheduler.ScheduleAsync(TimeSpan.FromMinutes(15));

        _time.Advance(TimeSpan.FromMinutes(9));
        Assert.IsEmpty(warnings);
        for (int second = 0; second < 6 * 60; second++)
        {
            _time.Advance(TimeSpan.FromSeconds(1));
        }

        CollectionAssert.AreEqual(new[] { TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(1) }, warnings);
    }

    [TestMethod]
    public async Task Cancel_ClearsDeadlineAndWarnings()
    {
        using ShutdownScheduler scheduler = new(_backend, _time);
        int warnings = 0;
        scheduler.Warning += (_, _) => warnings++;
        await scheduler.ScheduleAsync(TimeSpan.FromMinutes(10));
        await scheduler.CancelAsync();
        _time.Advance(TimeSpan.FromHours(1));

        Assert.IsNull(scheduler.Remaining);
        Assert.IsNull(_backend.Deadline);
        Assert.IsNull(_backend.Scheduled);
        Assert.AreEqual(0, warnings);
    }

    [TestMethod]
    public async Task Postpone_AddsTimeToTheRemaining()
    {
        using ShutdownScheduler scheduler = new(_backend, _time);
        await scheduler.ScheduleAsync(TimeSpan.FromMinutes(20));
        _time.Advance(TimeSpan.FromMinutes(15));
        await scheduler.PostponeAsync(TimeSpan.FromMinutes(15));

        Assert.AreEqual(TimeSpan.FromMinutes(20), _backend.Scheduled);
    }

    [TestMethod]
    public void Constructor_RecoversPendingCountdownAndIgnoresPastOnes()
    {
        _backend.Deadline = _time.GetUtcNow().AddMinutes(12);
        using (ShutdownScheduler scheduler = new(_backend, _time))
        {
            Assert.AreEqual(TimeSpan.FromMinutes(12), scheduler.Remaining);
        }

        _backend.Deadline = _time.GetUtcNow().AddMinutes(-1);
        using (ShutdownScheduler scheduler = new(_backend, _time))
        {
            Assert.IsNull(scheduler.Remaining);
        }
    }

    [TestMethod]
    public async Task Schedule_KeepsPreviousStateWhenWindowsFails()
    {
        using ShutdownScheduler scheduler = new(_backend, _time);
        _backend.Error = new InvalidOperationException();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => scheduler.ScheduleAsync(TimeSpan.FromMinutes(5)));
        Assert.IsNull(scheduler.Deadline);
    }

    [TestMethod]
    [DataRow(23, 30, 90)]
    [DataRow(21, 0, 23 * 60)]
    [DataRow(22, 0, 24 * 60)]
    public void DelayUntil_ReturnsNextOccurrence(int hour, int minute, int expectedMinutes)
    {
        TimeSpan delay = ShutdownScheduler.DelayUntil(new TimeOnly(hour, minute), _time.GetUtcNow());
        Assert.AreEqual(TimeSpan.FromMinutes(expectedMinutes), delay);
    }

    private sealed class FakeBackend : IShutdownBackend
    {
        public DateTimeOffset? Deadline { get; set; }

        public TimeSpan? Scheduled { get; private set; }

        public Exception? Error { get; set; }

        public Task ScheduleAsync(TimeSpan delay)
        {
            Scheduled = delay;
            return Error is null ? Task.CompletedTask : Task.FromException(Error);
        }

        public Task CancelAsync()
        {
            Scheduled = null;
            return Task.CompletedTask;
        }
    }
}
