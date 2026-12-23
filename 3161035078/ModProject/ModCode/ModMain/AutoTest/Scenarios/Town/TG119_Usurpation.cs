using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-119 (TownPoliticsEvent, town politics step 3): a usurpation - the drama, the real battle (the master, its
    /// guardians, the guards; nobody joins at random), every defender slain: the player is master, stability 10, half of
    /// the budget gone, the mortals x0.7, karma -1,000, the alliance on its way. The spy's warning; the alliance's envoy
    /// (ransom paid: back in 10 years; stepped down: the town lost); the alliance beaten off (it comes back later and
    /// stronger); the world forgets after 20 years. Changes the save (deaths: restored by run-autotest.ps1); the council,
    /// lucks, merit, money, budget, stability, usurpations restored.
    /// </summary>
    public class TG119_Usurpation : IScenarioDefinition
    {
        public string Id => "TG-119";

        private static List<UnitCtrlBase> Foes() =>
            ModBattleEvent.BattleUnits.ToArray().Where(x => !x.isDie && !x.IsPlayer() && !x.IsPotmon() && !x.IsSummoned() && x.data.unitType != UnitType.PlayerNPC).ToList();

        public Scenario Create()
        {
            MapBuildTown town = null;
            var lucks = new Dictionary<string, int>();
            return new Scenario { Id = "TG-119", Feature = "TownPoliticsEvent", Title = "Usurpation: a town taken by force, the righteous alliance", Overlay = false }
                .Step("a town", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled, "TownPoliticsEvent loaded")) return;
                    var t = FindTown(x => x.IsSmallTown() && MapBuildPropertyEvent.GetTownMaster(x) != null && !MapBuildPropertyEvent.GetTownMaster(x).IsPlayer() && !MeritEvent.IsRuin(x));
                    if (!c.Assert(t != null, "a small town of an NPC master") || !TravelTo(c, t)) return;
                    town = BagTown(c);
                    c.Bag["masters"] = JsonConvert.SerializeObject(MapBuildPropertyEvent.Instance.TownMasters);
                    foreach (var id in MapBuildPropertyEvent.Instance.TownMasters.Values.SelectMany(x => x).Concat(new[] { Player.GetUnitId() }).Distinct())
                    {
                        var u = FamilyEvent.Unit(id);
                        if (u != null) lucks[id] = MapBuildPropertyEvent.IsTownMaster(u) ? 2 : MapBuildPropertyEvent.IsTownGuardian(u) ? 1 : 0;
                    }
                    c.Bag["stability"] = JsonConvert.SerializeObject(TownPoliticsEvent.Instance.Stability);
                    c.Bag["usurp"] = JsonConvert.SerializeObject(TownPoliticsEvent.Instance.Usurpations);
                    c.Bag["merit"] = MeritEvent.Enabled ? MeritEvent.Get(Player, true).Merit : 0L;
                    c.Bag["money"] = Player.GetUnitMoney();
                    c.Bag["guardRate"] = BattleEvent.Configs.TownGuardNpcJoinRate;
                    MapBuildPropertyEvent.Leave(Player);
                    // a budget to look at
                    MapBuildPropertyEvent.AddBuildProperty(town, 1000000 - MapBuildPropertyEvent.GetBuildProperty(town));
                    c.Bag["budget"] = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.Bag["pop"] = EstateEvent.Instance == null ? 0L : EstateEvent.Get(town)?.Population ?? 0L;
                    c.Info($"{town.name}: defenders {TownPoliticsEvent.Defenders(town).Count}, helpers {TownPoliticsEvent.Helpers(town).Count}");
                })
                .Step("the drama", c =>
                {
                    if (town == null) return;
                    c.Assert(TownPoliticsEvent.CannotSeize(town) == null, $"the player can seize it: {TownPoliticsEvent.CannotSeize(town)}");
                    TownPoliticsEvent.OfferSeize(town);
                    c.Assert(DramaUI() != null, "the drama of the usurpation");
                }, 1500)
                .Step("into the battle", c =>
                {
                    if (town == null) return;
                    c.Assert(ChooseOption(GameTool.LS("politics_seize_leave")), "not now (the drama closed)");
                    DismissDramas();
                    CloseAll(UIType.Town, UIType.TextInfoLong);
                    BattleEvent.Configs.TownGuardNpcJoinRate = 100;
                    // the helpers left out: the waves come every 20 s (the formula is checked by the unit tests)
                    TownPoliticsEvent.StartSeize(town, TownPoliticsEvent.Defenders(town), new List<WorldUnitBase>(), 2);
                    c.Assert(TownPoliticsEvent.Instance.CurrentSeize != null, "the usurpation under way");
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return InBattle; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return StartBattle(); }, 60000, 1000)
                .Step("the defenders", c =>
                {
                    if (!InBattle) return;
                    var s = TownPoliticsEvent.Instance.CurrentSeize;
                    c.Assert(TownPoliticsEvent.IsSeizeBattle, "a seize battle");
                    c.Assert(Foes().Count >= s.Enemies.Count + s.Guards, $"foes {Foes().Count}: the council {s.Enemies.Count} and {s.Guards} guards");
                    var allies = ModBattleEvent.BattleUnitsIncludeDie.ToArray().Where(x => x != ModBattleEvent.PlayerUnit && x.data.unitType == UnitType.PlayerNPC).ToList();
                    c.Assert(allies.Count == 0, $"nobody joins at random ({allies.Count})");
                }, 3000)
                .Wait("every defender slain", c =>
                {
                    if (!InBattle) return true;
                    ProtectPlayer();
                    foreach (var f in Foes()) PlayerKill(f);
                    return Foes().Count == 0;
                }, 60000, 1000, 2000)
                .Step("the dead leave the list of the battle", c =>
                {
                    // the list of the battle does not keep all its dead: a defender missing there still counts as fallen
                    // (a report: every defender beaten, "the attack was repelled")
                    var s = TownPoliticsEvent.Instance.CurrentSeize;
                    if (!InBattle || s == null) return;
                    c.Assert(s.Enemies.All(s.Fallen.Contains), $"the defenders noted as they died: {s.Fallen.Count} of {s.Enemies.Count}");
                    var all = ModBattleEvent.BattleUnitsIncludeDie;
                    c.Info($"{all.Count} units in the list, {all.ToArray().Count(x => x.isDie)} dead");
                    foreach (var u in all.ToArray().Where(x => x.isDie)) all.Remove(u);
                    c.Assert(!ModBattleEvent.BattleUnitsIncludeDie.ToArray().Any(x => x.isDie), "no dead left in the list");
                }, 500)
                .Step("won", c => { ProtectPlayer(); if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Wait("the result shown", c => TownPoliticsEvent.PendingMessage == null, 15000, 500)
                .Step("the town taken", c =>
                {
                    if (town == null) return;
                    BattleEvent.Configs.TownGuardNpcJoinRate = (float)c.Bag["guardRate"];
                    CloseAll(UIType.TextInfo, UIType.CheckPopup);
                    c.Assert(MapBuildPropertyEvent.IsTownMaster(town, Player), "the player is master");
                    c.AssertEqual(1, MapBuildPropertyEvent.GetTownGuardians(town).Count, "an empty council");
                    c.AssertEqual(Rules.USURP_STABILITY, TownPoliticsEvent.StabilityOf(town), "stability 10");
                    c.Assert(MapBuildPropertyEvent.GetBuildProperty(town) <= (long)c.Bag["budget"] / 2 + 1, "half of the budget gone");
                    var pop = (long)c.Bag["pop"];
                    if (pop > 0) c.Assert(EstateEvent.Get(town).Population <= Math.Round(pop * Rules.USURP_MORTALS_KEPT) + 1, $"the mortals x0.7: {pop} -> {EstateEvent.Get(town).Population}");
                    // (the kills of the battle move the merit too, by the side of each one slain: MeritEvent)
                    if (MeritEvent.Enabled) c.Assert(Math.Abs(MeritEvent.Get(Player).Merit - ((long)c.Bag["merit"] + Rules.USURP_KARMA)) <= 100, $"karma -1,000 (and the kills): {(long)c.Bag["merit"]} -> {MeritEvent.Get(Player).Merit}");
                    var u = TownPoliticsEvent.Instance.Usurpations.FirstOrDefault(x => x.TownId == town.buildData.id);
                    c.Assert(u != null && u.AllianceMonth > GameHelper.GetGameTotalMonth(), "the alliance on its way");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_usurped"), "Taoist log");
                })
                .Step("the spy", c =>
                {
                    if (town == null) return;
                    var u = TownPoliticsEvent.Instance.Usurpations.First(x => x.TownId == town.buildData.id);
                    u.AllianceMonth = GameHelper.GetGameTotalMonth() + 1;
                    TownPoliticsEvent.UsurpMonth();
                    c.Assert(u.Warned, "warned");
                    c.Assert(TownPoliticsEvent.PendingMessage != null || TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_alliance_warn"), "the spy's message");
                }, 2000)
                .Step("the envoy", c =>
                {
                    if (town == null) return;
                    CloseAll(UIType.TextInfo, UIType.CheckPopup);
                    TownPoliticsEvent.PendingMessage = null;
                    var u = TownPoliticsEvent.Instance.Usurpations.First(x => x.TownId == town.buildData.id);
                    var host = TownPoliticsEvent.AllianceHost(town, 0);
                    c.Info($"the alliance: {string.Join(", ", host.Select(x => x.GetName()))}");
                    if (host.Count == 0) { c.Info("no righteous master around: no envoy"); return; }
                    u.AllianceMonth = GameHelper.GetGameTotalMonth();
                    TownPoliticsEvent.AskAlliance(town, u, host);
                    c.Assert(DramaUI() != null, "the envoy's drama");
                }, 1500)
                .Step("the ransom", c =>
                {
                    if (town == null || DramaUI() == null) return;
                    var budget = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.Assert(ChooseOption(string.Format(GameTool.LS("politics_alliance_pay"), (long)(budget * Rules.RANSOM_BUDGET))), "pay the ransom");
                    var u = TownPoliticsEvent.Instance.Usurpations.First(x => x.TownId == town.buildData.id);
                    c.AssertEqual(GameHelper.GetGameTotalMonth() + Rules.RANSOM_MONTHS, u.AllianceMonth, "back in 10 years");
                    c.Assert(MapBuildPropertyEvent.GetBuildProperty(town) < budget, "paid from the budget");
                }, 1500)
                .Step("beaten off, forgotten", c =>
                {
                    if (town == null) return;
                    CloseAll(UIType.TextInfo, UIType.CheckPopup);
                    var u = TownPoliticsEvent.Instance.Usurpations.First(x => x.TownId == town.buildData.id);
                    var msg = TownPoliticsEvent.EndAlliance(town, new TownPoliticsEvent.Seize { TownId = town.buildData.id, Alliance = true }, true, new List<string>());
                    c.AssertEqual(1, u.Defenses, "one alliance beaten off");
                    c.AssertEqual(GameHelper.GetGameTotalMonth() + Rules.AllianceReturn(1), u.AllianceMonth, "it comes back later");
                    c.Assert(MapBuildPropertyEvent.IsTownMaster(town, Player) && msg != null, "the town kept");
                    if (MeritEvent.Enabled) { var d = MeritEvent.Get(Player); d.Merit = 0; MeritEvent.Sync(Player); }
                    u.Since = GameHelper.GetGameTotalMonth() - Rules.LEGIT_YEARS * 12;
                    TownPoliticsEvent.UsurpMonth();
                    c.Assert(u.Legit, "20 years held with no karma: the world forgets");
                    TownPoliticsEvent.PendingMessage = null;
                })
                .Step("stepping down", c =>
                {
                    if (town == null) return;
                    var u = TownPoliticsEvent.Instance.Usurpations.First(x => x.TownId == town.buildData.id);
                    u.Legit = false;
                    TownPoliticsEvent.OnAlliance(town, u, TownPoliticsEvent.AllianceHost(town, 0), 2, 0);
                    c.Assert(!MapBuildPropertyEvent.IsTownGuardian(town, Player), "stepped down: out of the council");
                    c.Assert(!TownPoliticsEvent.Instance.Usurpations.Any(x => x.TownId == town.buildData.id), "no usurpation any more");
                    c.Info($"the new master: {MapBuildPropertyEvent.GetTownMaster(town)?.GetName() ?? "-"}");
                }, 1500)
                .Step("a town with nobody left", c =>
                {
                    if (town == null) return;
                    CloseAll(UIType.TextInfo, UIType.CheckPopup);
                    DismissDramas();
                    foreach (var u in MapBuildPropertyEvent.GetTownGuardians(town).ToList()) MapBuildPropertyEvent.Leave(u);
                    MapBuildPropertyEvent.Instance.TownMasters[town.buildData.id] = new List<string>();
                    MapBuildPropertyEvent.ResetCaches();
                    c.AssertEqual(0, TownPoliticsEvent.Defenders(town).Count, "nobody left in the council");
                    if (MeritEvent.Enabled) c.Bag["merit2"] = MeritEvent.Get(Player, true).Merit;
                    TownPoliticsEvent.OfferSeize(town);
                    c.Assert(DramaUI() != null, "the drama of the claim");
                }, 1500)
                .Step("claimed", c =>
                {
                    if (town == null) return;
                    c.Assert(ChooseOption(GameTool.LS("politics_claim_go")), "claim the town");
                    c.Assert(!InBattle && TownPoliticsEvent.Instance.CurrentSeize == null, "no battle");
                    c.Assert(MapBuildPropertyEvent.IsTownMaster(town, Player), "the player is master");
                    c.Assert(TownPoliticsEvent.Instance.Usurpations.Any(x => x.TownId == town.buildData.id && x.AllianceMonth > GameHelper.GetGameTotalMonth()), "the alliance on its way");
                    if (MeritEvent.Enabled) c.AssertEqual((long)c.Bag["merit2"] + Rules.USURP_KARMA, MeritEvent.Get(Player).Merit, "karma -1,000");
                }, 2000)
                .Step("restore", c =>
                {
                    DismissDramas();
                    CloseAll(UIType.TextInfo, UIType.CheckPopup, UIType.TextInfoLong);
                    if (c.Bag.ContainsKey("guardRate")) BattleEvent.Configs.TownGuardNpcJoinRate = (float)c.Bag["guardRate"];
                    var I = TownPoliticsEvent.Instance;
                    I.CurrentSeize = null;
                    TownPoliticsEvent.PendingMessage = null;
                    if (c.Bag.ContainsKey("stability")) I.Stability = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["stability"]);
                    if (c.Bag.ContainsKey("usurp")) I.Usurpations = JsonConvert.DeserializeObject<List<TownPoliticsEvent.Usurped>>((string)c.Bag["usurp"]);
                    if (MeritEvent.Enabled && c.Bag.ContainsKey("merit")) { var d = MeritEvent.Get(Player, true); d.Merit = (long)c.Bag["merit"]; MeritEvent.Sync(Player); }
                    if (c.Bag.ContainsKey("money")) Player.SetUnitMoney((int)c.Bag["money"]);
                    if (town == null) return;
                    MapBuildPropertyEvent.Leave(Player);
                    MapBuildPropertyEvent.Instance.TownMasters = JsonConvert.DeserializeObject<Dictionary<string, List<string>>>((string)c.Bag["masters"]);
                    foreach (var kv in lucks)
                    {
                        var u = FamilyEvent.Unit(kv.Key);
                        if (u == null) continue;
                        u.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                        u.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                        if (u.isDie) continue;
                        if (kv.Value == 2) u.AddLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                        else if (kv.Value == 1) u.AddLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    }
                    MapBuildPropertyEvent.ResetCaches();
                    c.Info("the save is restored after the run (the deaths cannot be undone in the game)");
                });
        }
    }
}
