using System.Collections.Generic;
using System.Linq;
using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-104 (WantedEvent, 6.5.3): a bounty holds only in its town. The post window chooses the reward and the months
    /// (the fee grows with them); a bounty expires after the months chosen; only a willing cultivator standing in the
    /// town takes it (realm at least the target's), and only the taker is on the trail; a taker who no longer wants the
    /// target dead drops it (the bounty is open again, logged for the player). Bounties, money and intimacies restored.
    /// </summary>
    public class TG104_WantedLocal : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-104";

        private static WantedEvent W => WantedEvent.Instance;

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            MapBuildTown town = null;
            WorldUnitBase master = null, weak = null, poster = null;
            List<string> keep = null;
            var money = 0;
            float? intim = null;
            WorldUnitBase taker = null;
            return new Scenario { Id = "TG-104", Feature = "WantedEvent", Title = "Bounties of a town: months and fee, takers of the town, dropped", Overlay = false }
                .Step("town", c =>
                {
                    if (!c.Assert(W != null && !WantedEvent.Disabled, "WantedEvent on")) return;
                    if (!TravelTo(c, FindTown(t => Has(t, MapBuildSubType.TownBounty) && MapBuildPropertyEvent.GetTownMaster(t) != null && !MapBuildPropertyEvent.GetTownMaster(t).IsPlayer()
                        && Npcs.Count(x => x.GetMapBuild<MapBuildTown>()?.buildData.id == t.buildData.id) >= 4))) return;
                    town = BagTown(c);
                    master = MapBuildPropertyEvent.GetTownMaster(town);
                    keep = W.Bounties.Select(x => x.Id).ToList();
                    money = Player.GetUnitMoney();
                    var here = Npcs.Where(x => x.GetMapBuild<MapBuildTown>()?.buildData.id == town.buildData.id && x != master && !HirePeopleEvent.IsHired(x)).OrderBy(x => x.GetGradeLvl()).ToList();
                    weak = here.FirstOrDefault();
                    poster = here.Skip(1).FirstOrDefault(x => !ClanElderEvent.BadNature(x));
                    c.AssertEqual(town.buildData.id, WantedEvent.PostTown()?.buildData.id, $"the player posts only in the town it stands in ({town.name})");
                    var desc = GameTool.LS(MapBuildPropertyEvent.TOWN_COUCIL_LUCK_DESC);
                    c.Assert(!string.IsNullOrEmpty(desc) && desc != MapBuildPropertyEvent.TOWN_COUCIL_LUCK_DESC, $"town council tooltip has a text: {desc}");
                    c.Assert(weak != null && poster != null, $"{here.Count} cultivators in the town; target {weak?.GetName()}, poster {poster?.GetName()}");
                    MapBuildPropertyEvent.AddBuildProperty(town, WantedEvent.MinReward(Player) * 50);
                    Player.AddUnitMoney(WantedEvent.MinReward(weak ?? Player) * 10);
                })
                .Step("post window", c =>
                {
                    if (weak == null) return;
                    W.OpenPost(weak);
                }, 2000)
                .Step("window shown", c =>
                {
                    c.Assert(TaoistWindows.MineOpen(true), "the post window is open");
                    var texts = WindowTexts(UIType.TextInfoLong);
                    c.Assert(texts.Any(x => x.Contains(GameTool.LS("wanted_months"))), "a slider of the months");
                    var all = string.Join(" ", texts);
                    c.Assert(all.Contains(town.name) && all.Contains("%") && texts.Any(x => x.Contains(string.Format(GameTool.LS("wanted_cost_purse"), 0, 0, 0).Split(':')[0]) || x.Contains(string.Format(GameTool.LS("wanted_cost_town"), 0, 0, 0).Split(':')[0])), "the rule of the town, the fee a month and the cost now");
                    TaoistWindows.CloseMine(true);
                }, 1500)
                .Step("months and fee", c =>
                {
                    if (poster == null || weak == null) return;
                    var reward = WantedEvent.MinReward(weak) * 2;
                    poster.AddUnitMoney(WantedEvent.PersonalCost(reward, 12) * 2);
                    var pm = poster.GetUnitMoney();
                    var budget = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.AssertEqual(null, W.Post(town, poster, weak, reward, true, 12), $"{poster.GetName()} posts {reward:#,##0} on {weak.GetName()} for 12 months");
                    c.AssertEqual(pm - WantedEvent.PersonalCost(reward, 12), poster.GetUnitMoney(), $"paid the deposit and the fee of 12 months ({WantedEvent.Fee(reward, 12):#,##0})");
                    c.AssertEqual(budget + WantedEvent.Fee(reward, 12), MapBuildPropertyEvent.GetBuildProperty(town), "the fee goes to the town");
                    var b = WantedEvent.On(weak).First(x => x.PosterId == poster.GetUnitId());
                    c.AssertEqual(12, b.Duration, "stays 12 months");
                    b.PostedMonth = GameHelper.GetGameTotalMonth() - 11;
                    // no public notice in these months (6.6.4: TG-59)
                    var rate = PursuitConfig.Conf.Wanted.PublicPostRate;
                    PursuitConfig.Conf.Wanted.PublicPostRate = 0;
                    W.OnMonthly();
                    c.Assert(W.Bounties.Contains(b), "still posted after 11 months");
                    b.PostedMonth = GameHelper.GetGameTotalMonth() - 12;
                    W.OnMonthly();
                    PursuitConfig.Conf.Wanted.PublicPostRate = rate;
                    c.Assert(!W.Bounties.Contains(b), "expired after 12 months (refunded)");
                })
                .Step("takers of the town", c =>
                {
                    if (weak == null) return;
                    c.AssertEqual(null, W.Post(town, master, weak, WantedEvent.MinReward(weak)), $"{master.GetName()} posts on {weak.GetName()}");
                    var b = WantedEvent.On(weak).First(x => x.PosterId == master.GetUnitId());
                    c.Assert(!b.Taken && WantedEvent.Tracker(b) == null, "open: nobody on the trail yet");
                    var pool = WantedEvent.Candidates(b);
                    var outside = pool.Where(x => x.GetMapBuild<MapBuildTown>()?.buildData.id != town.buildData.id).ToList();
                    var lower = pool.Where(x => NpcConceal.Realm(x.GetGradeLvl(), x.GetPhaseLvl()) < NpcConceal.Realm(weak.GetGradeLvl(), weak.GetPhaseLvl())).ToList();
                    c.Assert(outside.Count == 0, $"{pool.Count} willing cultivator(s), all standing in {town.name}");
                    c.Assert(lower.Count == 0, "none of a realm under the target's");
                    taker = WantedEvent.TryAccept(b, -1);
                    if (pool.Count == 0) { c.Info("nobody of the town would take it (their nature / realm): the bounty waits"); c.Assert(taker == null, "not taken"); return; }
                    c.Assert(taker != null && pool.Contains(taker), $"taken by {taker?.GetName()}");
                    c.Assert(b.Taken && b.TakenMonth == GameHelper.GetGameTotalMonth(), "the taker and the month saved");
                    c.Assert(WantedEvent.Tracker(b)?.GetUnitId() == taker.GetUnitId(), "only the taker is on the trail");
                })
                .Step("too strong for the town", c =>
                {
                    // a target above every cultivator of the town: nobody takes it
                    var strong = Npcs.Where(x => x.GetMapBuild<MapBuildTown>()?.buildData.id != town?.buildData.id && !HirePeopleEvent.IsHired(x))
                        .OrderByDescending(x => NpcConceal.Realm(x.GetGradeLvl(), x.GetPhaseLvl())).FirstOrDefault();
                    if (strong == null || town == null) { c.Skip("no target"); return; }
                    var top = Npcs.Where(x => x.GetMapBuild<MapBuildTown>()?.buildData.id == town.buildData.id).Max(x => NpcConceal.Realm(x.GetGradeLvl(), x.GetPhaseLvl()));
                    if (NpcConceal.Realm(strong.GetGradeLvl(), strong.GetPhaseLvl()) <= top) { c.Skip($"nobody stronger than the town ({strong.GetName()})"); return; }
                    var b = new WantedEvent.Bounty { TownId = town.buildData.id, TargetId = strong.GetUnitId(), PosterId = master.GetUnitId(), Reward = WantedEvent.MinReward(strong), PostedMonth = GameHelper.GetGameTotalMonth() };
                    c.AssertEqual(0, WantedEvent.Candidates(b).Count, $"nobody of {town.name} takes a bounty on {strong.GetName()} (grade {strong.GetGradeLvl()})");
                    c.Assert(WantedEvent.TryAccept(b, -1) == null, "not taken");
                })
                .Step("bounty details", c =>
                {
                    if (weak == null) return;
                    W.OpenList();
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(weak, false);
                }, 1500)
                .Step("taker shown", c =>
                {
                    var info = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
                    if (!c.Assert(info != null, "NPC info of the target")) return;
                    var want = taker != null ? string.Format(GameTool.LS("wanted_detail_taker"), NpcConcealEvent.NameOf(taker), 0) : GameTool.LS("wanted_detail_open");
                    c.Assert(FindTexts(info, want.Substring(0, System.Math.Min(want.Length, 12))).Any(), $"details: '{want}'");
                    // 6.6.2: the Post bounty button greyed only for a dead target; the other reasons told by the target
                    if (weak != null)
                    {
                        c.Assert(W.CanClickPost(weak), "Post bounty clickable on a living target");
                        var why = W.PostRefusal(weak);
                        c.Assert(W.CanPost(weak) == (why == null), $"a reason exactly when a bounty cannot be posted: {why ?? "none"}");
                        if (Player.GetMapBuild<MapBuildTown>()?.buildData.id == town?.buildData.id)
                            c.AssertEqual(string.Format(GameTool.LS("wanted_refuse_posted"), town.name), why, "already posted in this town: the target says so");
                    }
                }, 1000)
                .Step("dropped", c =>
                {
                    CloseAll(UIType.NPCInfo, UIType.NPCSearch);
                    if (taker == null || weak == null) { c.Skip("no taker"); return; }
                    // the player's own bounty: the taker grows fond of the target and drops it
                    var b = WantedEvent.On(weak).First(x => x.PosterId == master.GetUnitId());
                    b.PosterId = Player.GetUnitId();
                    var r = taker.data.unitData.relationData;
                    intim = r.GetIntim(weak.GetUnitId());
                    NpcConcealEvent.Intim(r, weak.GetUnitId(), WantedEvent.HUNTER_WILLING_INTIM + 50 - intim.Value);
                    c.Assert(WantedEvent.Taker(b) == null && !b.Taken, $"{taker.GetName()} no longer wants {weak.GetName()} dead: open again");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_wanted_dropped"), "Taoist log: dropped");
                    b.PosterId = master.GetUnitId();
                })
                .Step("restore", c =>
                {
                    if (taker != null && weak != null && intim.HasValue)
                    {
                        var r = taker.data.unitData.relationData;
                        NpcConcealEvent.Intim(r, weak.GetUnitId(), intim.Value - r.GetIntim(weak.GetUnitId()));
                    }
                    if (keep != null) W.Bounties.RemoveAll(x => !keep.Contains(x.Id));
                    Player.AddUnitMoney(money - Player.GetUnitMoney());
                    c.Assert(keep == null || W.Bounties.All(x => keep.Contains(x.Id)), "bounties of the test removed");
                });
        }
    }
}
