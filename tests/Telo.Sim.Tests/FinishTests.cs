using System.Text.Json.Nodes;
using Telo.Sim.Act;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>One bot playthrough from a new game to Exchange 0, shared by the finish tests (played once, about 15 s).</summary>
public sealed class FinishRun
{
    public sealed record Leg(int Act, int Day, double RealHours, long Cash, int Subs, string Save);

    public Simulation Sim { get; }
    public ActorState Me { get; }
    public Planet.PlanetGen Gen { get; }
    public List<Leg> Acts { get; } = new();
    public List<string> Log { get; } = new();
    public List<int> Chapters { get; } = new();
    public long LowestCash { get; private set; } = long.MaxValue;

    /// <summary>Where the run stops if it never ends: forty years of days is far past any finished game (about 900 days).</summary>
    public const int DayLimit = 365 * 40;

    public FinishRun() : this(1983) { }

    public static FinishRun ForSeed(ulong seed) => new(seed);

    private FinishRun(ulong seed)
    {
        Sim = Simulation.NewGame(TestContent.Db, seed);
        Me = Sim.Actor();
        Gen = TestContent.Planet(1983);
        var s = Sim.State;
        Chapters.Add(Plot.Index(s, Sim.Content));
        Acts.Add(new Leg(0, 0, 0, s.Cash, s.TotalSubscribers, SaveCodec.ToJson(s)));
        Bot.Play(Sim, Me, Gen, () => s.Finale?.ExchangeZeroOpened == true || s.Day > Simulation.StartDate.Day + DayLimit, 3_000_000,
            (id, why) =>
            {
                LowestCash = Math.Min(LowestCash, s.Cash);
                Log.Add($"{s.Date} {Clock.Text(s)} act{s.ActIndex} {id}  ({why}) ${s.Cash}");
                if (Log.Count > 400) Log.RemoveAt(0);
                int ch = Plot.Index(s, Sim.Content);
                if (ch != Chapters[^1]) Chapters.Add(ch);
                if (s.ActIndex != Acts[^1].Act)
                    Acts.Add(new Leg(s.ActIndex, s.Day - Simulation.StartDate.Day, Sim.RealSeconds / 3600, s.Cash, s.TotalSubscribers, SaveCodec.ToJson(s)));
            });
    }

    public string Report() =>
        string.Join("\n", Acts.Select(l => $"act {l.Act}: day {l.Day}, {l.RealHours:0.0} real h, ${l.Cash}, {l.Subs} subs")) +
        $"\nend: act {Sim.State.ActIndex}, day {Sim.State.Day - Simulation.StartDate.Day}, {Sim.RealSeconds / 3600:0.0} real h, lowest cash ${LowestCash}" +
        $"\nnext: {Guidance.Next(Sim.State, Sim.Content).Text}\nlast actions:\n{string.Join("\n", Log.TakeLast(15))}";
}

/// <summary>
/// FIN1: the game can be finished. Two halves. The audit reads the content and proves the road from Act 0 to Exchange 0 has
/// no missing name, loop, step that needs a later act, act exit that its act can't meet, or gate the world announces too late.
/// The playthrough proves the rules carry a player down it: the bot (no god keys, no state edits) plays a new game to the
/// opened Exchange 0, through every act in order, and then, from the start of every act, plays on again with no money at all
/// (money that runs out must never end the game). TELO_SEEDS=7,42 plays more seeds the same way, by hand.
/// What it can't prove: other choices than the bot's (it always takes the first answer to the Act 7 decisions), every seed,
/// or that the real 3D world lets you reach every place (tools/inworld-check.sh and the walking player cover that).
/// </summary>
public class FinishTests : IClassFixture<FinishRun>
{
    private readonly FinishRun _run;
    private readonly Xunit.Abstractions.ITestOutputHelper _out;
    public FinishTests(FinishRun run, Xunit.Abstractions.ITestOutputHelper output) { _run = run; _out = output; }

    [Fact]
    public void The_bot_plays_a_new_game_to_exchange_0()
    {
        var s = _run.Sim.State; var c = _run.Sim.Content;
        _out.WriteLine(_run.Report());
        Assert.True(s.Finale?.ExchangeZeroOpened == true, "Exchange 0 never opened\n" + _run.Report());
        // every act, in order, none skipped
        Assert.Equal(Enumerable.Range(0, c.Acts.Count), _run.Acts.Select(l => l.Act));
        // through the work, not around it: every build on the road is built, the Blackout was survived, the sandbox is open
        Assert.All(c.Projects.Where(p => !ProjectRules.IsOptionalId(p.Id) && p.Id != "proj-peering"), p => Assert.Contains(p.Id, s.ProjectsDone));
        Assert.Equal(BlackoutPhase.Resolved, s.Finale!.Blackout);
        Assert.True(s.Finale.SandboxActive);
        Assert.True(SpectrumAuctionRules.WonCount(s) >= 1 && (s.AlarmStorm?.StormsCleared ?? 0) >= 1 && PlatformRules.ChoicesMadeCount(s) >= 2);
        // one plot line, chapter after chapter, never back
        Assert.Equal(Enumerable.Range(0, _run.Chapters.Count), _run.Chapters);
        Assert.Equal(c.Plot.Count - 1, _run.Chapters[^1]);
        // the epilogue reads the life you lived
        var epilogue = FinaleRules.BuildEpilogue(s, c);
        Assert.Equal(s.ProjectsDone.Count, epilogue.ProjectsDone);
        Assert.Contains("1983", epilogue.SpanText);
    }

    /// <summary>
    /// Money is a setback, never a wall (CLAUDE.md: failure costs time, money or satisfaction, never progress): load the save
    /// from the morning each act began, empty the till, and the bot still reaches the next act (the last: Exchange 0).
    /// </summary>
    [Fact]
    public void Going_broke_at_the_start_of_any_act_never_ends_the_game()
    {
        var failed = new List<string>();
        foreach (var leg in _run.Acts)
        {
            var s = SaveCodec.FromJson(leg.Save, TestContent.Db);
            var sim = new Simulation(TestContent.Db, s);
            var me = sim.Actor();
            s.Cash = 0;
            int day0 = s.Day;
            bool Done() => leg.Act == TestContent.Db.Acts.Count - 1 ? s.Finale?.ExchangeZeroOpened == true : s.ActIndex > leg.Act;
            Bot.Play(sim, me, _run.Gen, () => Done() || s.Day > day0 + 365 * 15, 2_000_000);
            _out.WriteLine($"broke at the start of act {leg.Act} (had ${leg.Cash}): {(Done() ? "made it" : "STUCK")} in {s.Day - day0} days");
            if (!Done()) failed.Add($"act {leg.Act}: still in act {s.ActIndex} after {s.Day - day0} days, ${s.Cash}: {Guidance.Next(s, TestContent.Db).Text}");
        }
        Assert.True(failed.Count == 0, "no way back from $0:\n" + string.Join("\n", failed));
    }

    /// <summary>
    /// Act 7 asks two questions (the privacy folder, NezTel's merger fax) and the bot always gives the first answer. From the
    /// morning Act 7 began, give each of the four pairs of answers (through the rules the desk's buttons call, the same morning
    /// the buttons appear), then let the bot play on: every pair still reaches Exchange 0.
    /// </summary>
    [Theory]
    [InlineData(PrivacyStance.ProtectCustomers, NezForkChoice.ContestNadir)]
    [InlineData(PrivacyStance.ProtectCustomers, NezForkChoice.MergeWithNezTel)]
    [InlineData(PrivacyStance.MonetiseTelemetry, NezForkChoice.ContestNadir)]
    [InlineData(PrivacyStance.MonetiseTelemetry, NezForkChoice.MergeWithNezTel)]
    public void Every_answer_to_act_7s_two_questions_still_reaches_exchange_0(PrivacyStance privacy, NezForkChoice fork)
    {
        var leg = _run.Acts.Single(l => l.Act == 7);
        var s = SaveCodec.FromJson(leg.Save, TestContent.Db);
        var sim = new Simulation(TestContent.Db, s);
        var me = sim.Actor();
        s.Cash += PlatformRules.ProtectSetupCost + PlatformRules.ContestNadirEntryCost;   // what the dearer answers cost, so the choice isn't made by the till
        Assert.True(PlatformRules.DecidePrivacy(s, privacy).Ok);
        Assert.True(PlatformRules.DecideNezFork(s, fork).Ok);
        int day0 = s.Day;
        Bot.Play(sim, me, _run.Gen, () => s.Finale?.ExchangeZeroOpened == true || s.Day > day0 + 365 * 15, 2_000_000);
        _out.WriteLine($"{privacy} + {fork}: act {s.ActIndex}, {s.Day - day0} days, Exchange 0 {(s.Finale?.ExchangeZeroOpened == true ? "open" : "SHUT")}");
        Assert.True(s.Finale?.ExchangeZeroOpened == true, $"{privacy} + {fork}: stuck in act {s.ActIndex}: {Guidance.Next(s, TestContent.Db).Text}");
        Assert.Equal(privacy, s.Platform!.Privacy);
        Assert.Equal(fork, s.Platform.NezFork);
    }

    /// <summary>TELO_SEEDS=7,42,2026 plays those seeds to Exchange 0 too (by hand: the check stays one seed so it stays fast).</summary>
    [Fact]
    public void More_seeds_finish_when_asked()
    {
        foreach (var seed in (Environment.GetEnvironmentVariable("TELO_SEEDS") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(ulong.Parse))
        {
            var run = FinishRun.ForSeed(seed);
            _out.WriteLine($"seed {seed}:\n{run.Report()}");
            Assert.True(run.Sim.State.Finale?.ExchangeZeroOpened == true, $"seed {seed} never opened Exchange 0\n" + run.Report());
        }
    }
}

/// <summary>FIN1, first half: the audit of the content's road (no playing, instant). See <see cref="ProgressionAudit"/>.</summary>
public class RoadTests
{
    [Fact]
    public void The_content_has_one_unbroken_road_from_act_0_to_exchange_0()
    {
        var problems = ProgressionAudit.Problems(TestContent.Db);
        Assert.True(problems.Count == 0, "the road is broken:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Every_milestone_measure_counts_from_the_act_the_audit_says()
    {
        var s = Simulation.NewGame(TestContent.Db, 1).State;
        void Check(ConditionKind k, Func<GameState, bool> unlocked)
        {
            int first = ProgressionAudit.FirstAct(k);
            s.ActIndex = first; Assert.True(unlocked(s), $"{k} should count in act {first}");
            if (first > 0) { s.ActIndex = first - 1; Assert.False(unlocked(s), $"{k} counts before act {first}: update ProgressionAudit.FirstAct"); }
        }
        Check(ConditionKind.SpectrumWon, SpectrumAuctionRules.IsUnlocked);
        Check(ConditionKind.AlarmStormCleared, AlarmStormRules.IsUnlocked);
        Check(ConditionKind.PlatformChoices, PlatformRules.IsUnlocked);
        // every other measure counts from the first day; a new kind must be added to the audit's table
        var known = new[] { ConditionKind.SpectrumWon, ConditionKind.AlarmStormCleared, ConditionKind.PlatformChoices };
        Assert.All(Enum.GetValues<ConditionKind>().Except(known), k => Assert.Equal(0, ProgressionAudit.FirstAct(k)));
        Assert.Null(s.ActCap);   // a new game isn't the demo: nothing stops it short of the last act
    }

    /// <summary>The audit isn't blind: break the road five ways (each a mistake ContentDb.Validate lets through) and it names each break.</summary>
    [Theory]
    [InlineData("almanac.json", "alm-bbs", "requires", "[\"alm-hunt\"]", "Almanac pages loop")]   // (a project loop is refused at load: ContentDb.Validate)
    [InlineData("almanac.json", "alm-14k", "act", "3", "proj-modem-bank (act 2) needs page alm-14k")]
    [InlineData("projects.json", "proj-first-mast", "requires", "[{\"kind\":\"alarmStormCleared\",\"value\":1}]", "only counts from act 7")]
    [InlineData("acts.json", "act1-bbs", "exitMilestone", "[{\"kind\":\"projectsDone\",\"value\":8}]", "only 7 can be built")]
    [InlineData("announcements.json", "ann-5g", "date", "\"2024-04-01\"", "gate ann-5g")]
    public void The_audit_finds_a_broken_road(string file, string id, string field, string value, string expect)
    {
        var dir = Path.GetDirectoryName(typeof(TestContent).Assembly.Location)!;
        var root = new DirectoryInfo(dir);
        while (!File.Exists(Path.Combine(root.FullName, "Telo.slnx"))) root = root.Parent!;
        var files = ContentDb.FileNames.ToDictionary(f => f, f => File.ReadAllText(Path.Combine(root.FullName, "game", "content", f)));
        var list = JsonNode.Parse(files[file])!.AsArray();
        list.First(n => n!["id"]!.GetValue<string>() == id)![field] = JsonNode.Parse(value);
        files[file] = list.ToJsonString();
        var problems = ProgressionAudit.Problems(ContentDb.FromJson(files));
        Assert.True(problems.Any(p => p.Contains(expect)), string.Join("\n", problems));
    }
}
