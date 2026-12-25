using Telo.Sim.Playtest;

namespace Telo.Sim.Tests;

/// <summary>PT2: the playtest notebook writes what the owner needs to report an evening's play, and stays quiet otherwise.</summary>
public class PlaytestNotesTests
{
    private static PlaytestNotes.Moment At(double t, int act = 0, int day = 1, double fps = 60, string where = "town", string looking = "") =>
        new(t, act, $"Act{act}", day, $"{day} Mar 1983", "09:00", 1234, 5, where, looking, "Answer the phone", fps);

    [Fact]
    public void FirstWatchNotesTheStartThenNothingUntilSomethingChanges()
    {
        var n = new PlaytestNotes();
        Assert.Contains("started in Act 0", n.Watch(At(0)));
        Assert.Equal("", n.Watch(At(1)));
        Assert.Equal("", n.Watch(At(2)));
    }

    [Fact]
    public void ActsAndDaysAreTimedInRealMinutes()
    {
        var n = new PlaytestNotes();
        n.Watch(At(0, act: 0, day: 1));
        var day = n.Watch(At(450, act: 0, day: 2));
        Assert.Contains("day 2 began", day);
        Assert.Contains("7.5 min", day);
        var act = n.Watch(At(1800, act: 1, day: 2));
        Assert.Contains("reached Act 1", act);
        Assert.Contains("Act0 took 30 min", act);
        n.Watch(At(2250, act: 1, day: 3));
        n.Watch(At(2730, act: 1, day: 4));
        var sum = n.Summary(3000);
        Assert.Contains("| 0: Act0 | 30 min |", sum);
        Assert.Contains("| 1: Act1 (still going) | 20 min |", sum);
        // whole days only (day 2 ran 450 → 2250, 30 min; day 3 ran 2250 → 2730, 8 min): 19 min average
        Assert.Contains("2 whole days", sum);
        Assert.Contains("19 min each on average", sum);
    }

    [Fact]
    public void ASlowPatchNeedsToLastAndIsNotRepeatedEveryFrame()
    {
        var n = new PlaytestNotes();
        n.Watch(At(0));
        Assert.Equal("", n.Watch(At(10, fps: 12)));
        Assert.Equal("", n.Watch(At(11, fps: 12)));
        Assert.Equal("", n.Watch(At(12, fps: 40)));   // a blip, not a patch
        Assert.Equal("", n.Watch(At(20, fps: 12)));
        var slow = n.Watch(At(23.5, fps: 12, where: "Main Street", looking: "E  Knock"));
        Assert.Contains("slow patch: 12 fps", slow);
        Assert.Contains("Main Street", slow);
        Assert.Equal("", n.Watch(At(40, fps: 12)));   // still slow, already noted
        Assert.Equal(1, n.SlowPatches);
        Assert.Contains("slow patch", n.Watch(At(90, fps: 12)));   // a minute on, noted again
    }

    [Fact]
    public void MarksAreNumberedAndCarryWhereAndWhat()
    {
        var n = new PlaytestNotes();
        n.Watch(At(0));
        var first = n.Mark(At(65, looking: "E  Pick up the notebook"), "mark-01.jpg");
        var second = n.Mark(At(130, where: ""), "mark-02.jpg");
        Assert.Contains("### Mark 1 · `0:01:05`", first);
        Assert.Contains("E  Pick up the notebook", first);
        Assert.Contains("$1,234", first);
        Assert.Contains("[mark-01.jpg](mark-01.jpg)", first);
        Assert.Contains("What felt off", first);
        Assert.Contains("### Mark 2", second);
        Assert.Contains("(not known)", second);
        Assert.Equal(2, n.Marks);
        Assert.Contains("**marks:** 2", n.Summary(200));
    }

    [Theory]
    [InlineData(0, "0:00:00")]
    [InlineData(65, "0:01:05")]
    [InlineData(3725, "1:02:05")]
    public void ClockReadsHoursMinutesSeconds(double s, string want) => Assert.Equal(want, PlaytestNotes.Clock(s));

    [Theory]
    [InlineData(30, "0.5 min")]
    [InlineData(1200, "20 min")]
    [InlineData(4500, "1 h 15 min")]
    public void MinutesReadPlainly(double s, string want) => Assert.Equal(want, PlaytestNotes.Minutes(s));
}
