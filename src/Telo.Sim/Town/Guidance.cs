using Telo.Sim.Content;
using Telo.Sim.Net;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>
/// "What should I do next?" — derived from state every time, never scripted, so it can't fall out of step with the rules.
/// Returns the text and (when there is one) the lot the player should go to.
/// </summary>
public static class Guidance
{
    public const string QuietText = "Quiet day. Sleep until something needs you, or read PIP's Almanac.";
    /// <summary>Every quiet line starts so (OJ1: it goes on to name what the day is waiting for).</summary>
    public const string QuietPrefix = "Quiet day.";
    /// <summary>DEMO1: the quiet line once the demo's act is done.</summary>
    public const string DemoDoneText = QuietPrefix + " That's the demo: the card on your desk says what comes next.";
    public const string RingingText = "The Board's ringing: put the callers through at the switchboard.";
    /// <summary>Nothing needs the player right now.</summary>
    /// <summary>The repair work (work.json): its first hire is the lineman (DP5).</summary>
    public const string RepairWork = "repair";
    /// <summary>The lineman is offered on a morning with this many faults open (after a storm), not before.</summary>
    public const int LinemanFaults = 4;
    public static bool IsQuiet(GameState s, ContentDb c) => Next(s, c).Text.StartsWith(QuietPrefix);

    public static (string Text, string? LotId) Next(GameState s, ContentDb c)
    {
        // The first hour: one new thing at a time, each explained once in the line the player is already reading.
        switch (Onboarding.Current(s, c))
        {
            case OnboardingStep.Enquiry when s.MessagesWaiting > 0:
                return ("Play the answering machine in your room.", null);
            case OnboardingStep.Install when s.Modems > 0 && s.Customers.FirstOrDefault(x => x.Live && !x.SocketFitted) is { } firstCust:
                return ($"Install the line at {AtLot(c, firstCust.LotId, firstCust.Name, " house")}.", firstCust.LotId);
            case OnboardingStep.Frame:
                return ("Wire the new line at the switchboard in your room, then throw the test switch.", null);
            case OnboardingStep.OddJob:
                return BestJob(s, c) is { } firstJob
                    ? ($"Odd job: {Telo.Sim.Core.Words.Mid(firstJob.Title)} at {Who(c, firstJob)} (${firstJob.Pay}).", firstJob.LotId)
                    : ("Sleep until morning: someone will ring with an odd job.", null);
            case OnboardingStep.Knock when TownRules.Prospects(s, c).FirstOrDefault(l => s.Day >= TownRules.HouseholdOf(s, l.Id).RetryDay) is { } firstDoor:
                return ($"Knock on a door to find a customer. Try {PeopleRules.At(firstDoor)}.", firstDoor.Id);
        }

        // a booked window, starting soon or on now: they're staying in for you
        if (Plan.AppointmentRules.Today(s).FirstOrDefault(a => s.Minute >= a.Start - 45 && s.Minute < a.End) is { } appt)
            return ($"Booked {Plan.PlanRules.Clock(appt.Start)}-{Plan.PlanRules.Clock(appt.End)}: {appt.Title}.", appt.LotId);

        // the Board's ringing of an evening and it's yours to answer (EV1): a cord into each lit port
        if (EveningBoard.CanPutThrough(s)) return (RingingText, null);

        // FULL4 (Act 8): 2034 Geomagnetic Blackout overrides everything — manual 1983 craft saves the network
        if (FinaleRules.NextBlackoutStep(s) is { } bStep)
            return ($"{BlackoutPrefix} ({FinaleRules.BlackoutStepsDone(s)}/3) {FinaleRules.StepTitle(bStep)}.", null);

        // OJ1: from Act 3 the page that opens the next act comes before anything but work under way
        if (TownRules.SolTakesRepairs(s) && ActRules.EarlyStartEntry(s, c) is { } ahead && s.Archive >= ahead.ArchiveCost)
            return ($"Get ahead: recall \"{ahead.Title}\" in PIP's Almanac ({ahead.ArchiveCost} Archive).", null);

        // a VIP booking: by their day, no bodges, test the line
        if (s.Customers.FirstOrDefault(x => x.Live && x.VipDay is not null && !x.SocketFitted) is { } vip)
            return (s.Modems > 0
                ? $"VIP: connect {vip.Name} by {s.DateOf(vip.VipDay!.Value)}. No bodges, and test the line before you sign."
                : $"VIP: {vip.Name} needs a line by {s.DateOf(vip.VipDay!.Value)}. Buy a modem at the electronics shop first.",
                s.Modems > 0 ? vip.LotId : c.Lots.Values.FirstOrDefault(l => l.Kind == LotKind.Shop)?.Id);

        // a storm (DP5): a whole town cut off first, then the lines by importance (the surgery, the pub, the shop, the farm, homes)
        if (s.Down.Keys.OrderBy(k => k, StringComparer.Ordinal).Select(c.Project).OfType<ProjectDef>().FirstOrDefault() is { } cut)
            return ($"Storm damage: {cut.Reward.RegionName} is cut off. Mend it at {cut.Name} (take the toolbox).", Act.Places.Project(cut.Id));
        // a street fault (FX1): a whole street dead comes before any one house
        if (StreetLine(s, c) is { } street) return street;
        // after the first storm: a lineman takes the house faults (DP5, the repair ladder's first hire)
        if (s.StormsSeen > 0 && s.Faults.Count >= LinemanFaults && c.Work.ContainsKey(RepairWork) && WorkRules.CanUpgrade(s, c, RepairWork) == UpgradeResult.Ok && WorkRules.Next(s, c, RepairWork) is { Hire: { } lineman } fix)
            return ($"Hire {lineman.Name}, a lineman, for the house faults (${fix.Cost}), in the company notebook in your room.", null);
        if (s.StormsSeen > 0 && s.Faults.Count >= LinemanFaults && c.Work.ContainsKey(RepairWork) && WorkRules.CanUpgrade(s, c, RepairWork) == UpgradeResult.NeedsEntry
            && WorkRules.Next(s, c, RepairWork) is { RequiresEntry: { } need, Hire: { } who } && c.Almanac.TryGetValue(need, out var mon)
            && s.Entries.GetValueOrDefault(need) == EntryStatus.Readable && s.Archive >= mon.ArchiveCost)
            return ($"For a lineman ({who.Name}): recall \"{mon.Title}\" in PIP's Almanac ({mon.ArchiveCost} Archive).", null);
        var open = StormRules.ByImportance(s, c).Where(f => !s.Assigned.ContainsKey($"repair:{f.Id}")).ToList();
        // a lineman takes the homes' faults (the surgery, the pub, the shop and the farm are still yours to choose): hand him the ticket
        if (!s.HasDepot && Clock.IsWorkingDay(s.Day) && Clock.Hour(s) < Clock.WorkEndsHour
            && s.StaffMembers.FirstOrDefault(m => m.Does.Contains(TicketKind.Repair)) is { } lm
            && open.Select(f => (f, t: StaffRules.Tickets(s, c).FirstOrDefault(t => t.Key == $"repair:{f.Id}")))
                .FirstOrDefault(x => x.t is not null && StaffRules.CanTake(s, c, lm, x.t) && s.Customers.FirstOrDefault(y => y.Id == x.f.CustomerId) is { } h && StormRules.Rank(c, h) >= 4) is { t: { } give })
            return ($"Take the ticket \"{give.Title}\" from the rail in your room and {HandTo(s, c, lm)}.", null);
        if (open.FirstOrDefault() is { } fault && s.Customers.FirstOrDefault(x => x.Id == fault.CustomerId) is { } faulty)
            return ($"Fault on {OfLot(c, faulty.LotId, faulty.Name)} line. Drive out and fix it (take the toolbox).", faulty.LotId);
        // a job sheet with a complaint (IN3): put it right before it breaks
        if (s.Sheets.FirstOrDefault(x => JobSheets.Open(s, x)) is { } sheet && s.Customers.FirstOrDefault(x => x.Id == sheet.CustomerId) is { Live: true } moaned)
            return ($"Callback at {PeopleRules.WhereAt(c, moaned)}: put right {JobSheets.SpotOf(sheet.Callback!)} before it breaks (take the toolbox).", moaned.LotId);

        // a cable a project brought in (SB2): its tail lies coiled by the frame until it's landed, then its pairs want testing
        if (SwitchRules.ToLand(s, c).FirstOrDefault() is { } tail)
            return ($"The {tail.Name} cable's tail is coiled by the switchboard. Land it: mount its strip, dress the tail in, punch the pairs down.", null);
        if (SwitchRules.Landed(s, c).FirstOrDefault(k => SwitchRules.Stage(s, k) == LandStage.Punched) is { } untested)
            return ($"Test the {untested.Name} pairs with the insulation tester before anyone's jumpered to them.", null);

        // nobody new can be connected until there is room on the frame: a module from Sol's, carried in and fitted
        if (s.Switch.ModuleBoxes > 0) return ("A module of numbers is on the van: fit it on the switchboard's frame.", null);
        if (SwitchRules.Unseated(s).Count > 0 && SwitchRules.Full(s) && SwitchRules.CanBuyModule(s))
            return s.Cash >= SwitchRules.PanelPrice
                ? ($"The switchboard is full. Buy a module of numbers at Sol's (${SwitchRules.PanelPrice}).", c.Lots.Values.FirstOrDefault(l => l.Kind == LotKind.Shop)?.Id)
                : ($"The switchboard is full. A module of numbers is ${SwitchRules.PanelPrice}; you have ${s.Cash}.", BestJob(s, c)?.LotId);

        // NET1: cut over pair-gained lines once their cable is augmented, or relieve a full pillar (pair gain vs augment)
        if (CapacityRules.PendingCutOver(s, c) is { } cutCable)
            return ($"{CutOverPrefix} {cutCable.Name}'s pair-gained lines onto the new copper (take the toolbox).", CapacityRules.PillarPlace(cutCable));
        if (CapacityRules.BlockedCable(s, c) is { } fullCable)
        {
            var aug = CapacityRules.AugmentProject(c, fullCable);
            if (CapacityRules.ShouldAugmentNow(s, c, fullCable) && aug is not null && ProjectLine(s, c, aug) is { } augLine)
                return augLine;
            if (CapacityRules.CanFitPairGain(s, c, fullCable))
            {
                int cap = CapacityRules.PairCapacity(s, fullCable);
                return ($"{PairGainPrefix} {fullCable.Name} pillar is full ({cap}/{cap} pairs): fit a pair gain unit (${CapacityRules.PairGainPrice}, take the toolbox) or augment the cable.", CapacityRules.PillarPlace(fullCable));
            }
            if (aug is not null && ProjectLine(s, c, aug) is { } fallbackAug) return fallbackAug;
        }
        // NET1: exchange port cards by kind (modem bank, ISDN, DSLAM)
        if (CapacityRules.StockedPortCard(s) is { } readyCard)
            return ($"{PortFitPrefix} {CapacityRules.Specs[readyCard].CardName} into the exchange rack beside the switchboard.", null);
        if (CapacityRules.PortShort(s, c) is { } shortKind)
        {
            var sp = CapacityRules.Specs[shortKind];
            if (s.Cash >= sp.CardPrice && c.Lots.Values.FirstOrDefault(l => l.Kind == LotKind.Shop) is { } shopLot && !HomeRules.ShopShut(s, c, shopLot))
                return ($"{PortCardPrefix} {sp.Name} ports are full ({CapacityRules.PortUsed(s, c, shortKind)}/{CapacityRules.PortCapacity(s, c, shortKind)}): buy {CapacityRules.Article(sp.CardName)} at {SolsName(c)} (${sp.CardPrice}).", shopLot.Id);
        }

        // the morning's upgrade calls before going out (DP3): played one at a time, each would send you out and back for the next
        if (s.MessagesWaiting > 0 && s.Calls.Count > 0) return ($"Play the answering machine in your room ({s.MessagesWaiting} waiting).", null);
        // someone is waiting for something they ordered
        // a parcel from the trade catalogue on your step (CAL1): bring it in, it's what an order is waiting for
        if (Stock.OnStep(s).Any()) return (ParcelText, null);
        // a box that won't sync through a loading coil, for a line that has one (FIT1): cut the coil out at its pit first
        if (LineReadings.WantsDeload(s, c) is { } coiled && SwitchRules.PairOf(s, c, coiled) is { } coilPair)
            return ($"{DeloadPrefix} {coiled.Name}'s pair at the {coilPair.Cable.Name} coil pit: broadband won't sync through a loading coil.", null);
        // NET1: an order that wants clean copper (broadband/ISDN/14.4k) on a pair-gained line: augment the cable when affordable
        if (CapacityRules.WantsAugment(s, c) is { } augCable && CapacityRules.AugmentProject(c, augCable) is { } augProj
            && (Build.ProjectRules.Started(s, augProj.Id) || Build.YardRules.Bought(s, augProj.Id) || Build.ProjectRules.CanAffordStart(s, c, augProj))
            && ProjectLine(s, c, augProj) is { } augOrderLine)
            return augOrderLine;
        if (s.Orders.FirstOrDefault(o => c.Products.TryGetValue(o.ProductId, out var op) && Stock.HaveFor(s, c, op)) is { } order
            && s.Customers.FirstOrDefault(x => x.Id == order.CustomerId) is { } buyer && c.Products.TryGetValue(order.ProductId, out var wanted))
            return ($"Order: fit {Telo.Sim.Core.Words.Mid(wanted.Name)} at {AtLot(c, buyer.LotId, buyer.Name)} (${wanted.Price}).", buyer.LotId);
        // an order whose box isn't in the van: off Sol's shelf, or from the trade catalogue by post (CAL1)
        if (BoxNeeded(s, c) is var (box, forWhom))
        {
            long price = Stock.Price(s, c, box);
            // only while Sol's is open: shut, the line moves on to other work rather than wait on his step (as the Yard's does)
            if (box.Store == Store.Sols && s.Cash >= price && c.Lots.Values.FirstOrDefault(l => l.Kind == LotKind.Shop) is { } sols && !HomeRules.ShopShut(s, c, sols))
                return ($"{BuyBoxPrefix} the {Telo.Sim.Core.Words.Mid(box.Name)} for {forWhom}'s order at {SolsName(c)} (${price}).", sols.Id);
            if (box.Store == Store.Post && s.Cash >= price * Stock.Wanted(s, c, box.Id))
                return ($"{PostPrefix} {Stock.Wanted(s, c, box.Id)} {Telo.Sim.Core.Words.Mid(box.Name)} from the trade catalogue on your desk for {forWhom}'s order (${price} each, {box.LeadDays} days by post).", null);
        }

        // the sysop's terminal: callers to let in, uploads to look through, tonight's mail
        if (BoardService.TerminalOpen(s) && !BoardService.Delegated(s, c))
        {
            if (WorkRules.CanUpgrade(s, c, BoardService.WorkId) == UpgradeResult.Ok)
                return ($"Hire a co-sysop to run the Board (${WorkRules.Next(s, c, BoardService.WorkId)!.Cost}), in the company notebook in your room.", null);
            if (BoardService.Waiting(s) is { Count: > 0 } waiting) return ($"Let {waiting.Count} new caller(s) in at the Board's terminal.", null);
            if (BoardService.MailOpen(s) && !BoardService.MailRunToday(s) && Clock.Hour(s) >= 17) return ("Run tonight's mail call at the Board's terminal.", null);
            if (BoardService.NewFiles(s).Count >= 3) return ($"The Board has {BoardService.NewFiles(s).Count} new uploads to look through.", null);
        }

        // somebody to mind the board of an evening (EV1): cheap, and the evenings are yours again
        if (EveningBoard.Who(s, c) == Minder.You && WorkRules.CanUpgrade(s, c, EveningBoard.WorkId) == UpgradeResult.Ok && WorkRules.Next(s, c, EveningBoard.WorkId) is { Hire: { } minder } mind)
            return ($"Hire {minder.Name} to mind the Board in the evenings (${mind.Cost}), in the company notebook in your room.", null);

        // the Board is full of an evening: more lines in
        if (s.LineCards > 0) return ("Fit the line card in the rack beside the switchboard.", null);
        if (s.LastEvening is { GaveUp.Count: >= 2 } eve)
        {
            if (BoardRules.CanAddLine(s))
                return s.Cash >= BoardRules.CardPrice
                    ? ($"The Board was engaged last night ({eve.GaveUp.Count} gave up). Buy a line card at Sol's (${BoardRules.CardPrice}).", c.Lots.Values.FirstOrDefault(l => l.Kind == LotKind.Shop)?.Id)
                    : ($"The Board was engaged last night. A line card is ${BoardRules.CardPrice}; you have ${s.Cash}.", BestJob(s, c)?.LotId);
        }

        bool tech = c.Work.ContainsKey("install") && WorkRules.Current(s, c, "install").Mode != WorkMode.Manual;
        if (!tech && c.Work.ContainsKey("install") && WorkRules.CanUpgrade(s, c, "install") == UpgradeResult.Ok)
            return ($"You can afford a technician (${WorkRules.Next(s, c, "install")!.Cost}). Hire them in the company notebook in your room.", null);
        // the bookkeeper, once the late payers keep more than a little each month and there is money to spare
        if (c.Work.ContainsKey(WorkRules.BillingWork) && s.WorkStage.GetValueOrDefault(WorkRules.BillingWork) == 0 && WorkRules.CanUpgrade(s, c, WorkRules.BillingWork) == UpgradeResult.Ok
            && World.Simulation.MonthUnpaid(s, c) >= BookkeeperAt && WorkRules.Next(s, c, WorkRules.BillingWork) is { } books && s.Cash >= books.Cost + 300)
            return ($"Take on a bookkeeper (${books.Cost}) in the company notebook in your room: she'd chase the ${World.Simulation.MonthUnpaid(s, c)} a month the late payers keep.", null);
        // paper and people: a technician only works on tickets they have been handed (until there is a depot)
        if (!s.HasDepot && Clock.IsWorkingDay(s.Day) && Clock.Hour(s) < Clock.WorkEndsHour
            && s.StaffMembers.FirstOrDefault(m => StaffRules.Tickets(s, c).Any(t => StaffRules.CanTake(s, c, m, t))) is { } idle)
            return ($"Take a job ticket from the rail in your room and {HandTo(s, c, idle)}.", null);
        if (tech && s.PendingInstalls > 0 && s.Modems == 0)
            return s.Cash >= TownRules.ModemPrice
                ? ("Your technician is out of modems. Buy some at the electronics shop.", c.Lots.Values.FirstOrDefault(l => l.Kind == LotKind.Shop)?.Id)
                : ("Your technician is out of modems and you can't afford one. Earn some cash.", BestJob(s, c)?.LotId);

        var needSocket = tech ? null : s.Customers.FirstOrDefault(x => x.Live && !x.Installed && !x.SocketFitted);
        if (needSocket is not null)
            return s.Modems > 0
                ? ($"Install the line at {AtLot(c, needSocket.LotId, needSocket.Name, " house")}.", needSocket.LotId)
                : s.Cash >= TownRules.ModemPrice
                    ? ($"Buy a modem at the electronics shop (${TownRules.ModemPrice}).", c.Lots.Values.FirstOrDefault(l => l.Kind == LotKind.Shop)?.Id)
                    : BestJob(s, c) is { } pj ? ($"You can't afford a modem. Earn cash: {Telo.Sim.Core.Words.Mid(pj.Title)} at {Who(c, pj)} (${pj.Pay}).", pj.LotId)
                    : TownRules.SolTakesRepairs(s) ? ($"You can't afford a modem until the 1st, when about ${Math.Max(0, World.Simulation.MonthBilled(s, c) - World.Simulation.MonthUnpaid(s, c) - World.Simulation.MonthBills(s, c))} comes in.", (string?)null)
                    : ("You can't afford a modem. Sleep and check for odd jobs tomorrow.", (string?)null);

        if (!tech && s.ReadyForFrame > 0) return ($"Wire {s.ReadyForFrame} new line(s) at the switchboard in your room.", null);
        if (s.MessagesWaiting > 0) return ($"Play the answering machine in your room ({s.MessagesWaiting} waiting).", null);
        // hands free: time to build something
        if (tech && c.Premises.Values.FirstOrDefault(p => p.PoleLine is not null && p.Act <= s.ActIndex + 1 && Ledger.LedgerRules.StatusOf(s, p.Id) != PromiseStatus.Served) is { } far)
        {
            var line = Build.LineRules.ProgressOf(s, far.Id);
            return (line.Strung < line.Planted - 1
                ? $"Pole line to {far.Name}: string the span back from the newest pole (cable drum and ladder)."
                : $"Pole line to {far.Name}: plant pole {line.Planted + 1} along the farm road (poles are on the van, ${far.PoleLine!.PoleCost} each).", null);
        }
        // the next thing to build: each project opens the next part of the game (a lane, a village, the dial-up years)
        if (ProjectLine(s, c) is { } build) return build;
        // FULL2 (Act 6): Spectrum Auction vs NezTel — bid once backhaul is built or reply to a rival counter-bid
        if (s.ActIndex >= 6 && SpectrumAuctionRules.WonCount(s) == 0
            && (s.ProjectsDone.Contains("proj-backhaul") || SpectrumAuctionRules.PendingRivalOutbid(s) is not null)
            && SpectrumAuctionRules.NextRecommendedBid(s) is { } specBand)
        {
            long nextBid = SpectrumAuctionRules.NextBidAmount(s, specBand.Id);
            if (DifficultyRules.IsGod(s) || s.Cash >= nextBid + 4_000)
            {
                bool rival = SpectrumAuctionRules.PendingRivalOutbid(s) is not null;
                return ($"{SpectrumPrefix} {(rival ? "NezTel outbid you — raise on" : "bid on")} {specBand.BandLabel} (${nextBid:N0}) at the Town Square auction board or desk fax.", null);
            }
        }
        // FULL3 (Act 7): Halden NOC Alarm Storm, Data Privacy folder, Regulator clipboard visit, NezTel Merger Fax
        if (s.ActIndex >= 7)
        {
            if (AlarmStormRules.HasActiveStorm(s))
                return ($"{AlarmStormPrefix} {s.AlarmStorm.ActiveStorm!.Title} at Halden — trace red LEDs on the 42U Core Rack to isolate the root cause.", null);
            if (s.Platform?.RegulatorVisitPending == true)
                return ($"{PlatformPrefix} Communications Regulator is waiting outside HQ with a clipboard — sign off the privacy inspection.", null);
            if (s.Platform?.Privacy == PrivacyStance.Undecided)
                return ($"{PlatformPrefix} open the Data Privacy folder on your HQ desk (protect subscriber logs or sign the telemetry deal).", null);
            if (s.Platform?.NezFork == NezForkChoice.Undecided)
                return ($"{PlatformPrefix} answer the NezTel Merger Fax on your HQ desk (contest Nadir or merge).", null);
        }
        // FULL4 (Act 8): Exchange 0 reveal & Epilogue after 2034 Blackout is overcome
        if (s.ActIndex >= 8)
        {
            if (FinaleRules.CanOpenExchangeZero(s) && s.Finale?.ExchangeZeroOpened != true)
                return ($"{FinalePrefix} open the weathered 1983 Exchange 0 junction box beside 1 Main Street to read the note inside.", null);
            if (s.Orbit?.SatellitesInSafeMode == true)
                return ($"{FinalePrefix} re-lock orbital relays out of Safe Mode at the Halden Ground Tracking Dish.", null);
        }
        // a town two steps behind (DP6): its upgrade, when the next build isn't ready to work on (the biggest town first)
        if (OldTowns.Offer(s, c) is { } up && ProjectLine(s, c, up) is { } upgrade) return upgrade;
        // the next project is waiting on something you can do: remember a page, lease the depot
        if (Build.ProjectRules.Waiting(s, c) is { } wait)
        {
            if (Build.ProjectRules.PageToRecall(s, c, wait) is { } pg && s.Archive >= pg.ArchiveCost)
                return ($"For {wait.Name}: recall \"{pg.Title}\" in PIP's Almanac ({pg.ArchiveCost} Archive).", null);
            if (wait.RequiresDepot && !s.HasDepot && Work.StaffRules.CanLeaseDepot(s))
                return ($"For {wait.Name}: lease the depot at 1 Main Street (${Work.StaffRules.DepotDeposit} down).", c.Lots.Values.FirstOrDefault(l => l.Kind == LotKind.Depot)?.Id);
        }
        // the Board is still engaged of an evening and only the Almanac can help
        if (s.LastEvening is { GaveUp.Count: >= 2 } && !BoardRules.CanAddLine(s) && s.Entries.GetValueOrDefault(BoardRules.HuntGroupEntry) == EntryStatus.Readable)
            return s.Archive >= (c.Almanac.TryGetValue(BoardRules.HuntGroupEntry, out var hunt) ? hunt.ArchiveCost : 0) && hunt is not null
                ? ($"The Board can't take a fifth line: recall \"{hunt.Title}\" in PIP's Almanac ({hunt.ArchiveCost} Archive).", null)
                : ("The Board can't take a fifth line. PIP's Almanac has a page on hunt groups.", null);
        if (BestJob(s, c) is { } job && (s.Cash < 150 || !TownRules.Prospects(s, c).Any(l => s.Day >= TownRules.HouseholdOf(s, l.Id).RetryDay)))
            return ($"Odd job: {Telo.Sim.Core.Words.Mid(job.Title)} at {Who(c, job)} (${job.Pay}).", job.LotId);
        // this chapter's work is done and the world hasn't caught up: remember the next one early
        if (ActRules.EarlyStartEntry(s, c) is { } page && s.Archive >= page.ArchiveCost)
            return ($"Get ahead: recall \"{page.Title}\" in PIP's Almanac ({page.ArchiveCost} Archive).", null);
        // bookings are thin and you can afford it: one lever
        if (s.AdLevel < BookingRules.MaxAdLevel(s, c) && s.Cash >= 200 && BookingRules.Booked(s, c) * 3 < BookingRules.WeeklyCapacity(s))
            return ($"Bookings are thin. Put up an ad: {BookingRules.Ads[s.AdLevel + 1].Name} (${BookingRules.Ads[s.AdLevel + 1].WeeklyCost} a week), on the board in your room.", null);
        var prospect = TownRules.Prospects(s, c).FirstOrDefault(l => s.Day >= TownRules.HouseholdOf(s, l.Id).RetryDay);
        if (prospect is not null) return ($"Knock on doors to find customers. Try {PeopleRules.At(prospect)}.", prospect.Id);
        if (BestJob(s, c) is { } any) return ($"Odd job: {Telo.Sim.Core.Words.Mid(any.Title)} at {Who(c, any)} (${any.Pay}).", any.LotId);
        return (Quiet(s, c), null);
    }

    /// <summary>
    /// A quiet day says what it is waiting for (OJ1, DEPTH.md R2: the one bottleneck you can see): the next build's crew or lorry,
    /// the money for its parts (and when the month's money comes in), what it still needs, or a town still signing up.
    /// </summary>
    public static string Quiet(GameState s, ContentDb c)
    {
        string When(int day) => day - s.Day <= 1 ? "tomorrow" : day - s.Day < 7 ? Clock.Weekday(day).ToString() : s.DateOf(day).ToString();
        long net = World.Simulation.MonthBilled(s, c) - World.Simulation.MonthUnpaid(s, c) - World.Simulation.MonthBills(s, c);
        string money = net > 0 ? $"about ${net} comes in on the 1st" : "the month's bills take all that comes in";
        if (Build.ProjectRules.Next(s, c) is { } p)
        {
            if (Build.ProjectRules.Started(s, p.Id))
            {
                var prog = Build.ProjectRules.ProgressOf(s, p.Id);
                if (prog.WaitUntil > s.Day && Build.ProjectRules.Step(s, p) is { } st)
                    return $"{QuietPrefix} {p.Name}: {(st.WaitText.Length > 0 ? st.WaitText : "waiting")} until {When(prog.WaitUntil)}.";
            }
            else if (s.Parts.TryGetValue(p.Id, out var order) && order.Lorry && order.ArrivesDay > s.Day)
                return $"{QuietPrefix} The Yard's lorry brings the parts for {p.Name} {(order.ArrivesDay - s.Day <= 1 ? "tomorrow" : "on " + When(order.ArrivesDay))}.";
            else if (!s.Parts.ContainsKey(p.Id) && !Build.ProjectRules.CanAffordStart(s, c, p))
            {
                long keep = Build.ProjectRules.Reserve(s, c, p);
                return s.Cash < p.Cost
                    ? $"{QuietPrefix} Next: {p.Name}, ${p.Cost}. You have ${s.Cash}; {money}."
                    : $"{QuietPrefix} Next: {p.Name}, ${p.Cost}, with a month's bills (${keep}) kept back. You have ${s.Cash}; {money}.";
            }
            else if (Build.YardRules.ShutAllDay(s, c)) return $"{QuietPrefix} The Yard is shut today: the parts for {p.Name} tomorrow.";
        }
        else if (c.Projects.FirstOrDefault(x => !Build.ProjectRules.IsOptional(x) && x.Act <= s.ActIndex && !Build.ProjectRules.Done(s, x.Id)) is { } next && Build.ProjectRules.Locked(s, c, next) is { } why)
            return $"{QuietPrefix} {next.Name} {why}.";
        if (s.ActIndex == 6 && SpectrumAuctionRules.WonCount(s) == 0)
        {
            var leading = SpectrumAuctionRules.ActiveCatalog(s)
                .FirstOrDefault(b => SpectrumAuctionRules.StateOf(s, b.Id) is { Status: SpectrumBlockStatus.Bidding, Leader: "player" });
            if (leading is not null)
                return $"{QuietPrefix} Spectrum auction: your bid leads on {leading.BandLabel} — waiting for NezTel's fax or the Regulator's hammer.";
            if (SpectrumAuctionRules.NextRecommendedBid(s) is { } nextBand)
            {
                long need = SpectrumAuctionRules.NextBidAmount(s, nextBand.Id);
                return $"{QuietPrefix} Spectrum auction: {nextBand.BandLabel} needs ${need:N0}. You have ${s.Cash:N0}; {money}.";
            }
        }
        if (s.ActIndex >= 8 && s.Finale?.SandboxActive == true)
            return $"{QuietPrefix} Open Sandbox (1983–{s.WorldYear}): Exchange 0 is open, your Epilogue dossier is on your desk, and the valley is yours to run.";
        if (c.Projects.FirstOrDefault(x => x.Reward.Region > 0 && Build.ProjectRules.Done(s, x.Id) && s.RegionSigned.GetValueOrDefault(x.Id) < x.Reward.Region) is { } town && town.Reward.RegionName.Length > 0)
            return $"{QuietPrefix} {town.Reward.RegionName} is signing up: {s.RegionSigned.GetValueOrDefault(town.Id)} of {town.Reward.Region} so far.";
        if (s.AtActCap(c)) return DemoDoneText;   // DEMO1: the demo is played out; Act 0 goes on as long as you like
        if (ActRules.EarlyStartEntry(s, c) is { } page)
            return $"{QuietPrefix} \"{page.Title}\" in PIP's Almanac opens what's next: {page.ArchiveCost} Archive, and you have {s.Archive}.";
        return QuietText;
    }

    /// <summary>
    /// The next project, step by step: buy its parts at the Yard, bring the crate (or wait for the lorry), start it, build it (EA2b).
    /// Null while it waits (the concrete, the council, the lorry), so other work comes first.
    /// </summary>
    private static (string Text, string? LotId)? ProjectLine(GameState s, ContentDb c) =>
        Build.ProjectRules.Next(s, c) is { } proj ? ProjectLine(s, c, proj) : null;

    private static (string Text, string? LotId)? ProjectLine(GameState s, ContentDb c, ProjectDef proj)
    {
        if (Build.ProjectRules.Step(s, proj) is not { } pst) return null;
        var site = Act.Places.Project(proj.Id);
        if (Build.ProjectRules.Started(s, proj.Id))
            return Build.ProjectRules.ProgressOf(s, proj.Id).WaitUntil <= s.Day ? ($"Project: {proj.Name}: {Telo.Sim.Core.Words.Mid(pst.Verb)}.", site) : null;
        if (!Build.YardRules.NeedsParts(proj))
            return Build.ProjectRules.CanAffordStart(s, c, proj) ? ($"Project: {proj.Name}: {Telo.Sim.Core.Words.Mid(pst.Verb)} (${proj.Cost} to start).", site) : null;
        if (s.Parts.TryGetValue(proj.Id, out var order))
            return !order.Lorry ? ($"Project: {proj.Name}: take the parts crate from the van to the site.", site)
                : order.ArrivesDay <= s.Day ? ($"Project: {proj.Name}: the Yard's lorry has left the parts on site. Check them and start.", site) : null;
        if (!Build.ProjectRules.CanAffordStart(s, c, proj) || Build.YardRules.ShutAllDay(s, c) || Build.YardRules.Lot(c) is not { } yard) return null;
        return ($"Project: {proj.Name}: buy the parts at {yard.Resident} (${proj.Cost}{(proj.Parts == PartsBy.Lorry ? ", delivered by lorry" : "")}).", yard.Id);
    }

    /// <summary>The best-paid odd job on offer; none from Act 3, when the town takes them to Sol's counter (OJ1).</summary>
    private static OddJob? BestJob(GameState s, ContentDb c) => TownRules.SolTakesRepairs(s) ? null : s.Jobs.OrderByDescending(j => j.Pay).FirstOrDefault();
    /// <summary>Where an odd job is: "Hilde Moss's", "Sol's Electronics".</summary>
    private static string Who(ContentDb c, OddJob j) => c.Lots.TryGetValue(j.LotId, out var l) ? PeopleRules.At(l) : "a neighbour's";
    /// <summary>"hand it to Jory", or, while they are out on a job (where the world shows them), "bring it to Jory at the Achterbergs' house".</summary>
    /// <summary>The late payers' month, in dollars, at which the "what next" line suggests the bookkeeper.</summary>
    public const long BookkeeperAt = 20;

    private static string HandTo(GameState s, ContentDb c, StaffMember m) =>
        StaffRules.Tickets(s, c).FirstOrDefault(t => t.AssignedTo == m.Id && t.LotId is not null) is { } job
            ? $"bring it to {m.Name.Split(' ')[0]} at {AtLot(c, job.LotId, m.Name, " house")}"
            : $"hand it to {m.Name.Split(' ')[0]}";

    private static string AtLot(ContentDb c, string? lotId, string name, string home = "") =>
        lotId is not null && c.Lots.TryGetValue(lotId, out var l) ? PeopleRules.At(l) + (l.Kind == LotKind.House && !l.Business ? home : "") : name + "'s" + home;
    private static string OfLot(ContentDb c, string? lotId, string name) => lotId is not null && c.Lots.TryGetValue(lotId, out var l) ? PeopleRules.Possessive(l) : name + "'s";

    // ---- the catalogue (CAL1) ----
    /// <summary>FIT1: the line that sends you to a coil pit.</summary>
    public const string DeloadPrefix = "Order: de-load";
    /// <summary>FX1: the street fault's lines all start so (the bot answers them by <see cref="StreetFaults.NextPit"/>).</summary>
    public const string StreetPrefix = "Street fault:";
    /// <summary>NET1: pairs and ports guidance prefixes.</summary>
    public const string PairGainPrefix = "Pillar full:", CutOverPrefix = "Cut over:", PortCardPrefix = "Exchange ports:", PortFitPrefix = "Slot the";
    /// <summary>FULL2: Act 6 Spectrum Auction guidance prefix.</summary>
    public const string SpectrumPrefix = "Spectrum auction:";
    /// <summary>FULL3: Act 7 Halden NOC Alarm Storm &amp; Platform decision guidance prefixes.</summary>
    public const string AlarmStormPrefix = "Alarm storm:";
    public const string PlatformPrefix = "Platform:";
    /// <summary>FULL4: Act 8 2034 Blackout &amp; Exchange 0 Finale guidance prefixes.</summary>
    public const string BlackoutPrefix = "2034 BLACKOUT:";
    public const string FinalePrefix = "Exchange 0:";

    /// <summary>The street fault's next move: test at the frame, lift the pit nearest the reading, re-make the joint, prove it.</summary>
    public static (string Text, string? LotId)? StreetLine(GameState s, ContentDb c)
    {
        if (StreetFaults.Open(s) is not { } f || c.Cable(f.CableId) is not { } k) return null;
        if (!f.Tested)
            return ($"{StreetPrefix} {StreetFaults.Count(StreetFaults.Dead(s, c).Count)} homes on the {k.Name} cable are dead. Clip the test set on one of their pairs at the frame in your room.", null);
        if (StreetFaults.NextPit(s, c) is not int t) return null;
        string pit = StreetFaults.PitName(k, t), place = Act.Places.Joint(k.Id, t);
        if (!StreetFaults.Found(s))
            return ($"{StreetPrefix} the frame reads wet {StreetFaults.Km(StreetFaults.Reading(s, c)!.Value.Km)} km out on {k.Name}. Lift the lid of pit {pit} and test each way.", place);
        return f.Remade
            ? ($"{StreetPrefix} test the re-made joint in pit {pit} each way.", place)
            : ($"{StreetPrefix} the joint in pit {pit} is full of water. Re-make it (take the toolbox).", place);
    }
    public const string ParcelText = "A parcel on your step: bring it in.";
    public const string BuyBoxPrefix = "Order: buy";
    public const string PostPrefix = "Order: post for";

    /// <summary>The first order whose box you have to get (not in the van, not in the post), and whose: Sol's shelf has one, or it comes by post.</summary>
    public static (CatalogueItemDef Box, string ForWhom)? BoxNeeded(GameState s, ContentDb c)
    {
        foreach (var o in s.Orders)
            if (c.Products.TryGetValue(o.ProductId, out var p) && Stock.Box(c, p) is { } box && Stock.Wanted(s, c, box.Id) > 0
                && (box.Store == Store.Post || box.Store == Store.Sols && Stock.Count(s, c, box) > 0)
                && s.Customers.FirstOrDefault(x => x.Id == o.CustomerId) is { } who)
                return (box, PeopleRules.Named(c, who));
        return null;
    }

    private static string SolsName(ContentDb c) => c.Lots.Values.FirstOrDefault(l => l.Kind == LotKind.Shop)?.Resident ?? "the electronics shop";
}
