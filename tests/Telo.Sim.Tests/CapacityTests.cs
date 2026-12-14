using Telo.Sim.Build;
using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>NET1: cables and pillars fill up, pair gain vs cable augmentation and cut-over, and exchange ports by kind.</summary>
public class CapacityTests
{
    [Fact]
    public void Full_pillar_refuses_new_connection_until_pair_gained_or_augmented_and_pair_gain_caps_speed()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State; var c = sim.Content;
        s.ActIndex = 2; s.Cash = 5000; s.Modems = 20; s.Switch.Stage = 3;
        s.ProjectsDone.Add("proj-church-poles");
        s.ProjectsDone.Add("proj-eastgate-cabinet");
        var eg = c.Cable("cable-eg")!;
        SwitchRules.LandNow(s, c, eg);

        // Connect the first 8 houses on Eastgate (pillarPairs = 8): all succeed on clean copper
        for (int i = 0; i < eg.PillarPairs; i++)
        {
            var cust = TownRules.SignUp(s, c.Lots[eg.Lots[i]]);
            Assert.True(TownRules.FitSocket(s, cust.Id, c));
            Assert.True(SwitchRules.AutoWire(s, c, cust, sloppy: false));
            Assert.False(LineReadings.For(s, c, cust)!.PairGain);
        }
        Assert.True(CapacityRules.IsFull(s, c, eg));

        // 9th house on Eastgate is refused while the pillar is full
        var ninth = TownRules.SignUp(s, c.Lots[eg.Lots[eg.PillarPairs]]);
        Assert.False(CapacityRules.CanConnect(s, c, ninth));
        Assert.False(TownRules.FitSocket(s, ninth.Id, c));
        Assert.False(SwitchRules.Seat(s, ninth, c));
        Assert.False(SwitchRules.AutoWire(s, c, ninth, sloppy: false));
        Assert.Contains("full", CapacityRules.PillarBlocked(s, c, ninth)!);

        // Option A: fit a pair gain unit (cheap, now) -> 9th house connects, but rides pair gain (caps fast modems)
        Assert.True(CapacityRules.FitPairGain(s, c, eg, Tools.Toolbox));
        Assert.True(CapacityRules.CanConnect(s, c, ninth));
        Assert.True(TownRules.FitSocket(s, ninth.Id, c));
        Assert.True(SwitchRules.AutoWire(s, c, ninth, sloppy: false));
        var reading = LineReadings.For(s, c, ninth)!;
        Assert.True(reading.PairGain);
        Assert.Contains(LineReadings.Check(reading, Stock.Item(c, "prod-14k")!), m => m.Word == "noPairGain" && m.Effect == FitEffect.Slow);

        // Line plan notes reflect pair gain
        var sheet = NetPlan.Lay(s, c);
        Assert.Contains(sheet.Node("cable-eg")!.Notes!, n => n.Contains("pair gain"));

        // Option B later: augment the cable, then cut over -> pair gain clears, clean copper restored
        var aug = c.Project("proj-aug-eg")!;
        ProjectRules.Finish(s, c, aug);
        Assert.True(CapacityRules.NeedsCutOver(s, c, eg));
        Assert.True(CapacityRules.CutOverCable(s, c, eg, Tools.Toolbox));
        Assert.False(CapacityRules.NeedsCutOver(s, c, eg));
        Assert.False(LineReadings.For(s, c, ninth)!.PairGain);

        // Save v39 round-trip preserves NET1 state
        var back = SaveCodec.FromJson(SaveCodec.ToJson(s), c);
        Assert.Contains("cable-eg", back.CutOver);
        Assert.False(LineReadings.For(back, c, back.Customers.First(x => x.Id == ninth.Id))!.PairGain);
    }

    [Fact]
    public void Exchange_ports_by_kind_track_usage_buy_fit_and_line_plan_notes()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State; var c = sim.Content;
        s.ActIndex = 4; s.Cash = 5000;
        s.ProjectsDone.Add("proj-modem-bank");
        s.ProjectsDone.Add("proj-dslam");

        Assert.True(CapacityRules.PortUnlocked(s, c, PortKind.ModemBank));
        Assert.True(CapacityRules.PortUnlocked(s, c, PortKind.Dslam));
        Assert.Equal(8, CapacityRules.PortCapacity(s, c, PortKind.Dslam));

        // Fill all 8 base DSLAM ports with broadband subscribers
        for (int i = 0; i < 8; i++)
        {
            var cust = sim.AddCustomer($"BB {i}", "family", 20);
            cust.Products.Add("prod-broadband");
        }
        Assert.Equal(8, CapacityRules.PortUsed(s, c, PortKind.Dslam));
        Assert.True(CapacityRules.WouldOverflowPort(s, c, c.Products["prod-broadband"]));

        // Waiting broadband order triggers PortShort -> buy & slot a DSLAM port card
        var extra = sim.AddCustomer("BB 9", "family", 20);
        s.Orders.Add(new Order { Id = "ord-bb", CustomerId = extra.Id, ProductId = "prod-broadband", PlacedDay = s.Day });
        Assert.Equal(PortKind.Dslam, CapacityRules.PortShort(s, c));
        Assert.Contains(NetPlan.Lay(s, c).Node("frame")!.Notes!, n => n.Contains("DSLAM: 8/8 ports FULL"));

        Assert.True(CapacityRules.BuyPortCard(s, c, PortKind.Dslam));
        Assert.Equal(PortKind.Dslam, CapacityRules.StockedPortCard(s));
        Assert.True(CapacityRules.FitPortCard(s, c, PortKind.Dslam));
        Assert.Equal(16, CapacityRules.PortCapacity(s, c, PortKind.Dslam));
        Assert.False(CapacityRules.WouldOverflowPort(s, c, c.Products["prod-broadband"]));
        Assert.Equal(12, CapacityRules.MonthlyPortUpkeep(s));

        // Save round-trip keeps fitted port cards
        var back = SaveCodec.FromJson(SaveCodec.ToJson(s), c);
        Assert.Equal(16, CapacityRules.PortCapacity(back, c, PortKind.Dslam));
    }
}
