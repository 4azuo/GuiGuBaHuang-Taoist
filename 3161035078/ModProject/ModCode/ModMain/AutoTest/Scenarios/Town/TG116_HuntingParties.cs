using System;
using System.Collections.Generic;
using System.Linq;
using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-116 (WantedEvent.Party, 6.6.2): anonymous bounties (the fee x2, the name hidden); a bounty of 10 x the least reward
    /// taken by a party (PartySize), the reward split by fame; an NPC target with a spirit sense of level 3 strikes first; the
    /// player who knows its takers ("Who hunts me") is told when one takes a bounty on it and pays it off; the hire of a
    /// famous hunter on the player's bounty (the window, the fee, taken at once); the page "Who hunts me"; a stale location;
    /// the party queued to join an ambush; an anonymous bounty paid in full; a hunter commissioned directly; the board's job
    /// for a famous player; a hunter of the player's companion (the player asked, pays it off); Sense Domain feels a follower. Bounties, money, fames, senses and the intelligence restored.
    /// </summary>
    public class TG116_HuntingParties : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-116";

        private static WantedEvent W => WantedEvent.Instance;

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            MapBuildTown town = null;
            WorldUnitBase master = null, poster = null, weak = null;
            List<WorldUnitBase> here = null;
            List<string> keep = null;
            Dictionary<string, int> fame = null, money = null, claims = null;
            List<WantedEvent.BloodDebt> debts = null;
            Dictionary<string, WantedEvent.SeenRecord> seen = null;
            var senses = new Dictionary<string, long>();
            var intelMonth = -1;
            WorldUnitBase hiredMate = null;
            var jobsOn = true;
            WantedEvent.Bounty party = null;
            void Sense(WorldUnitBase u, long exp)
            {
                var d = SpiritSenseEvent.Get(u, true);
                if (!senses.ContainsKey(u.GetUnitId())) senses[u.GetUnitId()] = d.Exp;
                d.Exp = exp;
            }
            return new Scenario { Id = "TG-116", Feature = "WantedEvent", Title = "Hunting parties, striking first, the hire, anonymous bounties, who hunts me", Overlay = false }
                .Step("town", c =>
                {
                    if (!c.Assert(W != null && !WantedEvent.Disabled, "WantedEvent on")) return;
                    if (!TravelTo(c, FindTown(t => Has(t, MapBuildSubType.TownBounty) && MapBuildPropertyEvent.GetTownMaster(t) != null && !MapBuildPropertyEvent.GetTownMaster(t).IsPlayer()
                        && Npcs.Count(x => x.GetMapBuild<MapBuildTown>()?.buildData.id == t.buildData.id) >= 6))) return;
                    town = BagTown(c);
                    master = MapBuildPropertyEvent.GetTownMaster(town);
                    keep = W.Bounties.Select(x => x.Id).ToList();
                    fame = new Dictionary<string, int>(W.HunterFame);
                    claims = new Dictionary<string, int>(W.LastClaim);
                    debts = W.BloodDebts.ToList();
                    seen = new Dictionary<string, WantedEvent.SeenRecord>(W.Seen);
                    intelMonth = W.HuntersIntelMonth;
                    here = Npcs.Where(x => x.GetMapBuild<MapBuildTown>()?.buildData.id == town.buildData.id && x.GetUnitId() != master.GetUnitId() && !HirePeopleEvent.IsHired(x)).OrderBy(x => x.GetGradeLvl()).ToList();
                    money = Npcs.Where(x => x.GetMapBuild<MapBuildTown>()?.buildData.id == town.buildData.id).Concat(new[] { master, Player }).GroupBy(x => x.GetUnitId()).ToDictionary(x => x.Key, x => x.First().GetUnitMoney());
                    weak = here.FirstOrDefault();
                    poster = here.Skip(1).FirstOrDefault(x => !ClanElderEvent.BadNature(x));
                    c.Assert(weak != null && poster != null, $"{here.Count} cultivators in {town.name}; target {weak?.GetName()}, poster {poster?.GetName()}");
                    MapBuildPropertyEvent.AddBuildProperty(town, WantedEvent.MinReward(Player) * 50);
                    Player.AddUnitMoney(WantedEvent.MinReward(Player) * 20);
                    WantedEvent.TestRoll = 99f; // no NPC strikes first by chance
                })
                .Step("anonymous", c =>
                {
                    if (weak == null) return;
                    var reward = WantedEvent.MinReward(weak);
                    poster.AddUnitMoney(WantedEvent.AnonymousCost(reward, 12) * 3);
                    var pm = poster.GetUnitMoney();
                    c.AssertEqual(null, W.Post(town, poster, weak, reward, true, 12, true), $"{poster.GetName()} posts anonymously on {weak.GetName()}");
                    c.AssertEqual(pm - reward - 2 * WantedEvent.Fee(reward, 12), poster.GetUnitMoney(), "the whole reward now and the fee twice");
                    var b = WantedEvent.On(weak).First(x => x.PosterId == poster.GetUnitId());
                    c.Assert(b.Paid == b.Reward && b.Owed == 0, $"nothing owed after the kill (paid {b.Paid:#,##0} of {b.Reward:#,##0}): the name never comes out");
                    c.Assert(b.Anonymous && WantedEvent.PosterName(b) == GameTool.LS("wanted_anonymous"), $"the poster shown as '{WantedEvent.PosterName(b)}'");
                    c.Assert(!TaoistLogEvent.Instance.Entries.Last().RenderText().Contains(poster.GetName()), $"log: {TaoistLogEvent.Instance.Entries.Last().RenderText()}");
                    b.PosterId = Player.GetUnitId();
                    c.AssertEqual(Player.GetName(), WantedEvent.PosterName(b), "the player sees its own name");
                    b.PosterId = poster.GetUnitId();
                    W.Refund(b, "log_wanted_cancel");
                })
                .Step("party", c =>
                {
                    if (weak == null) return;
                    var reward = WantedEvent.MinReward(weak) * 10;
                    c.AssertEqual(null, W.Post(town, master, weak, reward), $"{master.GetName()} posts {reward:#,##0} (10 x) on {weak.GetName()}");
                    party = WantedEvent.On(weak).First(x => x.PosterId == master.GetUnitId());
                    var pool = WantedEvent.Candidates(party);
                    var taker = WantedEvent.TryAccept(party, -1);
                    if (taker == null) { c.Skip($"nobody of {town.name} takes it ({pool.Count} willing)"); return; }
                    var size = System.Math.Min(HunterRules.PartySize(reward, WantedEvent.MinReward(weak)), pool.Count);
                    c.AssertEqual(size, WantedEvent.PartyOf(party).Count + 1, $"a party of {size} ({pool.Count} willing): {taker.GetName()} + {string.Join(", ", WantedEvent.PartyOf(party).Select(x => x.GetName()))}");
                    // the split by fame
                    var members = WantedEvent.PartyOf(party);
                    if (members.Count == 0) return;
                    W.HunterFame[taker.GetUnitId()] = 300;
                    foreach (var m in members) W.HunterFame.Remove(m.GetUnitId());
                    var all = new[] { taker }.Concat(members).ToList();
                    var before = all.Select(x => x.GetUnitMoney()).ToList();
                    var shares = HunterRules.Shares(party.Held, all.Select(WantedEvent.FameOf).ToArray());
                    W.Claim(party, taker, members);
                    for (var i = 0; i < all.Count; i++)
                        c.AssertEqual(before[i] + shares[i], all[i].GetUnitMoney(), $"{all[i].GetName()} gets {shares[i]:#,##0}");
                    c.Assert(shares[0] > shares[1], "the famous taker gets the bigger share");
                    c.Assert(members.All(x => WantedEvent.FameOf(x) > 0), "every member gains the fame of the kill");
                })
                .Step("an NPC strikes first", c =>
                {
                    if (weak == null) return;
                    var hunter = here.LastOrDefault(x => x.GetUnitId() != weak.GetUnitId() && x.GetUnitId() != poster.GetUnitId());
                    var b = new WantedEvent.Bounty { TownId = town.buildData.id, TargetId = weak.GetUnitId(), PosterId = Player.GetUnitId(), Reward = WantedEvent.MinReward(weak), TrackerId = hunter.GetUnitId() };
                    W.Bounties.Add(b);
                    Sense(weak, SpiritSenseEvent.LEVELS[0]);
                    c.Assert(!W.NpcStrikesFirst(b, weak, hunter, 0f, 0f), "a sense of level 1: never");
                    Sense(weak, SpiritSenseEvent.LEVELS[2]);
                    c.Assert(!W.NpcStrikesFirst(b, weak, hunter, 99f, 0f), "level 3, a roll of 99: not this time");
                    var won = 100.0 * ClanEvent.WinChance(UnitPowerCalHelper.CalWUnitBattlePower(weak), UnitPowerCalHelper.CalWUnitBattlePower(hunter)) > 0;
                    c.Assert(W.NpcStrikesFirst(b, weak, hunter, 0f, 0f), $"level 3, a roll of 0: {weak.GetName()} strikes at {hunter.GetName()}");
                    if (won) c.Assert(!b.Taken && b.Refused.Contains(hunter.GetUnitId()), "won: the hunter drops it for good");
                    else c.Assert(b.Taken && b.Spotted, "lost: the hunter keeps it, the target spotted");
                    W.Bounties.Remove(b);
                })
                .Step("the player strikes first", c =>
                {
                    if (master == null) return;
                    W.HuntersIntelMonth = GameHelper.GetGameTotalMonth();
                    c.Assert(WantedEvent.KnowsTakers(), "'Who hunts me' bought: the player knows its takers");
                    var b = new WantedEvent.Bounty { TownId = town.buildData.id, TargetId = Player.GetUnitId(), PosterId = master.GetUnitId(), Reward = WantedEvent.MinReward(Player), PostedMonth = GameHelper.GetGameTotalMonth() };
                    W.Bounties.Add(b);
                    var hunter = WantedEvent.TryAccept(b, -1) ?? here.Last();
                    if (!b.Taken) { b.TrackerId = hunter.GetUnitId(); W.AskStrikeFirst(b, hunter); }
                    party = b;
                    c.Info($"{hunter.GetName()} takes the bounty on the player");
                }, 1500)
                .Step("strike drama", c =>
                {
                    var b = party;
                    if (b == null || !b.OnPlayer) return;
                    c.Assert(DismissDramas() > 0, "a drama: strike first / pay / ignore");
                    var hunter = WantedEvent.Unit(b.TrackerId);
                    var pm = Player.GetUnitMoney();
                    var hm = hunter.GetUnitMoney();
                    W.OnStrikeChoice(b, hunter, 1);
                    var pay = (int)HunterRules.DropPrice(b.Reward);
                    c.AssertEqual(pm - pay, Player.GetUnitMoney(), $"paid {pay:#,##0} (1.2 x the reward)");
                    c.AssertEqual(hm + pay, hunter.GetUnitMoney(), "to the hunter");
                    c.Assert(!b.Taken && b.Refused.Contains(hunter.GetUnitId()), "it drops the bounty and never takes it again");
                    c.Assert(!WantedEvent.Candidates(b).Any(x => x.GetUnitId() == hunter.GetUnitId()), "not a candidate any more");
                })
                .Step("who hunts me", c =>
                {
                    var lines = W.HuntersLines();
                    c.Assert(lines.Any(x => x.Contains(town.name)), $"the page lists the bounty on the player: {lines.FirstOrDefault()}");
                    W.OpenHuntersPage();
                }, 1500)
                .Step("page shown", c =>
                {
                    c.Assert(TaoistWindows.MineOpen(true), "the page 'Who hunts me' is open");
                    TaoistWindows.CloseMine(true);
                    W.Bounties.Remove(party);
                }, 1000)
                .Step("hire", c =>
                {
                    if (weak == null) return;
                    var reward = WantedEvent.MinReward(weak) * 2;
                    Player.AddUnitMoney(reward * 10);
                    // the bounty of the party step when nobody took it
                    foreach (var x in W.Bounties.Where(x => !keep.Contains(x.Id) && x.TargetId == weak.GetUnitId()).ToList()) W.Bounties.Remove(x);
                    c.AssertEqual(null, W.Post(town, Player, weak, reward, WantedEvent.IsTownFunded(town, Player) == false, 12), $"the player posts {reward:#,##0} on {weak.GetName()}");
                    var b = WantedEvent.On(weak).First(x => x.PosterId == Player.GetUnitId());
                    var famed = here.LastOrDefault(x => x.GetUnitId() != weak.GetUnitId() && ClanEvent.WillingToHunt(x, weak, WantedEvent.HUNTER_WILLING_INTIM));
                    if (famed == null) { c.Skip("nobody willing"); return; }
                    W.HunterFame[famed.GetUnitId()] = 900;
                    var list = WantedEvent.HireCandidates(b);
                    c.Assert(list.Any(x => x.GetUnitId() == famed.GetUnitId()), $"{famed.GetName()} (Famed Hunter) for hire: {list.Count} hunter(s)");
                    party = b;
                    W.OpenHireList(b);
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(famed, false);
                }, 1500)
                .Step("hire window", c =>
                {
                    var b = party;
                    if (b == null || b.OnPlayer) return;
                    var info = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
                    var famed = info?.unit;
                    if (!c.Assert(famed != null, "the NPC info of the hunter")) return;
                    var price = WantedEvent.HirePriceOf(b, famed);
                    c.AssertEqual(HunterRules.HirePrice(b.Reward, 3), price, $"the fee of a Famed Hunter: {price:#,##0}");
                    c.Assert(FindTexts(info, string.Format(GameTool.LS("wanted_hire_btn"), price)).Any(), "the Hire button with its fee");
                    CloseAll(UIType.NPCInfo, UIType.NPCSearch);
                    var pm = Player.GetUnitMoney();
                    c.Assert(W.Hire(b, famed), "hired");
                    c.AssertEqual(pm - (int)price, Player.GetUnitMoney(), "the fee paid");
                    c.AssertEqual(famed.GetUnitId(), b.TrackerId, "the bounty taken by the hunter at once");
                    c.Assert(!W.Hire(b, famed), "a taken bounty is not hired twice");
                }, 1000)
                .Step("commission", c =>
                {
                    // a hunter met anywhere: commissioned directly on the player's open bounty, the fee by rank (the board's takers get nothing more)
                    if (weak == null) return;
                    var b = WantedEvent.On(weak).FirstOrDefault(x => x.PosterId == Player.GetUnitId());
                    if (b == null) { c.Skip("no bounty of the player"); return; }
                    var h = here.FirstOrDefault(x => x.GetUnitId() != weak.GetUnitId() && x.GetUnitId() != b.TrackerId && ClanEvent.WillingToHunt(x, weak, WantedEvent.HUNTER_WILLING_INTIM));
                    if (h == null) { c.Skip("nobody else willing"); return; }
                    b.TrackerId = null;
                    W.HunterFame[h.GetUnitId()] = 120; // Hunter (rank 1)
                    c.Assert(WantedEvent.CanHireFor(b, h), $"{h.GetName()} can be commissioned on {weak.GetName()}");
                    c.AssertEqual(HunterRules.HirePrice(b.Reward, 1), WantedEvent.HirePriceOf(b, h), "a Hunter's fee: reward x 2/4");
                    W.Commission(h);
                    c.Assert(DismissDramas() > 0, "the drama of the commission");
                    var pm = Player.GetUnitMoney();
                    c.Assert(W.Hire(b, h), "commissioned");
                    c.AssertEqual(pm - (int)HunterRules.HirePrice(b.Reward, 1), Player.GetUnitMoney(), "the fee paid");
                    c.Assert(!WantedEvent.CanHireFor(b, weak), "the target is never its own hunter");
                }, 1500)
                .Step("the board has a job for you", c =>
                {
                    // a poster of the player's town that found no hunter on the board for a month commissions a Famed Hunter standing there
                    if (weak == null) return;
                    foreach (var x in W.Bounties.Where(x => !keep.Contains(x.Id)).ToList()) W.Bounties.Remove(x);
                    var reward = WantedEvent.MinReward(weak) * 3;
                    c.AssertEqual(null, W.Post(town, master, weak, reward), $"{master.GetName()} posts {reward:#,##0} on {weak.GetName()}");
                    var b = WantedEvent.On(weak).First(x => x.PosterId == master.GetUnitId());
                    W.HunterFame[Player.GetUnitId()] = 900; // Famed Hunter
                    jobsOn = W.AcceptJobs;
                    W.AcceptJobs = true;
                    c.Assert(W.BoardJobFor(Player) == null, "posted this month: the board may still find a hunter, no commission");
                    b.PostedMonth -= WantedEvent.JOB_WAIT_MONTHS;
                    W.AcceptJobs = false;
                    c.Assert(W.OfferBoardJob() == null, "commissions OFF: no offer");
                    W.AcceptJobs = true;
                    c.Assert(W.OfferBoardJob() == b, $"in {town.name}: {master.GetName()} offers {b.Target?.GetName()} ({b.Reward:#,##0})");
                    c.Assert(DismissDramas() > 0, "the drama of the commission");
                    c.Assert(W.OfferBoardJob() == null, "offered once");
                    // turned down: two in a row free, the third costs 2 % of the hunter fame; a commission taken ends the row
                    var (refusals0, refusalMonth0) = (W.JobRefusals, W.JobRefusalMonth);
                    W.JobRefusals = 0; W.JobRefusalMonth = -1;
                    c.AssertEqual(0, W.RefuseBoardJob(), "the first refusal: free");
                    c.AssertEqual(0, W.RefuseBoardJob(), "the second in a row: free");
                    c.AssertEqual(HunterRules.RefusalFameLoss(900, 3), W.RefuseBoardJob(), "the third in a row: 2 % of the fame");
                    c.AssertEqual(900 - HunterRules.RefusalFameLoss(900, 3), WantedEvent.FameOf(Player), "the fame lowered");
                    W.HunterFame[Player.GetUnitId()] = 900;
                    var pm = Player.GetUnitMoney();
                    var fee = WantedEvent.HirePriceOf(b, Player);
                    W.AcceptBoardJob(b);
                    c.AssertEqual(0, W.JobRefusals, "a commission taken ends the row of refusals");
                    (W.JobRefusals, W.JobRefusalMonth) = (refusals0, refusalMonth0);
                    c.AssertEqual(pm + (int)fee, Player.GetUnitMoney(), $"the fee of a Famed Hunter paid now: {fee:#,##0}");
                    c.Assert(b.Reserved && b.ReservedFor == Player.GetUnitId(), "held for the player a year");
                    c.Assert(WantedEvent.TryAccept(b, 100) == null && !b.Taken, "no NPC takes it meanwhile");
                    c.Assert(W.SeenLine(b.Target)?.fresh == true, $"where it was seen given: {W.SeenLine(b.Target)?.text}");
                    // the year is over, the target alive: the fee paid back to the town, 10 % of the fame lost
                    var budget = MapBuildPropertyEvent.GetBuildProperty(town);
                    var pm2 = Player.GetUnitMoney();
                    var back = Math.Min(b.JobFee, pm2);
                    c.AssertEqual(HunterRules.JobFailFameLoss(900), W.FailBoardJob(b), "a commission not done: 10 % of the fame");
                    c.AssertEqual(pm2 - back, Player.GetUnitMoney(), $"the fee paid back: {back:#,##0}");
                    c.AssertEqual(budget + back, MapBuildPropertyEvent.GetBuildProperty(town), "to the town's budget (a town's bounty)");
                    c.Assert(!b.Reserved && b.ReservedFor == null, "no longer held for the player");
                    W.HunterFame[Player.GetUnitId()] = 0;
                    // the NPCs: a famous hunter standing in the town is commissioned by the poster, its fee paid
                    W.Bounties.Remove(b);
                    c.AssertEqual(null, W.Post(town, master, weak, reward), "posted again");
                    b = WantedEvent.On(weak).First(x => x.PosterId == master.GetUnitId());
                    b.PostedMonth -= WantedEvent.JOB_WAIT_MONTHS;
                    var h = here.LastOrDefault(x => x.GetUnitId() != weak.GetUnitId() && x.GetUnitId() != master.GetUnitId() && WantedEvent.CanHireFor(b, x)); // by id: the game may give two objects for one unit
                    if (h == null) { c.Skip("nobody willing in the town"); return; }
                    W.HunterFame[h.GetUnitId()] = 900;
                    var hm = h.GetUnitMoney();
                    var hfee = WantedEvent.HirePriceOf(b, h);
                    c.Assert(W.NpcCommissions() >= 1 && b.TrackerId == h.GetUnitId(), $"{h.GetName()} (Famed Hunter, in {town.name}) commissioned");
                    c.AssertEqual(hm + (int)hfee, h.GetUnitMoney(), $"its fee {hfee:#,##0} paid from the town's budget");
                }, 1500)
                .Step("a companion is wanted", c =>
                {
                    // the player's team: a hunter of a companion asks the player (fight together / pay / stand aside)
                    if (weak == null || HirePeopleEvent.Instance == null) return;
                    var mate = weak;
                    if (!HirePeopleEvent.IsTeam(Player, mate)) { HirePeopleEvent.Hire(Player, mate); hiredMate = mate; }
                    c.Assert(WantedEvent.WithPlayer(mate), $"{mate.GetName()} travels with the player");
                    var b = WantedEvent.On(mate).First();
                    var hunter = here.Last(x => x != mate);
                    b.TrackerId = hunter.GetUnitId();
                    b.ReservedFor = null;
                    W.Hunt(b, hunter);
                    c.Assert(DismissDramas() > 0 && !mate.isDie, "a drama asks the player; the companion still alive");
                    var pm = Player.GetUnitMoney();
                    var price = WantedEvent.ClearNamePrice(b);
                    Player.AddUnitMoney(price);
                    W.OnMateChoice(b, hunter, 1);
                    c.Assert(!W.Bounties.Contains(b), $"the player paid {price:#,##0}: the bounty is cleared");
                    c.AssertEqual(pm, Player.GetUnitMoney(), "the price paid");
                    if (hiredMate != null) { HirePeopleEvent.Dismiss(Player, hiredMate); hiredMate = null; }
                }, 1500)
                .Step("stale location and the party join", c =>
                {
                    if (weak == null) return;
                    W.NoteSeen(weak, town.name);
                    W.Seen[weak.GetUnitId()].Month = GameHelper.GetGameTotalMonth() - 2;
                    var s = W.SeenLine(weak);
                    c.Assert(s != null && s.Value.fresh && s.Value.text.Contains(town.name), $"2 months: fresh ({s?.text})");
                    W.Seen[weak.GetUnitId()].Month = GameHelper.GetGameTotalMonth() - 5;
                    s = W.SeenLine(weak);
                    c.Assert(s != null && !s.Value.fresh, $"5 months: stale ({s?.text})");
                    // an ambush of the player: the party members near it are queued to join the battle
                    var b = new WantedEvent.Bounty { TownId = town.buildData.id, TargetId = Player.GetUnitId(), PosterId = master.GetUnitId(), Reward = WantedEvent.MinReward(Player) };
                    var hunter = here.Last();
                    var mate = here.First(x => x != hunter);
                    b.TrackerId = hunter.GetUnitId();
                    b.Party.Add(mate.GetUnitId());
                    var willing = ClanEvent.WillingToHunt(mate, Player, WantedEvent.HUNTER_WILLING_INTIM);
                    WantedEvent.QueuePartyJoin(b, hunter);
                    c.Assert(!willing || WantedEvent.PendingJoin.Contains(mate.GetUnitId()), $"{mate.GetName()} queued to join the ambush (willing: {willing})");
                    WantedEvent.PendingJoin.Clear();
                })
                .Step("someone is following you", c =>
                {
                    // Sense Domain (level 4+): a hunter of the player that just came near is sensed, marked, a drama
                    var b = new WantedEvent.Bounty { TownId = town.buildData.id, TargetId = Player.GetUnitId(), PosterId = master.GetUnitId(), Reward = WantedEvent.MinReward(Player) };
                    var near = SpiritSenseEvent.Around(Player, 2).FirstOrDefault(x => x.GetGradeLvl() <= Player.GetGradeLvl());
                    if (near == null) { c.Skip("nobody near the player"); return; }
                    b.TrackerId = near.GetUnitId();
                    W.Bounties.Add(b);
                    W.Tails[near.GetUnitId()] = 1;
                    Sense(Player, SpiritSenseEvent.LEVELS[2]);
                    c.Assert(W.SenseFollowers(() => 0f) == null, "level 3: the domain is not open yet");
                    Sense(Player, SpiritSenseEvent.LEVELS[3]);
                    c.Assert(W.SenseFollowers(() => 99f) == null, "level 4, a roll of 99: not felt");
                    var felt = W.SenseFollowers(() => 0f);
                    c.Assert(felt?.GetUnitId() == near.GetUnitId() && SpiritSenseEvent.IsMarked(near), $"level 4, a roll of 0: {near.GetName()} felt and marked");
                    c.Assert(DismissDramas() > 0, "the drama 'Someone is following you'");
                    W.Tails.Remove(near.GetUnitId());
                    SpiritSenseEvent.Marked.Remove(near.GetUnitId());
                    W.Bounties.Remove(b);
                }, 1500)
                .Step("hunter destiny", c =>
                {
                    // the title of a hunter is a destiny of the game, by rank (ATK / DEF / max HP up, luck down), shown and concealed as every destiny
                    var h = here.Last();
                    foreach (var (f, r) in new[] { (900, 3), (2500, 4), (120, 1), (0, 0) })
                    {
                        W.HunterFame[h.GetUnitId()] = f;
                        WantedEvent.SyncDestiny(h);
                        var has = Enumerable.Range(1, HunterRules.MAX_RANK).Where(x => h.GetLuck(WantedEvent.DestinyOf(x)) != null).ToList();
                        c.Assert(r == 0 ? has.Count == 0 : has.SequenceEqual(new[] { r }), $"fame {f}: the destiny of rank {r} only ({string.Join(",", has)})");
                    }
                })
                .Step("strike first: the battle", c =>
                {
                    // the player strikes a hunter first: ATK +20 % on the player, DEF -20 % on the hunter (effects of the game, their icons)
                    var hunter = here.Last(x => x.GetUnitId() != weak.GetUnitId());
                    var b = new WantedEvent.Bounty { TownId = town.buildData.id, TargetId = Player.GetUnitId(), PosterId = master.GetUnitId(), Reward = WantedEvent.MinReward(Player), TrackerId = hunter.GetUnitId() };
                    W.Bounties.Add(b);
                    party = b;
                    W.OnStrikeChoice(b, hunter, 0);
                }, 1000)
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return InBattle && ModBattleEvent.BattleUnits.ToArray().Any(x => x.IsWorldUnit() && !x.IsPlayer()); }, 90000, 1000)
                .Step("the edges", c =>
                {
                    if (!c.Assert(InBattle, "in the battle")) return;
                    var hunter = WantedEvent.Unit(party.TrackerId);
                    c.Assert(WantedEvent.AppliedEdges.Contains((Player.GetUnitId(), WantedEvent.EDGE_INITIATIVE)), $"the player: Initiative ({WantedEvent.AppliedEdges.Count} effect(s) put)");
                    c.Assert(WantedEvent.AppliedEdges.Contains((hunter.GetUnitId(), WantedEvent.EDGE_OFF_GUARD)), $"{hunter.GetName()}: Caught Off Guard");
                }, 3000)
                .Step("win", c => { if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    WantedEvent.TestRoll = null;
                    if (keep == null) return;
                    foreach (var b in W.Bounties.Where(x => !keep.Contains(x.Id)).ToList()) W.Bounties.Remove(b);
                    if (hiredMate != null) HirePeopleEvent.Dismiss(Player, hiredMate);
                    W.AcceptJobs = jobsOn;
                    W.HunterFame = fame; W.LastClaim = claims;
                    foreach (var u in here) WantedEvent.SyncDestiny(u);
                    WantedEvent.SyncDestiny(Player); W.BloodDebts = debts; W.Seen = seen; W.HuntersIntelMonth = intelMonth;
                    foreach (var kv in senses) { var u = WantedEvent.Unit(kv.Key); if (u != null) SpiritSenseEvent.Get(u, true).Exp = kv.Value; }
                    foreach (var kv in money) { var u = WantedEvent.Unit(kv.Key); if (u != null) u.AddUnitMoney(kv.Value - u.GetUnitMoney()); }
                    c.AssertEqual(keep.Count, W.Bounties.Count, "bounties restored");
                });
        }
    }
}
