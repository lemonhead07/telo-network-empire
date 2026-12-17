using Telo.Sim.Core;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class EventDeliveryTests
{
    [Fact]
    public void Events_Route_To_Mail_Fax_Radio_And_Phone_Without_Duplicating_Noise()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;

        // Day 1 PIP info stays on Phone only (zero physical clutter on Day 1)
        Assert.Equal(0, EventDeliveryRules.UnreadCount(s, DeliveryChannel.MailMat));
        Assert.Equal(0, EventDeliveryRules.UnreadCount(s, DeliveryChannel.FaxRoll));
        Assert.Equal(0, EventDeliveryRules.UnreadCount(s, DeliveryChannel.DeskRadio));

        // Early Day 1 money & milestone land on the Doormat Mail Tray
        s.Emit(EventKind.Milestone, "First customer: Dot Brennan. A dial tone and $40.", "c-1");
        s.Emit(EventKind.Money, "The bank has written. In red ink, which feels personal.");
        s.Emit(EventKind.Announcement, "1984: Home microcomputers sweep the high street.");
        Assert.Equal(2, EventDeliveryRules.UnreadCount(s, DeliveryChannel.MailMat));
        Assert.Equal(0, EventDeliveryRules.UnreadCount(s, DeliveryChannel.FaxRoll));
        Assert.Equal(1, EventDeliveryRules.UnreadCount(s, DeliveryChannel.DeskRadio));

        // Once Act 1+ (or staff hired), operational faults, milestones & crew work curl out of the 1985 Thermal Fax
        s.ActIndex = 1;
        Assert.True(EventDeliveryRules.FaxUnlocked(s, sim.Content));
        s.Emit(EventKind.Defect, "Fault on Ruth's line — wet drop wire.");
        s.Emit(EventKind.Work, "Line Crew finished Church Lane overnight.");
        s.Emit(EventKind.Defect, "A letter arrives from a software publisher's solicitor about the file area."); // explicit letter -> MailMat!
        Assert.Equal(2, EventDeliveryRules.UnreadCount(s, DeliveryChannel.FaxRoll));
        Assert.Equal(3, EventDeliveryRules.UnreadCount(s, DeliveryChannel.MailMat));

        // Reading a channel clears its unread badge deterministically
        int cleared = EventDeliveryRules.MarkRead(s, DeliveryChannel.MailMat);
        Assert.Equal(3, cleared);
        Assert.Equal(0, EventDeliveryRules.UnreadCount(s, DeliveryChannel.MailMat));
        Assert.Equal(2, EventDeliveryRules.UnreadCount(s, DeliveryChannel.FaxRoll));

        // Tuning the radio clears radio unread count and returns the latest Valley FM bulletin
        string broadcast = EventDeliveryRules.TuneRadio(s, sim.Content);
        Assert.Contains("VALLEY FM", broadcast);
        Assert.Contains("Home microcomputers", broadcast);
        Assert.Equal(0, EventDeliveryRules.UnreadCount(s, DeliveryChannel.DeskRadio));
    }

    [Fact]
    public void Inbox_RoundTrips_Through_SaveCodec_v51()
    {
        var sim = TestContent.NewGame(42);
        sim.State.ActIndex = 1;
        sim.State.Emit(EventKind.Money, "Monthly billing settled: +$320.");
        sim.State.Emit(EventKind.Defect, "Fault on Eastgate pillar — pair 14 dead.");
        sim.State.Emit(EventKind.Echo, "Word on Main Street: TELO lines stay up in rain.");
        EventDeliveryRules.MarkRead(sim.State, DeliveryChannel.MailMat);

        var loaded = SaveCodec.FromJson(SaveCodec.ToJson(sim.State));

        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Equal(0, EventDeliveryRules.UnreadCount(loaded, DeliveryChannel.MailMat));
        Assert.Equal(1, EventDeliveryRules.UnreadCount(loaded, DeliveryChannel.FaxRoll));
        Assert.Equal(1, EventDeliveryRules.UnreadCount(loaded, DeliveryChannel.DeskRadio));
        Assert.Single(EventDeliveryRules.ForChannel(loaded, DeliveryChannel.FaxRoll));
    }
}
