using System.Drawing;
using System.Runtime.InteropServices;
using HugoUtils.Core.Interop;
using HugoUtils.Core.NoIdle;

namespace HugoUtils.Core.Tests;

[TestClass]
public sealed class NoIdleTests
{
    private static readonly Rectangle s_screen = new(-1920, 0, 1920, 1080);

    [TestMethod]
    public void Origin_StaysInsideTheSelectedScreen()
    {
        Assert.AreEqual(new Point(-192, 648), NoIdleSession.GetOrigin(s_screen));
    }

    [TestMethod]
    public void Continuous_SweepsAroundTheOriginWithoutLeavingTheRange()
    {
        FakeMouse mouse = new();
        NoIdleSession session = new(new NoIdleOptions(s_screen, NoIdleMode.Continuous), mouse);
        session.Begin();
        List<int> offsets = [];
        for (int step = 0; step < 200; step++)
        {
            Assert.AreEqual(NoIdleState.Running, session.Step(TimeSpan.FromSeconds(step)));
            offsets.Add(mouse.Position.X + 192);
        }

        Assert.AreEqual(100, offsets.Max());
        Assert.AreEqual(-100, offsets.Min());
    }

    [TestMethod]
    public void VerticalMovement_StopsAfterTheGracePeriod()
    {
        FakeMouse mouse = new();
        NoIdleSession session = new(new NoIdleOptions(s_screen, NoIdleMode.Continuous), mouse);
        session.Begin();

        mouse.Position += new Size(0, 5);
        Assert.AreEqual(NoIdleState.Running, session.Step(TimeSpan.FromMilliseconds(500)));
        Assert.AreEqual(648, mouse.Position.Y);

        mouse.Position += new Size(0, 5);
        Assert.AreEqual(NoIdleState.Interrupted, session.Step(TimeSpan.FromSeconds(2)));
    }

    [TestMethod]
    public void Timed_CompletesAtTheEnd()
    {
        NoIdleSession session = new(
            new NoIdleOptions(s_screen, NoIdleMode.Timed, TimeSpan.FromMinutes(2)), new FakeMouse());
        session.Begin();

        Assert.AreEqual(NoIdleState.Running, session.Step(TimeSpan.FromSeconds(119)));
        Assert.AreEqual(NoIdleState.Completed, session.Step(TimeSpan.FromSeconds(120)));
    }

    [TestMethod]
    public void Interval_AlternatesMovementAndPause()
    {
        FakeMouse mouse = new();
        NoIdleSession session = new(
            new NoIdleOptions(s_screen, NoIdleMode.Interval, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2)), mouse);
        session.Begin();

        Assert.IsTrue(Moves(30));
        Assert.IsFalse(Moves(60));
        Assert.IsFalse(Moves(170));
        Assert.IsTrue(Moves(180));
        Assert.IsFalse(Moves(240));

        bool Moves(int second)
        {
            Point before = mouse.Position;
            Assert.AreEqual(NoIdleState.Running, session.Step(TimeSpan.FromSeconds(second)));
            return before != mouse.Position;
        }
    }

    [TestMethod]
    public async Task Service_ReportsStartAndStopAndReplacesSessions()
    {
        using NoIdleService service = new(new FakeMouse());
        TaskCompletionSource<NoIdleState> stopped = new();
        int starts = 0;
        service.StateChanged += (_, e) =>
        {
            if (e.State == NoIdleState.Running)
            {
                starts++;
            }
            else
            {
                stopped.TrySetResult(e.State);
            }
        };

        service.Start(new NoIdleOptions(s_screen, NoIdleMode.Continuous));
        service.Start(new NoIdleOptions(s_screen, NoIdleMode.Continuous));
        await Task.Delay(100);
        Assert.IsTrue(service.IsRunning);
        Assert.IsFalse(stopped.Task.IsCompleted);

        service.Stop();
        Assert.AreEqual(NoIdleState.Stopped, await stopped.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.IsFalse(service.IsRunning);
        Assert.AreEqual(2, starts);
    }

    [TestMethod]
    [DataRow(NoIdleMode.Timed, 0, 0)]
    [DataRow(NoIdleMode.Timed, 1441, 0)]
    [DataRow(NoIdleMode.Interval, 5, 0)]
    public void InvalidOptions_AreRejected(NoIdleMode mode, int active, int pause)
    {
        using NoIdleService service = new(new FakeMouse());
        NoIdleOptions options = new(s_screen, mode, TimeSpan.FromMinutes(active), TimeSpan.FromMinutes(pause));
        Assert.ThrowsExactly<ArgumentException>(() => service.Start(options));
        Assert.IsFalse(service.IsRunning);
    }

    [TestMethod]
    public void NativeInput_HasTheSizeWindowsExpects()
    {
        Assert.AreEqual(40, Marshal.SizeOf<NativeMethods.Input>());
    }

    [TestMethod]
    [DataRow(1080)]
    [DataRow(1920)]
    [DataRow(3840)]
    [DataRow(7680)]
    public void NormalizeCoordinate_MapsBackToTheSamePixel(int extent)
    {
        foreach (int origin in new[] { -1920, 0, 1080 })
        {
            foreach (int pixel in new[] { 0, 1, 480, extent - 1 })
            {
                int absolute = WindowsMouse.NormalizeCoordinate(origin + pixel, origin, extent);
                Assert.AreEqual(pixel, (int)((long)absolute * extent / 65536));
            }
        }
    }

    private sealed class FakeMouse : IMouse
    {
        public Point Position { get; set; }

        public void MoveTo(Point position) => Position = position;
    }
}
