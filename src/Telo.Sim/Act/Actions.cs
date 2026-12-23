using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Ledger;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Minigames.OddJob;
using Telo.Sim.Net;
using Telo.Sim.Plan;
using Telo.Sim.Planet;
using Telo.Sim.Town;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Sim.Act;

/// <summary>
/// One thing an actor could do now. <see cref="Blocked"/> says, in plain words, what is stopping it (null when it can be done).
/// <see cref="Minutes"/> is how long it takes the player; staff and Nez scale it. <see cref="Pace"/> says how it spends time
/// (D63); a trip carries its real <see cref="Seconds"/> and any sailing it <see cref="Jump"/>s.
/// </summary>
public sealed record GameAction(string Id, string Label, int Minutes, string? Blocked, Action Run, ActionScale Scale = ActionScale.Task,
                                Pace Pace = Pace.Lived, double Seconds = 0, int Jump = 0)
{
    public bool Ready => Blocked is null;
}

/// <summary>
/// How an action spends time (D63, Town/DayClock). <see cref="Lived"/>: a few real seconds (its minutes at the old lived rate)
/// and the clock runs as the day clock says. <see cref="Travel"/>: the trip's real seconds, the same. <see cref="Work"/>: held
/// E for a job done in one go (a pole, a project step, a repair at the door): its minutes pass when it's done. <see cref="Step"/>:
/// held E for a step of the job on the clock, and <see cref="Job"/>: starting or handing over that job; the rules move the
/// clock for both. <see cref="Wait"/>: let its minutes go by.
/// </summary>
public enum Pace { Lived, Travel, Work, Step, Job, Wait }

/// <summary>How big an action is: a two-minute clip, a half-day job, or a weeks-long project a crew holds (AGES.md §6).</summary>
public enum ActionScale { Task, Job, Project }

/// <summary>
/// The one question every player, test, member of staff and opponent asks: "what can this actor do now, and what is stopping the rest?"
/// The rules stay where they were (TownRules, SwitchRules, InstallJob…); this is the single list of verbs over them.
/// </summary>
public static class Actions
{
    public static List<GameAction> For(Simulation sim, ActorState a, PlanetGen gen)
    {
        var list = new List<GameAction>();
        var s = sim.State; var c = sim.Content;
        var here = a.Place;
        var onSite = a.OnSite();

        // ---- moving about -------------------------------------------------------------------
        foreach (var place in Destinations(sim, gen).Concat(a.Kit.Values).Append(a.VanAt).Distinct())
        {
            if (place == here) continue;
            var route = Places.RouteOf(gen, c, here, place);
            bool drive = a.Holding == Tools.None && a.VanAt == here && Places.Metres(gen, route) > Places.DriveOverM;
            int min = Places.Minutes(c, route, drive, a.Vehicle);
            // across the water: by the ferry, van and all (EA3b), when it's running
            var by = route.By;
            list.Add(new($"go:{place}", $"{(drive ? "Drive" : "Walk")} to {Name(c, place)}{(by is null ? "" : ", by the ferry")}", min,
                by is null ? null : Ferries.WhyNot(s, gen, by), () =>
            {
                if (drive) a.VanAt = place;
                a.Place = place;
            }, Pace: Pace.Travel, Seconds: Places.Seconds(c, route, drive, a.Vehicle), Jump: by is null ? 0 : Ferries.Minutes(by)));
        }

        // ---- the coil pit (FIT1): cut the loading coil out of a pair and joint it through ---------------
        if (Places.IsPit(here, out var pitCable) && c.Cable(pitCable) is { } loaded && LineReadings.NextToDeload(s, c, loaded) is { } dl)
            list.Add(new($"deload:{dl.Id}", $"Cut the loading coil out of {dl.Name}'s pair", LineReadings.DeloadMinutes, null, () => LineReadings.Deload(s, c, dl)));

        // ---- a joint pit on a cable (FX1): lift the lid and test each way; re-make the wet joint; test it again ----------
        if (Places.IsJoint(here, out var jCable, out int jT) && StreetFaults.Open(s) is { } sf && sf.CableId == jCable && c.Cable(jCable) is { } jk)
        {
            string pit = StreetFaults.PitName(jk, jT);
            if (!sf.Opened.Contains(jT))
                list.Add(new($"fault:open:{jCable}:{jT}", $"Lift the lid of pit {pit} and test each way", StreetFaults.OpenMinutes, null,
                    () => StreetFaults.OpenPit(s, jCable, jT), Pace: Pace.Work));
            else if (jT == sf.Terminal && !sf.Remade)
                list.Add(new("fault:remake", $"{StreetFaults.RemakeVerb(sf.Kind)} in pit {pit}", StreetFaults.RemakeMinutes, StreetFaults.RemakeBlocked(s, onSite),
                    () => StreetFaults.Remake(s, onSite), Pace: Pace.Work));
            else if (jT == sf.Terminal)
                list.Add(new("fault:prove", $"Test the re-made joint in pit {pit} each way", StreetFaults.ProveMinutes, null,
                    () => StreetFaults.Prove(s, c), Pace: Pace.Work));
        }

        // ---- kit: one thing in your hands at a time ---------------------------------------------
        foreach (var t in ActorState.AllKit)
        {
            bool onVan = !a.Kit.ContainsKey(t) && a.Holding != t;
            bool lyingHere = a.Kit.TryGetValue(t, out var at) && at == here;
            if ((onVan && a.VanAt == here && Stocked(sim, t)) || lyingHere)
                list.Add(new($"take:{t}", $"Pick up the {Cargo(t)}", 1, a.Holding != Tools.None ? "your hands are full" : null, () =>
                {
                    a.Kit.Remove(t); a.Holding = t;
                }));
        }
        if (a.Holding is var held and not Tools.None)
        {
            list.Add(new($"put:{held}", $"Put the {Cargo(held)} down here", 1, null, () => { a.Kit[held] = here; a.Holding = Tools.None; }));
            if (a.VanAt == here)
                list.Add(new($"stow:{held}", $"Put the {Cargo(held)} back on the van", 1, null, () => { a.Kit.Remove(held); a.Holding = Tools.None; }));
        }

        list.Add(new("wait", "Wait half an hour", 30, null, () => { }, Pace: Pace.Wait));
        list.Add(new("phone:night", "Text PIP goodnight (ends the day)", 0, Clock.Hour(s) >= 17 || Clock.Hour(s) < 6 ? null : "it's still the working day",
            () => Phone.PhoneRules.SendNight(sim)));
        if (here == Places.Room) Room(sim, a, gen, list, onSite);
        else if (c.Lots.TryGetValue(here, out var lot)) Lot(sim, a, lot, list, onSite);
        else if (Places.IsPole(here, out var pid, out int k) && c.Premises.TryGetValue(pid, out var premise)) Pole(sim, gen, premise, k, list, onSite, a);
        else if (Places.IsProject(here, out var projId) && c.Project(projId) is { } project) Project(sim, a, project, list, onSite);
        return list;
    }

    // ---- a project site ------------------------------------------------------------------------
    private static void Project(Simulation sim, ActorState a, ProjectDef p, List<GameAction> list, Tools onSite)
    {
        var s = sim.State;
        // storm damage at a site that's down (DP5): test, find it and make it good, test
        if (StormRules.Step(s, p) is { } mend)
            list.Add(new("storm:do", $"{mend.Verb} ({s.Down[p.Id].Prog.Click + 1} of {mend.Clicks})", mend.Minutes, StormRules.Blocked(s, p, onSite),
                () => StormRules.Do(s, sim.Content, p, onSite), Pace: Pace.Work));
        // NET1: pillar capacity at this cable's site (pair gain unit when full; cut over after augmentation)
        if (sim.Content.Cables.FirstOrDefault(k => k.Project == p.Id) is { } cable)
        {
            if (CapacityRules.CanFitPairGain(s, sim.Content, cable))
                list.Add(new($"net:pairgain:{cable.Id}", $"Fit a pair gain unit on the {cable.Name} pillar (${CapacityRules.PairGainPrice})", CapacityRules.PairGainMinutes,
                    (onSite & CapacityRules.PairGainNeeds) == CapacityRules.PairGainNeeds ? null : "bring the toolbox from the van",
                    () => CapacityRules.FitPairGain(s, sim.Content, cable, onSite), Pace: Pace.Work));
            if (CapacityRules.NeedsCutOver(s, sim.Content, cable))
                list.Add(new($"net:cutover:{cable.Id}", $"Cut over {cable.Name} onto the new copper pairs", CapacityRules.CutOverMinutes,
                    (onSite & CapacityRules.CutOverNeeds) == CapacityRules.CutOverNeeds ? null : "bring the toolbox from the van",
                    () => CapacityRules.CutOverCable(s, sim.Content, cable, onSite), Pace: Pace.Work));
        }
        if (ProjectRules.Step(s, p) is not { } st) return;
        bool start = !ProjectRules.Started(s, p.Id);
        list.Add(new("project:do", ProjectRules.NextVerb(s, p)!, start ? YardRules.UnloadMinutes : st.Minutes, ProjectRules.Blocked(s, sim.Content, p, onSite), () =>
        {
            bool crate = start && p.Parts == PartsBy.Van;
            if (!ProjectRules.Do(s, sim.Content, p, onSite) || !crate) return;
            // the crate is unloaded here: out of your hands (the next one, if there is one, is still on the van)
            if (a.Holding == Tools.Parts) a.Holding = Tools.None; else a.Kit.Remove(Tools.Parts);
        }, Pace: Pace.Work));
    }

    /// <summary>Do it, if nothing is stopping it. Time is spent as its <see cref="Pace"/> says, unless the presentation lives the time itself.</summary>
    public static bool Perform(Simulation sim, ActorState a, PlanetGen gen, string id, bool advanceClock = true)
    {
        var act = For(sim, a, gen).FirstOrDefault(x => x.Id == id);
        if (act is not { Ready: true }) return false;
        double hold = DayClock.HoldSeconds(sim.State, act.Minutes) + DayClock.AimSeconds;   // judged before the work (tired hands)
        act.Run();
        if (advanceClock) Spend(sim, a, gen, act, hold);
        return true;
    }

    /// <summary>Real seconds a quick action takes: its minutes at the old lived rate (a real second was three game minutes).</summary>
    public static double LivedSeconds(int minutes) => minutes / Places.MinutesPerSecond;

    /// <summary>Count the real seconds and move the clock for an action done (D63): the same rules the game lives by.</summary>
    private static void Spend(Simulation sim, ActorState a, PlanetGen gen, GameAction act, double hold)
    {
        var s = sim.State; var c = sim.Content;
        bool desk = a.Place == Places.Room && DeskThing(act.Id);
        var at = DayClock.Where(s, c, gen, Places.Dir(gen, c, a.Place), atHome: a.Place == Places.Room, atDesk: desk);
        switch (act.Pace)
        {
            case Pace.Travel: sim.Live(act.Seconds, at); if (act.Jump > 0) sim.AdvanceMinutes(act.Jump); break;
            case Pace.Wait: sim.Spent(act.Minutes / Math.Max(DayClock.Cruise, DayClock.Rate(s, c, at))); sim.AdvanceMinutes(act.Minutes); break;
            case Pace.Work: sim.Spent(hold); sim.Worked(act.Minutes); break;
            case Pace.Step: sim.Spent(hold); break;
            case Pace.Job: sim.Spent(LivedSeconds(act.Minutes)); break;
            default: sim.Live(LivedSeconds(act.Minutes), at); break;
        }
    }

    /// <summary>Game minutes of one spell minding the board (EV1): short, so a caller's ten minutes of ringing is never missed.</summary>
    public const int MindMinutes = 5;

    /// <summary>Things at the desk, the Board's terminal and the switchboard: being at them isn't idling at home.</summary>
    private static bool DeskThing(string id) =>
        id.StartsWith("switch:") || id.StartsWith("plan:") || id.StartsWith("board:") || id.StartsWith("invest:") || id.StartsWith("nez:") || id.StartsWith("recall:") || id.StartsWith("ticket:")
        || id.StartsWith("ads:") || id.StartsWith("card:") || id.StartsWith("port:") || id.StartsWith("evening:") || id == "messages";

    /// <summary>Why can't this be done? Null if it can (or if there is no such action here).</summary>
    public static string? WhyNot(Simulation sim, ActorState a, PlanetGen gen, string id) =>
        For(sim, a, gen).FirstOrDefault(x => x.Id == id)?.Blocked;

    // ---- the room: answering machine, switchboard, notebook, bed, rail, rack -------------------
    private static void Room(Simulation sim, ActorState a, PlanetGen gen, List<GameAction> list, Tools onSite)
    {
        var s = sim.State; var c = sim.Content;
        // a street fault (FX1): the test set on one of the dead pairs at the frame says what it is and how far
        if (StreetFaults.Open(s) is { Tested: false })
            list.Add(new("fault:test", "Clip the test set on a dead pair at the frame", StreetFaults.TestMinutes, null, () => StreetFaults.TestAtFrame(s)));
        list.Add(new("messages", s.MessagesWaiting > 0 ? $"Play messages ({s.MessagesWaiting} waiting)" : "No new messages", 2,
            s.MessagesWaiting > 0 ? null : "no messages", () => sim.TakeEnquiry()));

        // the catalogue (CAL1): a parcel on the step to bring in; the trade catalogue's order form, for what comes by post
        if (Stock.OnStep(s).Any())
            list.Add(new("parcel:take", "Bring in the parcel on your step", 2, null, () => Stock.TakeIn(s)));
        foreach (var i in c.Catalogue.Values.Where(i => i.Store == Content.Store.Post && Stock.Sold(s, c, i)).OrderBy(i => i.Id, StringComparer.Ordinal))
        {
            int n = Math.Max(1, Stock.Wanted(s, c, i.Id));
            list.Add(new($"post:{i.Id}", $"Order {n} {i.Name} from the trade catalogue (${Stock.Price(s, c, i) * n})", 3, Stock.CantPost(s, c, i, n),
                () => Stock.Post(s, c, i.Id, n)));
        }

        // the timesheet: evening is for planning tomorrow (D63: one or two jobs, each customer asked to be in)
        if (Onboarding.Reached(s, c, OnboardingStep.Free) && !s.Plans.Any(p => p.Day == s.Day + 1 && p.Who == "player"))
            list.Add(new("plan:tomorrow", "Plan tomorrow on the timesheet", 5, Clock.Hour(s) >= 17 || Clock.Hour(s) < 6 ? null : "plan in the evening, when the day's done",
                () => PlanRules.AutoPlan(s, c, gen, s.Day + 1)));

        // the frame (SB1, SB2): land a cable that's come in, find a pair nobody wrote down, test the number, a spare or a mend for a
        // dead one, a spare pair for a wet one, jumper it, throw the test switch
        foreach (var k in SwitchRules.ToLand(s, c))
        {
            var now = SwitchRules.Stage(s, k)!.Value;
            string step = now switch { LandStage.Coiled => $"Mount the {k.Name} strips on the frame", LandStage.Mounted => $"Dress the {k.Name} cable's tail in", _ => $"Punch the {k.Name} cable's {k.Pairs} pairs down" };
            string cable = k.Id;
            list.Add(new($"switch:land:{cable}", step, SwitchRules.LandMinutes(k, now), null, () => SwitchRules.LandStep(s, c, cable), Pace: Pace.Work));
        }
        foreach (var k in SwitchRules.Landed(s, c).Where(k => SwitchRules.Stage(s, k) == LandStage.Punched))
        {
            string cable = k.Id;
            list.Add(new($"switch:testpairs:{cable}", $"Test the {k.Name} pairs with the insulation tester", SwitchRules.TestPairsMinutes, null, () => SwitchRules.TestPairs(s, c, cable), Pace: Pace.Work));
        }
        if (s.Switch.ModuleBoxes > 0)
            list.Add(new("switch:module", "Fit the module of numbers on the frame", SwitchRules.ModuleFitMinutes,
                (onSite & SwitchRules.ModuleNeeds) == SwitchRules.ModuleNeeds ? null : "the module box is still on the van", () =>
                {
                    SwitchRules.FitModuleBox(s, onSite);
                    if (a.Holding == Tools.ModuleBox) a.Holding = Tools.None; else a.Kit.Remove(Tools.ModuleBox);
                }, Pace: Pace.Work));
        foreach (var p in SwitchRules.Pending(s))
        {
            var cust = s.Customers.First(x => x.Id == p.CustomerId);
            var at = SwitchRules.PairOf(s, c, cust);
            string pair = at is { } pa ? $"{pa.Cable.Code} {pa.Pair}" : "their pair";
            string? notLanded = SwitchRules.CableLanded(s, c, cust) ? null : $"the {at?.Cable.Name} cable isn't landed on the frame yet";
            if (!p.TagRead) list.Add(new($"switch:read:{p.CustomerId}", $"Sweep the {at?.Cable.Name ?? "cable"} strip with the tone probe for {Town.PeopleRules.Whose(c, cust)} pair", 3, notLanded, () => SwitchRules.FindPair(s, p.CustomerId)));
            if (at is { } wet && SwitchRules.KnownWet(s, wet.Cable, wet.Pair) && SwitchRules.SparePair(s, c, wet.Cable) >= 0)
                list.Add(new($"switch:pairchange:{p.CustomerId}", $"Move {Town.PeopleRules.Named(c, cust)} off wet {pair} to a spare pair", SwitchRules.PairChangeMinutes, null,
                    () => SwitchRules.PairChange(s, c, p.CustomerId), Pace: Pace.Work));
            if (p.Jumper < 0)
            {
                if (SwitchRules.KnownGood(s, p.AssignedPort) is null)
                    list.Add(new($"switch:test:{p.AssignedPort}", $"Test No. {p.AssignedPort + 1}", 2, null, () => SwitchRules.TestPort(s, p.AssignedPort)));
                int port = SwitchRules.KnownGood(s, p.AssignedPort) == false
                    ? SwitchRules.SparePorts.Where(i => SwitchRules.OnPort(s, i) is null).DefaultIfEmpty(-1).First() : p.AssignedPort;
                if (port < 0)
                {
                    int dead = p.AssignedPort;
                    list.Add(new($"switch:mend:{dead}", $"Mend No. {dead + 1} (dead, and no spare left)", SwitchRules.MendMinutes, null, () => SwitchRules.Mend(s, dead)));
                }
                string? why = notLanded ?? (!p.TagRead ? "nobody wrote their pair down: sweep the strip with the probe first" : port < 0 ? "their number is dead and no spare is free" : null);
                list.Add(new($"switch:jumper:{p.CustomerId}", $"Jumper {Town.PeopleRules.Named(c, cust)}: {pair} to No. {(port < 0 ? "?" : SwitchRules.NumberName(port))}", 3, why, () => SwitchRules.Jumper(s, p.CustomerId, port)));
            }
            else if (p.JumperPair >= 0 && at is { } off && p.JumperPair != off.Pair)
                list.Add(new($"switch:pull:{p.CustomerId}", $"Pull {Town.PeopleRules.Whose(c, cust)} hurried jumper off {off.Cable.Code} {p.JumperPair}", 1, null, () => SwitchRules.Pull(s, p.CustomerId)));
        }
        if (SwitchRules.Pending(s).Any(p => p.Jumper >= 0))
            list.Add(new("switch:throw", "Throw the test switch", 1, null, () => sim.ThrowSwitch()));
        // the evening at the board (EV1): stand at it while the calls come in; a cord into each lit port, the dead ones pulled first
        if (EveningBoard.CallsToCome(s, c))
            list.Add(new("evening:mind", "Mind the board", MindMinutes, null, () => { }, Pace: Pace.Wait));
        if (EveningBoard.Ringing(s))
            list.Add(new("evening:answer", "Put the callers through", EveningBoard.PlugMinutes * 2,
                EveningBoard.CanPutThrough(s) ? null : "every line's cord is in a call", () => EveningBoard.PutThrough(s)));

        // the notebook: hire help
        foreach (var w in c.Work.Keys)
            if (WorkRules.Next(s, c, w) is { } next)
            {
                var can = WorkRules.CanUpgrade(s, c, w);
                list.Add(new($"invest:{w}", $"{c.Work[w].Name}: {next.Description} (${next.Cost})", 5, can == UpgradeResult.Ok ? null : can.ToString(), () => WorkRules.Upgrade(s, c, w)));
            }

        // the notebook: match NezTel's price cut (DP4), a choice nobody makes for you
        if (Nez.NezMoves.CanMatch(s))
            list.Add(new("nez:match", $"Match NezTel's price in {c.Project(s.Campaign.CutTown!)?.Reward.RegionName}", 2, null, () => Nez.NezMoves.Match(s, c)));

        // FULL2 (Act 6): fax a Spectrum Auction bid from the desk (or bid in person at Town Square)
        if (SpectrumAuctionRules.IsUnlocked(s))
        {
            SpectrumAuctionRules.EnsureOpen(s);
            foreach (var band in SpectrumAuctionRules.ActiveCatalog(s))
            {
                if (!SpectrumAuctionRules.CanBid(s, band.Id)) continue;
                var b = band;
                long amt = SpectrumAuctionRules.NextBidAmount(s, b.Id);
                long needed = DifficultyRules.IsGod(s) ? 0 : Math.Max(0, amt - SpectrumAuctionRules.StateOf(s, b.Id).PlayerEscrow);
                list.Add(new($"spectrum:bid:{b.Id}", $"Fax bid (${amt:N0}) on {b.BandLabel}", 5,
                    s.Cash >= needed ? null : $"need ${needed:N0} cash",
                    () => SpectrumAuctionRules.PlaceBid(s, b.Id)));
            }
        }

        // FULL3 (Act 7): Halden NOC Alarm Storm, Data Privacy folder, Regulator clipboard & NezTel merger fax
        if (PlatformRules.IsUnlocked(s))
        {
            if (AlarmStormRules.HasActiveStorm(s))
            {
                var st = s.AlarmStorm.ActiveStorm!;
                list.Add(new("platform:alarm:clear", $"Isolate {st.Title} root cause on Halden 42U rack", 20,
                    null, () => AlarmStormRules.IsolateAndClear(s, st.RootBoxId)));
            }
            if (s.Platform?.Privacy == PrivacyStance.Undecided)
            {
                list.Add(new("platform:privacy:protect", "Burn Data Broker folder — Zero-Logs Charter", 5,
                    DifficultyRules.IsGod(s) || s.Cash >= PlatformRules.ProtectSetupCost ? null : $"need ${PlatformRules.ProtectSetupCost:N0}",
                    () => PlatformRules.DecidePrivacy(s, PrivacyStance.ProtectCustomers)));
                list.Add(new("platform:privacy:monetise", "Sign subscriber telemetry brokerage deal", 5,
                    null, () => PlatformRules.DecidePrivacy(s, PrivacyStance.MonetiseTelemetry)));
            }
            if (s.Platform?.RegulatorVisitPending == true)
            {
                list.Add(new("platform:regulator", "Sign off Communications Regulator clipboard inspection", 10,
                    null, () => PlatformRules.CompleteRegulatorVisit(s)));
            }
            if (s.Platform?.NezFork == NezForkChoice.Undecided)
            {
                list.Add(new("platform:nez:contest", "Tear up NezTel merger fax — contest Nadir", 5,
                    DifficultyRules.IsGod(s) || s.Cash >= PlatformRules.ContestNadirEntryCost ? null : $"need ${PlatformRules.ContestNadirEntryCost:N0}",
                    () => PlatformRules.DecideNezFork(s, NezForkChoice.ContestNadir)));
                list.Add(new("platform:nez:merge", "Countersign NezTel Joint National Platform merger", 5,
                    null, () => PlatformRules.DecideNezFork(s, NezForkChoice.MergeWithNezTel)));
            }
        }
        // FULL4 (Act 8): 2034 Blackout manual craft steps, Orbital Solar Shield, and Exchange 0 reveal
        if (s.ActIndex >= 8)
        {
            if (FinaleRules.IsBlackoutActive(s))
            {
                if (!FinaleRules.IsStepDone(s, BlackoutStep.RoomSwitchboard))
                    list.Add(new("finale:blackout:switchboard", "Patch 1983 timber switchboard emergency trunk by hand", 15, null,
                        () => FinaleRules.CompleteBlackoutStep(s, c, BlackoutStep.RoomSwitchboard), Pace: Pace.Work));
                if (!FinaleRules.IsStepDone(s, BlackoutStep.StreetCopper))
                    list.Add(new("finale:blackout:copper", "Jumper Main Street bare-copper backup ring", 15, null,
                        () => FinaleRules.CompleteBlackoutStep(s, c, BlackoutStep.StreetCopper), Pace: Pace.Work));
                if (!FinaleRules.IsStepDone(s, BlackoutStep.HaldenBlackStart))
                    list.Add(new("finale:blackout:halden", "Cold-start Halden 42U Core manual breakers", 20, null,
                        () => FinaleRules.CompleteBlackoutStep(s, c, BlackoutStep.HaldenBlackStart), Pace: Pace.Work));
            }
            if (s.Orbit?.GroundDishBuilt == true && !s.Orbit.SolarShieldActive)
            {
                long sc = DifficultyRules.IsGod(s) ? 0 : OrbitRules.SolarShieldCost;
                list.Add(new("finale:orbit:shield", $"Arm Orbital Solar-Storm Safe Mode (${sc:N0})", 10,
                    s.Cash >= sc ? null : $"need ${sc:N0}", () => OrbitRules.EnableSolarShield(s)));
            }
            if (s.Orbit?.SatellitesInSafeMode == true)
            {
                list.Add(new("finale:orbit:recover", "Re-lock orbital relays out of Safe Mode", 10, null,
                    () => OrbitRules.RecoverFromSafeMode(s)));
            }
            if (FinaleRules.CanOpenExchangeZero(s) && s.Finale?.ExchangeZeroOpened != true)
            {
                list.Add(new("finale:exchange0:open", "Unbolt Exchange 0 lid and read the 1983 note", 10, null,
                    () => FinaleRules.OpenExchangeZero(s, c)));
            }
        }

        // tickets go from the rail into a person's hand
        foreach (var m in s.StaffMembers.Where(m => m.Does.Count > 0))
            foreach (var t in StaffRules.Tickets(s, c).Where(t => t.AssignedTo is null && m.Does.Contains(t.Kind)))
                list.Add(new($"ticket:{t.Key}:{m.Id}", $"Hand {m.Name.Split(' ')[0]} the ticket: {t.Title}", 2,
                    s.HasDepot ? "staff collect their own tickets at the depot" : StaffRules.Waits(s, c, t) ?? (StaffRules.CanTake(s, c, m, t) ? null : $"{m.Name.Split(' ')[0]} has a full day already"),
                    () => StaffRules.Assign(s, c, t.Key, m.Id)));

        if (s.LineCards > 0)
            list.Add(new("card:fit", "Slot the line card into the rack", BoardRules.FitMinutes,
                (onSite & BoardRules.FitNeeds) == BoardRules.FitNeeds ? null : "the line card is still on the van", () =>
                {
                    BoardRules.FitCard(s, onSite);
                    if (a.Holding == Tools.LineCard) a.Holding = Tools.None; else a.Kit.Remove(Tools.LineCard);
                }, Pace: Pace.Work));
        // NET1: exchange port cards by kind (modem bank, ISDN, DSLAM)
        foreach (var kind in CapacityRules.ExchangeKinds)
            if (s.PortCardsStock.GetValueOrDefault(kind) > 0)
            {
                var k = kind; var sp = CapacityRules.Specs[k];
                list.Add(new($"port:fit:{k.ToString().ToLowerInvariant()}", $"Slot the {sp.CardName} into the exchange rack", CapacityRules.PortFitMinutes,
                    null, () => CapacityRules.FitPortCard(s, c, k), Pace: Pace.Work));
            }

        // the Board's terminal (number keys in the game)
        if (BoardService.TerminalOpen(s) && !BoardService.Delegated(s, c))
        {
            foreach (var w in BoardService.Waiting(s))
                list.Add(new($"board:letin:{w.Id}", $"Let {w.Name} in on the Board", BoardService.LetInMinutes, null, () => BoardService.LetIn(s, w.Id)));
            if (BoardService.MailOpen(s) && !BoardService.MailRunToday(s))
                list.Add(new("board:mail", "Run tonight's mail call", BoardService.MailSetupMinutes + 20, null, () => BoardService.RunMail(s)));
            foreach (var f in BoardService.NewFiles(s))
                list.Add(new($"board:file:{f.Id}", $"Sort the upload \"{f.Title}\"", BoardService.FileMinutes, null,
                    () => BoardService.Decide(s, f.Id, f.Kind == FileKind.Useful || f.Kind == FileKind.Fun ? FileStatus.Kept : FileStatus.Hidden)));
        }
        // PIP's Almanac: remember the future
        foreach (var e in c.Almanac.Values.Where(e => s.Entries.GetValueOrDefault(e.Id) == EntryStatus.Readable))
            list.Add(new($"recall:{e.Id}", $"Recall \"{e.Title}\" ({e.ArchiveCost} Archive)", 5, s.Archive >= e.ArchiveCost ? null : "not enough Archive",
                () => Almanac.AlmanacRules.Recall(s, c, e.Id)));

        // the ad board: one lever
        if (s.AdLevel < BookingRules.MaxAdLevel(s, c))
            list.Add(new("ads:up", $"Advertise: {BookingRules.Ads[s.AdLevel + 1].Name} (${BookingRules.Ads[s.AdLevel + 1].WeeklyCost} a week)", 2, null, () => BookingRules.SetAds(s, c, s.AdLevel + 1)));
        if (s.AdLevel > 0)
            list.Add(new("ads:down", $"Cancel {BookingRules.Ads[s.AdLevel].Name}", 2, null, () => BookingRules.SetAds(s, c, s.AdLevel - 1)));

        list.Add(new("sleep", Guidance.IsQuiet(s, c) ? "Sleep until something needs you" : "Sleep until morning", 0, null, () =>
        {
            if (Guidance.IsQuiet(s, c)) sim.RestUntilNeeded(); else sim.Sleep();
        }));
    }

    // ---- at someone's door, or inside their house -------------------------------------------
    private static void Lot(Simulation sim, ActorState a, LotDef lot, List<GameAction> list, Tools onSite)
    {
        var s = sim.State; var c = sim.Content;
        bool house = lot.Kind == LotKind.House;

        // work already under way here: an install, or something on the rug
        if (sim.Installs.TryGetValue(lot.Id, out var job)) { InstallSteps(sim, job, list, onSite); return; }
        if (sim.Benches.TryGetValue(lot.Id, out var bench)) { BenchSteps(sim, lot, bench, list, onSite); return; }

        if (lot.Kind == LotKind.Shop)
        {
            string? shut = !a.IgnoreHours && HomeRules.ShopShut(s, c, lot) ? HomeRules.WhyNot(s, c, lot) : null;
            list.Add(new("buy:modem", $"Buy a modem (${TownRules.ModemPrice})", 5,
                shut ?? (Stock.Item(c, Stock.ModemId) is { } modemBox ? Stock.CantBuy(s, c, modemBox) : s.Cash < TownRules.ModemPrice ? $"a modem is ${TownRules.ModemPrice}; you have ${s.Cash}" : null),
                () => TownRules.BuyModem(s, c)));
            // the boxes on his shelf that orders are fitted from (CAL1)
            foreach (var i in c.Catalogue.Values.Where(i => i.Store == Content.Store.Sols && i.Id != Stock.ModemId && Stock.Sold(s, c, i)).OrderBy(i => i.Id, StringComparer.Ordinal))
                list.Add(new($"buy:item:{i.Id}", $"Buy the {Telo.Sim.Core.Words.Mid(i.Name)} off the shelf (${Stock.Price(s, c, i)}, {Stock.Count(s, c, i)} left)", Stock.BuyMinutes,
                    shut ?? Stock.CantBuy(s, c, i), () => Stock.Buy(s, c, i.Id)));
            if (BoardRules.CanAddLine(s))
                list.Add(new("buy:card", $"Buy a line card for the Board (${BoardRules.CardPrice})", 5, shut ?? (s.Cash < BoardRules.CardPrice ? "not enough cash" : null),
                    () => BoardRules.BuyCard(s)));
            if (SwitchRules.CanBuyModule(s))
                list.Add(new("buy:module", $"Buy a module of eight numbers for the frame (${SwitchRules.PanelPrice})", 5, shut ?? (s.Cash < SwitchRules.PanelPrice ? "not enough cash" : null),
                    () => SwitchRules.BuyModule(s)));
            foreach (var kind in CapacityRules.ExchangeKinds)
                if (CapacityRules.CanBuyPortCard(s, c, kind))
                {
                    var k = kind; var sp = CapacityRules.Specs[k];
                    list.Add(new($"buy:port:{k.ToString().ToLowerInvariant()}", $"Buy {CapacityRules.Article(sp.CardName)} (${sp.CardPrice}, +{sp.PortsPerCard} {sp.Name} ports)", 5,
                        shut ?? (s.Cash < sp.CardPrice ? "not enough cash" : null), () => CapacityRules.BuyPortCard(s, c, k)));
                }
        }
        if (lot.Kind == LotKind.Yard)
        {
            // the trade counter: the parts for every project open to you, paid for here (EA2b)
            string? shut = !a.IgnoreHours && YardRules.Shut(s, c, lot) ? YardRules.WhyShut(s) : null;
            foreach (var p in YardRules.ForSale(s, c))
                list.Add(new($"yard:buy:{p.Id}", $"Buy the parts for {p.Name} (${p.Cost}{(p.Parts == PartsBy.Lorry ? ", delivered by lorry" : ", in a crate on the van")})",
                    YardRules.BuyMinutes, shut ?? YardRules.CantBuy(s, c, p), () => YardRules.Buy(s, c, p), Pace: Pace.Work));
            return;
        }
        if (lot.Kind == LotKind.Depot)
        {
            list.Add(new("lease", $"Sign the lease on {lot.Resident} (${StaffRules.DepotDeposit} down)", 10,
                StaffRules.CanLeaseDepot(s) ? null : s.HasDepot ? "already yours" : "not yet: no staff, or not enough cash", () => StaffRules.LeaseDepot(s)));
            return;
        }

        // nobody answers when nobody is in
        string? away = a.IgnoreHours ? null : HomeRules.WhyNot(s, c, lot);
        string? capped = BookingRules.CanStartJob(s, c) ? null : BookingRules.CapReason;

        if (TownRules.FaultAt(s, lot.Id) is { } fault)
        {
            // HO4: listen, follow the line to the part that's wrong, redo it, listen
            list.Add(new($"repair:{fault.Id}", $"Fix the line: {fault.Text}", RepairJob.PlannedMinutes(RepairJob.StageOf(fault)),
                away ?? capped ?? ((onSite & RepairJob.Needs) == RepairJob.Needs ? null : "bring the toolbox from the van"),
                () => { if (sim.RepairByTheBook(lot.Id, fault.Id, onSite)) BookingRules.CountJob(s); }, Pace: Pace.Work));
            return;
        }
        if (JobSheets.CallbackAt(s, lot.Id) is { } sheet)   // IN3: back to put right what the sheet complained of
            list.Add(new($"callback:{sheet.Id}", $"Put right {JobSheets.SpotOf(sheet.Callback!)} (the job sheet's complaint)", sheet.CallbackMinutes,
                away ?? capped ?? ((onSite & JobSheets.Needs) == JobSheets.Needs ? null : "bring the toolbox from the van"),
                () => { if (sim.CallBack(sheet.Id, onSite)) BookingRules.CountJob(s); }, Pace: Pace.Work));
        if (house && OrderRules.OrderAt(s, lot.Id) is { } order && c.Products.TryGetValue(order.ProductId, out var product))
            list.Add(new($"order:{order.Id}", $"Fit the {Telo.Sim.Core.Words.Mid(product.Name)} they ordered", 1, away ?? capped ?? NoBox(s, c, product),
                () => { sim.StartJob(lot.Id, new Bench(OrderRules.NewTask(c, order, s), "order", order.Id)); BookingRules.CountJob(s); }, Pace: Pace.Job));
        if (TownRules.JobAt(s, lot.Id) is { } odd)
            list.Add(house || lot.Kind is LotKind.Shop or LotKind.Farm   // HO4: on Sol's counter or in the farmyard, like a house's rug
                ? new($"oddjob:{odd.Id}", $"{odd.Title} (+${odd.Pay}): {(house ? "they let you in" : "set out for you")}", 1, away ?? capped,
                    () => { if (sim.NewOddJobTask(odd.Id) is { } t) { sim.StartJob(lot.Id, new Bench(t, "job", odd.Id)); BookingRules.CountJob(s); } }, Pace: Pace.Job)
                : new($"oddjob:{odd.Id}", $"{odd.Title} (+${odd.Pay})", odd.Hours * 60, away ?? capped, () => { sim.CompleteJob(odd.Id); BookingRules.CountJob(s); }, Pace: Pace.Work));

        var cust = TownRules.CustomerAt(s, lot.Id);
        if (cust is { SocketFitted: false })
        {
            string? why = away ?? capped ?? CapacityRules.PillarBlocked(s, c, cust) ?? (s.Modems <= 0 ? "you have no modems (Sol's Electronics sells them)" : null);
            if (house) list.Add(new($"install:{cust.Id}", $"Start {Town.PeopleRules.Whose(c, cust)} install", 1, why,
                () => { if (sim.NewInstallJob(cust.Id) is { } j) { sim.StartJob(lot.Id, j); BookingRules.CountJob(s); } }, Pace: Pace.Job));
            else list.Add(new($"socket:{cust.Id}", $"Fit the main socket for {Town.PeopleRules.Named(c, cust)}", TownRules.SocketMinutes, why, () => { if (TownRules.FitSocket(s, cust.Id, c)) BookingRules.CountJob(s); }, Pace: Pace.Work));
        }
        if (cust is null && lot.Premise is null && lot.Kind != LotKind.Shop)
        {
            var h = TownRules.HouseholdOf(s, lot.Id);
            string? why = s.NezLots.Contains(lot.Id) ? "they signed with the national phone monopoly"
                : !Onboarding.CanKnock(s, c) ? "not yet: see one customer through first"
                : s.Day < h.RetryDay ? (h.Status == HouseholdStatus.Declined ? "they said no; try again later" : "nobody home; try tomorrow") : away;
            list.Add(new($"knock:{lot.Id}", $"Knock on {Town.PeopleRules.Possessive(lot)} door", 5, why, () => sim.Knock(lot.Id)));
        }
    }

    private static void InstallSteps(Simulation sim, InstallJob job, List<GameAction> list, Tools onSite)
    {
        // the standard's points (IN1): open once their stage is begun, until sign-off; listed first, as a careful hand does them
        for (int i = 0; i < InstallJob.Standard.Count; i++)
        {
            if (!job.StandardOpen(i)) continue;
            var p = InstallJob.Standard[i];
            int at = i;
            var lack = p.Needs & ~onSite;
            list.Add(new($"install:std:{p.Id}", p.Verb, p.Minutes, lack == Tools.None ? null : $"you need the {Names(lack)} here",
                () => { job.DoStandard(at, onSite); sim.RecordInstall(job); }, Pace: Pace.Step));
        }
        if (job.NextStep is { } step)
        {
            var missing = job.Missing(step, onSite);
            list.Add(new($"install:do:{step}", $"{job.VerbFor(step)} ({job.Progress(step) + 1} of {job.Clicks(step)})", job.MinutesFor(step),
                missing == Tools.None ? null : $"you need the {Names(missing)} here", () =>
                {
                    // a termination: the bot aims at the seat with a person's hand (IN2); tired, it misses now and then
                    if (job.TerminationNext(step)) job.Terminate(step, sim.SteadyHand(), SleepRules.Level(sim.State), onSite: onSite);
                    else job.Do(step, onSite);
                    sim.RecordInstall(job);
                }, Pace: Pace.Step));
            return;
        }
        if (!job.Tested || job.KnownFault is not null)
            list.Add(new("install:test", "Lift the handset and listen for dial tone", InstallJob.TestMinutes, null, () => { job.Test(); sim.RecordInstall(job); }, Pace: Pace.Step));
        if (job.Tested && job.KnownFault is null)
        {
            var signCust = sim.State.Customers.FirstOrDefault(x => x.Id == job.CustomerId);
            string? signBlocked = sim.State.Modems <= 0
                ? "no boxed modem left in stock: buy one at the electronics shop"
                : signCust is not null ? Net.CapacityRules.PillarBlocked(sim.State, sim.Content, signCust) : null;
            list.Add(new("install:sign", "Sign the job sheet", 2, signBlocked, () =>
            {
                // already connected by someone else while we were away (or they left): the job sheet is void
                bool moot = sim.State.Customers.FirstOrDefault(x => x.Id == job.CustomerId) is not { Live: true, SocketFitted: false };
                if (moot || sim.ApplyInstallOutcome(job.Evaluate())) foreach (var k in sim.Installs.Where(x => x.Value == job).Select(x => x.Key).ToList()) sim.Installs.Remove(k);
            }, Pace: Pace.Job));
        }
    }

    private static void BenchSteps(Simulation sim, LotDef lot, Bench bench, List<GameAction> list, Tools onSite)
    {
        var t = bench.Task;
        if (!t.Done)
        {
            var d = t.Next!;
            var missing = t.Missing(onSite);
            list.Add(new("bench:do", $"{d.Verb} ({t.NextProgress + 1} of {d.Clicks})", t.MinutesFor(d), missing == Tools.None ? null : $"you need the {Names(missing)} here",
                () => { t.Do(onSite); sim.JobStep(lot.Id); }, Pace: Pace.Step));
            list.Add(new("bench:thump", "Give it a thump and call it done", OddJobTask.BodgeMinutes, null, () => { t.Bodge(); sim.JobStep(lot.Id); }, Pace: Pace.Step));
            return;
        }
        list.Add(new("bench:handback", $"Hand it back to {Telo.Sim.Town.PeopleRules.NameOf(lot)}", 2, null, () =>
        {
            if (bench.Kind == "order") sim.CompleteOrder(bench.RefId, t.Bodged);
            else sim.CompleteJob(bench.RefId, t.Bodged);
            sim.Benches.Remove(lot.Id);
        }, Pace: Pace.Job));
    }

    /// <summary>Why an order can't be fitted yet: its box isn't in the van (CAL1). Null when it is.</summary>
    public static string? NoBox(GameState s, ContentDb c, ProductDef p) =>
        Stock.HaveFor(s, c, p) || Stock.Box(c, p) is not { } b ? null
        : $"no {Telo.Sim.Core.Words.Mid(b.Name)} in the van ({(b.Store == Content.Store.Post ? "it comes by post" : "Sol's sells them")})";

    // ---- a pole site along a road -------------------------------------------------------------
    private static void Pole(Simulation sim, PlanetGen gen, PremiseDef p, int k, List<GameAction> list, Tools onSite, ActorState a)
    {
        var s = sim.State;
        var line = LineRules.ProgressOf(s, p.Id);
        if (k == line.Planted && LineRules.CanPlant(s, gen, p))
            list.Add(new("pole:plant", $"Plant pole {k + 1} (${p.PoleLine!.PoleCost})", LineRules.PlantMinutes,
                s.Cash < p.PoleLine.PoleCost ? "not enough cash for a pole" : (onSite & LineRules.PlantNeeds) == LineRules.PlantNeeds ? null : "bring a pole from the van",
                () =>
                {
                    if (!LineRules.Plant(s, gen, p, onSite)) return;
                    if (a.Holding == Tools.Pole) a.Holding = Tools.None; else a.Kit.Remove(Tools.Pole); // the next pole is on the rack
                }, Pace: Pace.Work));
        if (k == LineRules.StringSite(line.Strung, LineRules.PoleSites(gen, p).Count) && LineRules.CanString(s, gen, p))
            list.Add(new("pole:string", $"String span {k + 1}", LineRules.StringMinutes,
                (onSite & LineRules.StringNeeds) == LineRules.StringNeeds ? null : $"you need the {Names(LineRules.StringNeeds & ~onSite)} here",
                () => LineRules.String(s, sim.Content, gen, p, onSite), Pace: Pace.Work));
    }

    // ---- helpers ---------------------------------------------------------------------------------
    /// <summary>Places worth going to now: home, every building, and the next pole sites of any line being built.</summary>
    public static IEnumerable<string> Destinations(Simulation sim, PlanetGen gen)
    {
        yield return Places.Room;
        foreach (var id in sim.Content.Lots.Keys) yield return id;
        foreach (var p in sim.Content.Premises.Values.Where(p => p.PoleLine is not null))
        {
            int n = LineRules.PoleSites(gen, p).Count;
            if (n == 0) continue;
            var line = LineRules.ProgressOf(sim.State, p.Id);
            if (line.Planted < n) yield return Places.Pole(p.Id, line.Planted);
            if (LineRules.CanString(sim.State, gen, p)) yield return Places.Pole(p.Id, LineRules.StringSite(line.Strung, n));
        }
        foreach (var p in sim.Content.Projects.Where(p => ProjectRules.Available(sim.State, sim.Content, p) || StormRules.IsDown(sim.State, p.Id))) yield return Places.Project(p.Id);
        foreach (var k in sim.Content.Cables.Where(k => SwitchRules.Arrived(sim.State, k) && (CapacityRules.IsFull(sim.State, sim.Content, k) || CapacityRules.NeedsCutOver(sim.State, sim.Content, k))))
            yield return CapacityRules.PillarPlace(k);
        foreach (var k in sim.Content.Cables.Where(k => k.Loaded && LineReadings.NextToDeload(sim.State, sim.Content, k) is not null)) yield return Places.Pit(k.Id);
        if (StreetFaults.CableOf(sim.State, sim.Content) is { } wet)
            for (int t = 0; t < StreetFaults.Terminals(wet); t++) yield return Places.Joint(wet.Id, t);
    }

    /// <summary>The boxed modem and line cards are only on the van while there is stock for them.</summary>
    private static bool Stocked(Simulation sim, Tools t) => t switch
    {
        Tools.ModemBox => sim.State.Modems - sim.Installs.Values.Count(j => j.IsDone(InstallStep.Modem)) > 0,
        Tools.LineCard => sim.State.LineCards > 0,
        Tools.ModuleBox => sim.State.Switch.ModuleBoxes > 0,
        Tools.Parts => YardRules.OnVan(sim.State) > 0,
        _ => true,
    };

    public static string Name(ContentDb c, string place) =>
        place == Places.Room ? "your room" : c.Lots.TryGetValue(place, out var l) ? PeopleRules.At(l) : Places.IsPole(place, out var pid, out int k) ? $"pole site {k + 1}"
        : Places.IsProject(place, out var proj) && c.Project(proj) is { } pd ? pd.Name
        : Places.IsPit(place, out var cid) && c.Cable(cid) is { } kc ? $"the {kc.Name} coil pit"
        : Places.IsJoint(place, out var jc, out int jt) && c.Cable(jc) is { } jk ? $"pit {StreetFaults.PitName(jk, jt)}" : place;

    public static string Cargo(Tools t) => t switch
    {
        Tools.CableDrum => "cable drum", Tools.Ladder => "ladder", Tools.Toolbox => "toolbox", Tools.ModemBox => "boxed modem", Tools.Pole => "pole", Tools.LineCard => "line card",
        Tools.Parts => "parts crate", Tools.ModuleBox => "module box", _ => "kit",
    };

    public static string Names(Tools set) => string.Join(" and ", ActorState.AllKit.Where(t => (set & t) != 0).Select(Cargo));
}

/// <summary>Something on the rug in a customer's front room: an odd job or a catalogue order, worked step by step.</summary>
public sealed record Bench(OddJobTask Task, string Kind, string RefId);
