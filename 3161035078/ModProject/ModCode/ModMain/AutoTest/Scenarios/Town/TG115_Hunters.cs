using System.Collections.Generic;
using System.Linq;
using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using UnityEngine;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-115 (WantedEvent.Hunters, 6.6.2): the hunter fame. A claim gives KillFame and leaves blood debts with the
    /// target's kin; a rank of 3 walks faster on the trail, weighs more to take a bounty, leaves the small bounties; a
    /// target flees a famous hunter; the fame fades without a claim; a blood debt turns into a bounty on the hunter; two
    /// NPC hunters duel for 10 % of the fame; the player declines a challenge (-5 %). The spirit sense scan marks a unit
    /// that tails the player, a stronger one is an unknown presence; a marked hunter's ambush lets the player slip away.
    /// The fames, debts, tails, marks, bounties, positions and money are restored.
    /// </summary>
    public class TG115_Hunters : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-115";

        private static WantedEvent W => WantedEvent.Instance;

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            Dictionary<string, int> fame = null, claims = null, tails = null;
            Dictionary<string, string> marked = null;
            List<WantedEvent.BloodDebt> debts = null;
            List<string> keep = null;
            var pos = new Dictionary<string, (int x, int y)>();
            var money = new Dictionary<string, long>();
            WorldUnitBase hunter = null, target = null, rival = null, kin = null;
            WorldUnitBase raised = null;
            long raisedExp = 0;
            long playerExp = 0;
            bool? fullView = null;
            void Move(WorldUnitBase u, int tx, int ty)
            {
                if (!pos.ContainsKey(u.GetUnitId())) { var q = u.GetUnitPos(); pos[u.GetUnitId()] = (q.x, q.y); }
                u.SetUnitPos(new Vector2Int(tx, ty));
            }
            void Money(WorldUnitBase u, long add)
            {
                if (!money.ContainsKey(u.GetUnitId())) money[u.GetUnitId()] = u.GetUnitMoney();
                u.AddUnitMoney((int)add);
            }
            bool Logged(string key, int from) => TaoistLogEvent.Instance.Entries.Skip(from).Any(x => x.Key == key);
            return new Scenario { Id = "TG-115", Feature = "WantedEvent", Title = "Bounty hunters: fame, ranks, troubles, the scan marks", Overlay = false }
                .Step("setup", c =>
                {
                    if (!c.Assert(W != null && !WantedEvent.Disabled, "WantedEvent on")) return;
                    fame = new Dictionary<string, int>(W.HunterFame);
                    claims = new Dictionary<string, int>(W.LastClaim);
                    tails = new Dictionary<string, int>(W.Tails);
                    debts = W.BloodDebts.ToList();
                    marked = new Dictionary<string, string>(SpiritSenseEvent.Marked);
                    keep = W.Bounties.Select(x => x.Id).ToList();
                    money[Player.GetUnitId()] = Player.GetUnitMoney();
                    var npcs = Npcs.Where(x => !x.isDie && !HirePeopleEvent.IsHired(x)).ToList();
                    // a target with a living parent, child or spouse (the kin of the blood debt)
                    foreach (var t in npcs)
                    {
                        var f = FamilyEvent.Family(t);
                        var k = f.Parents.Concat(f.Children).Concat(f.Spouse == null ? new string[0] : new[] { f.Spouse }).Select(WantedEvent.Unit)
                            .FirstOrDefault(x => x != null && !x.isDie && !x.IsPlayer());
                        if (k == null) continue;
                        target = t; kin = k; break;
                    }
                    hunter = npcs.FirstOrDefault(x => x != target && x != kin && x.GetGradeLvl() >= 2);
                    rival = npcs.FirstOrDefault(x => x != target && x != kin && x != hunter);
                    c.Assert(target != null && kin != null && hunter != null && rival != null,
                        $"target {target?.GetName()} (kin {kin?.GetName()}), hunter {hunter?.GetName()}, rival {rival?.GetName()}");
                    WantedEvent.TestRoll = 99f; // the yearly troubles do not fire by chance
                })
                .Step("claim: fame and blood debt", c =>
                {
                    if (target == null) return;
                    W.HunterFame.Remove(hunter.GetUnitId());
                    W.BloodDebts.RemoveAll(x => x.HunterId == hunter.GetUnitId());
                    var intim = kin.data.unitData.relationData.GetIntim(hunter);
                    W.OnClaimed(new WantedEvent.Bounty { TargetId = target.GetUnitId(), PosterId = Player.GetUnitId(), Reward = WantedEvent.MinReward(target) }, hunter);
                    var gain = HunterRules.KillFame(target.GetGradeLvl(), 0);
                    c.AssertEqual(gain, WantedEvent.FameOf(hunter), $"a claim on grade {target.GetGradeLvl()}: fame +{gain}");
                    c.AssertEqual(GameHelper.GetGameTotalMonth(), W.LastClaim[hunter.GetUnitId()], "the month of the claim noted");
                    c.Assert(W.BloodDebts.Any(x => x.KinId == kin.GetUnitId() && x.HunterId == hunter.GetUnitId()), $"{kin.GetName()} owes {hunter.GetName()} a blood debt");
                    c.Assert(kin.data.unitData.relationData.GetIntim(hunter) < intim, $"{kin.GetName()} hates the hunter ({intim:0} -> {kin.data.unitData.relationData.GetIntim(hunter):0})");
                    var before = WantedEvent.FameOf(hunter);
                    WantedEvent.OnHuntFailed(hunter, target);
                    c.AssertEqual(System.Math.Max(0, before - HunterRules.FailFame(target.GetGradeLvl())), WantedEvent.FameOf(hunter), "a failed hunt loses FailFame");
                })
                .Step("rank 3: trail, taker, choosy", c =>
                {
                    if (hunter == null) return;
                    W.HunterFame[hunter.GetUnitId()] = 800;
                    c.AssertEqual(3, WantedEvent.RankOf(hunter), $"fame 800: {WantedEvent.RankName(3)}");
                    c.AssertEqual(Pursuit.TRACK_STEP + 6, WantedEvent.TrackStepOf(hunter), "steps 8 + 2 a rank");
                    c.Assert(System.Math.Abs(HunterRules.TrackChance(Pursuit.TRACK_CHANCE, 3) - WantedEvent.TrackChanceOf(hunter)) < 1e-9, $"tracks with 40 % + 5 % a rank ({WantedEvent.TrackChanceOf(hunter):0.00})");
                    var w = WantedEvent.AcceptWeight(hunter.data.unitData.propertyData.outTrait1, hunter.data.unitData.propertyData.outTrait2);
                    c.AssertEqual(w * 4, WantedEvent.TakerWeight(hunter), "weighs (1 + rank) times its traits to take a bounty");
                    var min = WantedEvent.MinReward(target);
                    c.Assert(!WantedEvent.WorthIt(new WantedEvent.Bounty { TargetId = target.GetUnitId(), Reward = min }, hunter), $"leaves a bounty of the minimum {min:#,##0}");
                    var worth = (int)HunterRules.ChoosyMin(min, 3);
                    c.Assert(WantedEvent.WorthIt(new WantedEvent.Bounty { TargetId = target.GetUnitId(), Reward = worth }, hunter), $"takes one of {worth:#,##0}");
                    c.Assert(SpiritSenseEvent.AmbushChanceOf(0) >= 0 && WantedEvent.Conspicuous(hunter) == 15f, "conspicuous: +15 % to sense its ambush");
                })
                .Step("the target flees", c =>
                {
                    if (hunter == null) return;
                    Move(target, target.GetUnitPos().x, target.GetUnitPos().y);
                    Move(hunter, target.GetUnitPos().x, target.GetUnitPos().y);
                    var b = new WantedEvent.Bounty { TargetId = target.GetUnitId(), PosterId = kin.GetUnitId(), Spotted = true };
                    c.Assert(!WantedEvent.TargetFlees(b, target, hunter, 99f), "a roll of 99: stays");
                    var p0 = target.GetUnitPos();
                    c.Assert(WantedEvent.TargetFlees(b, target, hunter, 0f), "a roll of 0: flees the famous hunter (10 % at rank 3)");
                    c.Assert(target.GetUnitPos().CalRange(p0) >= Pursuit.TRACK_STEP - 1 && !b.Spotted, $"moved away ({p0.x},{p0.y}) -> ({target.GetUnitPos().x},{target.GetUnitPos().y}), the trail lost");
                    c.Assert(!WantedEvent.TargetFlees(b, Player, hunter, 0f), "the player never flees by itself");
                })
                .Step("fame fades", c =>
                {
                    if (hunter == null) return;
                    W.HunterFame[hunter.GetUnitId()] = 800;
                    W.LastClaim[hunter.GetUnitId()] = GameHelper.GetGameTotalMonth() - 36;
                    W.HuntersYearly();
                    c.AssertEqual(HunterRules.Faded(800, 36), WantedEvent.FameOf(hunter), "3 years without a claim: faded");
                    c.Assert(WantedEvent.FameOf(hunter) < 800, $"800 -> {WantedEvent.FameOf(hunter)}");
                })
                .Step("vengeance", c =>
                {
                    if (hunter == null) return;
                    var town = WantedEvent.TownOf(kin);
                    if (town == null) { c.Info($"{kin.GetName()} has no town: no bounty to post"); return; }
                    W.Bounties.RemoveAll(x => x.TargetId == hunter.GetUnitId() && x.PosterId == kin.GetUnitId());
                    Money(kin, WantedEvent.PersonalCost(WantedEvent.MinReward(hunter)) * 2);
                    W.Vengeance(GameHelper.GetGameTotalMonth(), 0f);
                    c.Assert(WantedEvent.On(hunter).Any(x => x.PosterId == kin.GetUnitId() && x.Personal), $"{kin.GetName()} posts a bounty on {hunter.GetName()} in {town.name}");
                    c.Assert(!W.BloodDebts.Any(x => x.KinId == kin.GetUnitId() && x.HunterId == hunter.GetUnitId()), "the debt is settled by the bounty");
                })
                .Step("NPC duel", c =>
                {
                    if (hunter == null) return;
                    W.HunterFame[hunter.GetUnitId()] = 1000;
                    W.HunterFame[rival.GetUnitId()] = 500;
                    c.Assert(WantedEvent.Rival(hunter) != null && WantedEvent.FameOf(WantedEvent.Rival(hunter)) < 1000, $"a rival below found: {WantedEvent.Rival(hunter)?.GetName()}");
                    var win = WantedEvent.Duel(hunter, rival, 0f);
                    var lose = win == hunter ? rival : hunter;
                    var (fw, fl) = win == hunter ? (1000, 500) : (500, 1000);
                    var take = (int)System.Math.Floor(fl * HunterRules.CHALLENGE_TAKE);
                    c.AssertEqual(fw + take, WantedEvent.FameOf(win), $"{win.GetName()} wins, takes {take}");
                    c.AssertEqual(fl - take, WantedEvent.FameOf(lose), $"{lose.GetName()} loses {take}");
                })
                .Step("player: rank, declined challenge", c =>
                {
                    if (hunter == null) return;
                    var log0 = TaoistLogEvent.Instance.Entries.Count;
                    W.HunterFame.Remove(Player.GetUnitId());
                    WantedEvent.AddFame(Player, 120, "log_hunter_fame_kill");
                    c.AssertEqual(1, WantedEvent.RankOf(Player), $"fame 120: {WantedEvent.RankName(1)}");
                    c.Assert(Logged("log_hunter_rank", log0) && Logged("log_hunter_fame_kill", log0), "the fame and the new rank logged");
                    W.OnChallengeChoice(rival, 1);
                    c.AssertEqual(120 - 6, WantedEvent.FameOf(Player), "declined: -5 % (rounded up)");
                    c.Assert(Logged("log_hunter_declined", log0), "the decline logged");
                    var txt = string.Format(GameTool.LS("hunter_board"), WantedEvent.RankName(1), 114);
                    c.Assert(!txt.Contains("hunter_board") && !WantedEvent.RankName(4).Contains("hunter_rank"), $"texts: {txt} / {WantedEvent.RankName(4)}");
                })
                .Step("scan: a tail marked, an unknown presence", c =>
                {
                    if (hunter == null) return;
                    var p = Player.GetUnitPos();
                    // the player's sense at level 3; the unit read: in full view (the autotest's), else the first one below the
                    // player; the stronger one: with the hidden info on (restored)
                    fullView = NpcConcealEvent.TestFullView;
                    playerExp = SpiritSenseEvent.Get(Player, true).Exp;
                    SpiritSenseEvent.Get(Player, true).Exp = SpiritSenseEvent.LEVELS[2];
                    SpiritSenseEvent.ScanMark shown = null;
                    bool Free(WorldUnitBase x) => !x.isDie && x != hunter && x != rival && x != target && x != kin;
                    NpcConcealEvent.TestFullView = false;
                    // a unit the scan already finds (in the range) first: a unit moved next to the player is not always found by the game's query
                    var near = SpiritSenseEvent.Around(Player, SpiritSenseEvent.ScanRange(SpiritSenseEvent.Level(Player)));
                    var weak = near.FirstOrDefault(x => Free(x) && SpiritSenseEvent.CanSense(Player, x)) ?? Npcs.FirstOrDefault(x => Free(x) && SpiritSenseEvent.CanSense(Player, x));
                    if (weak == null) { NpcConcealEvent.TestFullView = true; weak = Npcs.FirstOrDefault(Free); }
                    var strong = Npcs.FirstOrDefault(x => Free(x) && x != weak && !SpiritSenseEvent.CanSense(Player, x) && SpiritSenseEvent.Level(x) > SpiritSenseEvent.Level(Player));
                    if (strong == null)
                    {
                        // none in the save: an NPC's spirit sense raised to the top level for the step (restored)
                        strong = Npcs.FirstOrDefault(x => Free(x) && x != weak);
                        if (strong != null)
                        {
                            raised = strong;
                            raisedExp = SpiritSenseEvent.Get(strong, true).Exp;
                            SpiritSenseEvent.Get(strong, true).Exp = SpiritSenseEvent.LEVELS[SpiritSenseEvent.LEVELS.Length - 1];
                        }
                    }
                    c.Info($"player sense {SpiritSenseEvent.Level(Player)}; read: {weak?.GetName()}; stronger: {strong?.GetName()} (sense {(strong == null ? 0 : SpiritSenseEvent.Level(strong))})");
                    if (weak != null)
                    {
                        if (!near.Any(x => x.GetUnitId() == weak.GetUnitId())) Move(weak, p.x + 1, p.y);
                        W.Tails[weak.GetUnitId()] = 5;
                        c.AssertEqual(HunterRules.Suspicion(false, weak.data.unitData.relationData.GetIntim(Player), false, 5) > 0, WantedEvent.SuspicionOf(weak).value > 0, $"{weak.GetName()} tails for 5 months: suspicion {WantedEvent.SuspicionOf(weak).value}");
                        var marks = SpiritSenseEvent.ScanMarks(Player, SpiritSenseEvent.ScanRange(SpiritSenseEvent.Level(Player)), () => 0f);
                        var m = marks.FirstOrDefault(x => x.Unit.GetUnitId() == weak.GetUnitId());
                        if (WantedEvent.SuspicionOf(weak).value > 0)
                            c.Assert(m != null && m.Marked && !m.Presence, $"{weak.GetName()} read and marked ({m?.Reason})");
                    }
                    else c.Info("no NPC the sense can read");
                    NpcConcealEvent.TestFullView = false;
                    if (strong != null)
                    {
                        Move(strong, p.x, p.y + 1);
                        W.Tails[strong.GetUnitId()] = 5;
                        var sus = WantedEvent.SuspicionOf(strong).value;
                        var hidden = SpiritSenseEvent.ScanMarks(Player, SpiritSenseEvent.ScanRange(SpiritSenseEvent.Level(Player)), () => 0f).FirstOrDefault(x => x.Unit.GetUnitId() == strong.GetUnitId());
                        shown = SpiritSenseEvent.ScanMarks(Player, SpiritSenseEvent.ScanRange(SpiritSenseEvent.Level(Player)), () => 99f).FirstOrDefault(x => x.Unit.GetUnitId() == strong.GetUnitId());
                        if (sus > 0)
                        {
                            c.Assert(hidden == null, $"{strong.GetName()} (stronger) hides with a roll of 0");
                            c.Assert(shown != null && shown.Presence && !shown.Marked, "a roll of 99: an unknown presence, not marked");
                        }
                    }
                    else c.Info("no NPC stronger than the sense");
                    // the real scan in full view (the read one marked); the window also shows the unknown presence
                    NpcConcealEvent.TestFullView = true;
                    SpiritSenseEvent.TestRoll = 0f;
                    var r = SpiritSenseEvent.Scan(Player);
                    SpiritSenseEvent.TestRoll = null;
                    if (shown != null)
                    {
                        r.UnitList.RemoveAll(x => x.GetUnitId() == shown.Unit.GetUnitId());
                        r.Marks.Add(shown);
                    }
                    c.Assert(weak == null || WantedEvent.SuspicionOf(weak).value == 0 || SpiritSenseEvent.IsMarked(weak), "the scan keeps the marks");
                    SpiritSenseEvent.OpenScanWindow(r);
                }, 1000)
                .Step("scan window", c =>
                {
                    c.Assert(TaoistWindows.MineOpen(true), $"the scan window: {SpiritSenseEvent.Marked.Count} marked");
                    TaoistWindows.CloseMine(true);
                }, 1500)
                .Step("marked hunter slips away", c =>
                {
                    if (hunter == null) return;
                    var log0 = TaoistLogEvent.Instance.Entries.Count;
                    SpiritSenseEvent.Marked[hunter.GetUnitId()] = "sense_mark_taker";
                    var b = new WantedEvent.Bounty { TargetId = Player.GetUnitId(), PosterId = kin.GetUnitId(), TrackerId = hunter.GetUnitId(), Reward = WantedEvent.MinReward(Player) };
                    W.OnAmbushChoice(b, hunter, 2);
                    c.Assert(Logged("log_hunter_slipped", log0) && !GameHelper.IsInBattlle(), "slipped away: logged, no battle");
                    c.Assert(SpiritSenseEvent.MarkText("sense_mark_taker").Length > 0 && !GameTool.LS("wanted_ambush_o3").Contains("wanted_"), $"option text: {GameTool.LS("wanted_ambush_o3")}");
                })
                .Step("restore", c =>
                {
                    WantedEvent.TestRoll = null;
                    if (fame == null) return;
                    if (raised != null) SpiritSenseEvent.Get(raised, true).Exp = raisedExp;
                    if (fullView != null) { NpcConcealEvent.TestFullView = fullView.Value; SpiritSenseEvent.Get(Player, true).Exp = playerExp; }
                    W.HunterFame = fame; W.LastClaim = claims; W.Tails = tails; W.BloodDebts = debts;
                    SpiritSenseEvent.Marked.Clear();
                    foreach (var kv in marked) SpiritSenseEvent.Marked[kv.Key] = kv.Value;
                    foreach (var b in W.Bounties.Where(x => !keep.Contains(x.Id)).ToList()) W.Refund(b, null);
                    foreach (var kv in pos) WantedEvent.Unit(kv.Key)?.SetUnitPos(new Vector2Int(kv.Value.x, kv.Value.y));
                    foreach (var kv in money)
                    {
                        var u = WantedEvent.Unit(kv.Key);
                        if (u != null) u.AddUnitMoney((int)(kv.Value - u.GetUnitMoney()));
                    }
                    c.AssertEqual(keep.Count, W.Bounties.Count, "bounties restored");
                });
        }
    }
}
