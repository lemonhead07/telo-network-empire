using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public sealed class StoryGuideTests
{
    [Fact]
    public void Day1_starts_focused_and_progressively_uncovers_room_world_and_manual()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var c = sim.Content;

        // Day 1 minute 1: Chapter 1 ("A message on the machine")
        Assert.Equal(0, StoryGuideRules.ChapterIndex(s, c));
        Assert.Equal(RoomBeaconTarget.AnsweringMachine, StoryGuideRules.RoomBeacon(s, c));

        // Room starts clean: TicketRail, LinePlan & MemoryWall stay tucked away on Day 1
        Assert.False(StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.TicketRail));
        Assert.False(StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.LinePlan));
        Assert.False(StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.MemoryWall));

        // Town side activities wait quietly until The Round (Ch 6) / Act 1+
        Assert.False(StoryGuideRules.IsWorldFeatureUnlocked(s, c, WorldFeature.Gym));
        Assert.False(StoryGuideRules.IsWorldFeatureUnlocked(s, c, WorldFeature.DailyErrands));
        Assert.False(StoryGuideRules.IsWorldFeatureUnlocked(s, c, WorldFeature.SaturdayMarket));

        // Field Manual starts with ONLY Page 1 (no spoilers!)
        Assert.Single(StoryGuideRules.UnlockedManualPages(s, c));

        // Take first enquiry -> advances to Ch 2 (First install): Van plaque & Manual page 2 unlock!
        sim.TakeEnquiry();
        Assert.Equal(1, StoryGuideRules.ChapterIndex(s, c));
        Assert.True(StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.VanGuidePlaque));
        Assert.Equal(RoomBeaconTarget.DoorAndVan, StoryGuideRules.RoomBeacon(s, c));
        Assert.Equal(2, StoryGuideRules.UnlockedManualPages(s, c).Count);

        // Reach Free / Act 1 -> Room tools, Main Street life, Market & more manual pages uncover!
        s.ActIndex = 1;
        Assert.True(StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.LinePlan));
        Assert.True(StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.MemoryWall));
        Assert.True(StoryGuideRules.IsWorldFeatureUnlocked(s, c, WorldFeature.Gym));
        Assert.True(StoryGuideRules.IsWorldFeatureUnlocked(s, c, WorldFeature.BusService));
        Assert.True(StoryGuideRules.IsWorldFeatureUnlocked(s, c, WorldFeature.SaturdayMarket));
        Assert.True(StoryGuideRules.UnlockedManualPages(s, c).Count >= 6);
    }

    [Fact]
    public void Every_plot_chapter_has_a_readable_guide_and_hint()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var c = sim.Content;

        string board = StoryGuideRules.StoryBoardText(s, c);
        Assert.Contains("CHAPTER 1 OF", board);
        Assert.Contains("HOW TO DO IT:", board);
        Assert.Contains("RIGHT NOW:", board);

        var guide = StoryGuideRules.CurrentGuide(s, c);
        Assert.False(string.IsNullOrWhiteSpace(guide.Step1));
        Assert.False(string.IsNullOrWhiteSpace(guide.Hint));
        Assert.False(string.IsNullOrWhiteSpace(guide.UnlocksNext));
    }
}
