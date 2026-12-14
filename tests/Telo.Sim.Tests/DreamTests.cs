using Telo.Sim.Save;
using Telo.Sim.Town;

namespace Telo.Sim.Tests;

/// <summary>DR1: the first sleep of each act dreams it, once per save, never an older act's; the morning text says so.</summary>
public class DreamTests
{
    [Fact]
    public void Tonight_is_the_acts_dream_once_and_never_an_older_ones()
    {
        var sim = TestContent.NewGame();
        var s = sim.State; var c = sim.Content;
        Assert.Equal("dream-act0", DreamRules.Tonight(s, c)?.Id);   // a new game's first sleep
        sim.Dreamt(DreamRules.Tonight(s, c)!);
        sim.Sleep();
        Assert.Contains(s.Texts, t => t.Body.StartsWith("You dreamt of a tower"));   // PIP's morning line
        Assert.Null(DreamRules.Tonight(s, c));                                         // the second sleep is only the night
        s.ActIndex = 2;                                                                // Act 1 slept through in one go: its dream is gone
        Assert.Equal("dream-act2", DreamRules.Tonight(s, c)?.Id);
        s.ProjectsDone.Add("proj-dc-lit");                                             // the night the board is lit comes first
        Assert.Equal("dream-lit", DreamRules.Tonight(s, c)?.Id);

        var back = SaveCodec.FromJson(SaveCodec.ToJson(s), c);
        Assert.Contains("dream-act0", back.Dreamt);
        Assert.Equal("dream-lit", DreamRules.Tonight(back, c)?.Id);
    }

    [Fact]
    public void An_older_save_has_dreamt_up_to_its_act()
    {
        var sim = TestContent.NewGame();
        var s = sim.State; var c = sim.Content;
        s.ActIndex = 3;
        var json = SaveCodec.ToJson(s).Replace($"\"version\": {Telo.Sim.World.GameState.CurrentVersion}", "\"version\": 33");
        var old = SaveCodec.FromJson(json, c);
        Assert.Contains("dream-act3", old.Dreamt);
        Assert.Null(DreamRules.Tonight(old, c));
    }
}
