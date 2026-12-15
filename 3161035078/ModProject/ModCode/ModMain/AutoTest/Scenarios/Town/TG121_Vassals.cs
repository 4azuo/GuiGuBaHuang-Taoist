using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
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
    /// TG-121 (TownPoliticsEvent, town politics step 5): the goals of a war (a vassal made, a small town annexed, a held spot
    /// taken, the vassals of the loser freed); a vassal starts no war and is defended (lives x1.3); a year of tribute and
    /// loyalty; a rebellion crushed or won; a sect's protectorate; the war goal drama of the player; the Vassals windows.
    /// Bonds, war goals, budgets, levels, stocks, spots, councils and lucks restored.
    /// </summary>
    public class TG121_Vassals : IScenarioDefinition
    {
        public string Id => "TG-121";

        public Scenario Create()
        {
            MapBuildTown a = null, b = null, c3 = null;
            var lucks = new Dictionary<string, int>();
            var budgets = new Dictionary<string, long>();
            return new Scenario { Id = "TG-121", Feature = "TownPoliticsEvent", Title = "Vassals: war goals, tribute, loyalty, rebellions, protectorates", Overlay = false }
                .Step("three towns", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled, "TownPoliticsEvent loaded")) return;
                    var towns = ModMain.Store.Towns.Where(t => { var m = MapBuildPropertyEvent.GetTownMaster(t); return m != null && !m.isDie && !m.IsPlayer(); })
                        .OrderBy(t => t.gridData.areaBaseID).ToList();
                    if (!c.Assert(towns.Count >= 3, $"three towns of NPC masters ({towns.Count})")) return;
                    a = towns[0]; b = towns[1]; c3 = towns[2];
                    if (!TravelTo(c, a)) return;
                    var I = TownPoliticsEvent.Instance;
                    c.Bag["vassals"] = JsonConvert.SerializeObject(I.Vassals);
                    c.Bag["goals"] = JsonConvert.SerializeObject(I.WarGoals);
                    c.Bag["levels"] = JsonConvert.SerializeObject(I.Levels);
                    c.Bag["stocks"] = JsonConvert.SerializeObject(I.Stocks);
                    c.Bag["held"] = JsonConvert.SerializeObject(I.HeldSpots);
                    c.Bag["masters"] = JsonConvert.SerializeObject(MapBuildPropertyEvent.Instance.TownMasters);
                    foreach (var t in ModMain.Store.Towns) budgets[t.buildData.id] = MapBuildPropertyEvent.GetBuildProperty(t);
                    foreach (var s in ModMain.Store.Schools) budgets[s.buildData.id] = MapBuildPropertyEvent.GetBuildProperty(s);
                    foreach (var id in MapBuildPropertyEvent.Instance.TownMasters.Values.SelectMany(x => x).Concat(new[] { Player.GetUnitId() }).Distinct())
                    {
                        var u = FamilyEvent.Unit(id);
                        if (u != null) lucks[id] = MapBuildPropertyEvent.IsTownMaster(u) ? 2 : MapBuildPropertyEvent.IsTownGuardian(u) ? 1 : 0;
                    }
                    I.Vassals.Clear();
                    I.WarGoals.Clear();
                    I.Levels[a.buildData.id] = 4;
                    I.Levels[b.buildData.id] = 1;
                    I.Levels[c3.buildData.id] = 1;
                    c.Info($"A {a.name} (area {a.gridData.areaBaseID}), B {b.name} (area {b.gridData.areaBaseID}), C {c3.name}");
                    CloseAll(UIType.Town);
                })
                .Step("a vassal by war", c =>
                {
                    if (a == null) return;
                    var goals = TownPoliticsEvent.GoalsAgainst(a, b);
                    c.Assert(goals.Contains("pillage") && goals.Contains("vassal"), $"goals: {string.Join(", ", goals)}");
                    TownPoliticsEvent.Instance.WarGoals[$"{a.buildData.id}>{b.buildData.id}"] = "vassal";
                    TownPoliticsEvent.OnWar(a, b);
                    c.AssertEqual(a.buildData.id, TownPoliticsEvent.OverlordOf(b)?.buildData.id, "B is the vassal of A");
                    c.Assert(!TownPoliticsEvent.CanAttack(b, c3), "a vassal starts no war");
                    c.Assert(!TownPoliticsEvent.CanAttack(a, b), "an overlord does not attack its vassal");
                    c.Assert(Math.Abs(TownPoliticsEvent.ProtectionRate(b) - Rules.PROTECTION_LIVES) < 1e-9, "the vassal defended: lives x1.3");
                    c.Assert(!TownPoliticsEvent.Instance.WarGoals.Any(), "the goal used");
                })
                .Step("a year of tribute", c =>
                {
                    if (a == null) return;
                    MapBuildPropertyEvent.AddBuildProperty(b, 100000000 - MapBuildPropertyEvent.GetBuildProperty(b));
                    var a0 = MapBuildPropertyEvent.GetBuildProperty(a);
                    var b0 = MapBuildPropertyEvent.GetBuildProperty(b);
                    var l0 = TownPoliticsEvent.BondOf(b).Loyalty;
                    TownPoliticsEvent.VassalsYear(() => 0.99);
                    var paid = b0 - MapBuildPropertyEvent.GetBuildProperty(b);
                    c.Assert(paid > 0, $"B paid {paid:#,##0}");
                    c.AssertEqual(a0 + paid, MapBuildPropertyEvent.GetBuildProperty(a), "A got it");
                    c.Info($"loyalty {l0} -> {TownPoliticsEvent.BondOf(b)?.Loyalty}");
                })
                .Step("rebellions", c =>
                {
                    if (a == null) return;
                    TownPoliticsEvent.BondOf(b).Loyalty = 0;
                    TownPoliticsEvent.Rebel(b, a, () => 0);
                    c.AssertEqual(40, TownPoliticsEvent.BondOf(b)?.Loyalty ?? -1, "crushed: a vassal again, loyalty 40");
                    TownPoliticsEvent.Rebel(b, a, () => 0.99);
                    c.Assert(!TownPoliticsEvent.IsVassal(b), "won: free");
                })
                .Step("annexed", c =>
                {
                    if (a == null) return;
                    var guard = MapBuildPropertyEvent.GetTownGuardians(a).FirstOrDefault(x => !MapBuildPropertyEvent.IsTownMaster(x) && !x.IsPlayer());
                    if (guard == null)
                    {
                        guard = Npcs.FirstOrDefault(x => !x.isDie && !MapBuildPropertyEvent.IsTownGuardian(x) && !HirePeopleEvent.IsHired(x));
                        if (guard != null) MapBuildPropertyEvent.Hire(a, guard, MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    }
                    if (!c.Assert(guard != null, "a guardian of A")) return;
                    TownPoliticsEvent.Instance.WarGoals[$"{a.buildData.id}>{b.buildData.id}"] = "annex";
                    TownPoliticsEvent.ApplyGoal(a, b);
                    c.AssertEqual(guard.GetUnitId(), MapBuildPropertyEvent.GetTownMaster(b)?.GetUnitId(), "A's guardian is the master of B");
                    c.AssertEqual(80, TownPoliticsEvent.BondOf(b)?.Loyalty ?? -1, "a vassal of A, loyalty 80");
                })
                .Step("liberated, a spot taken", c =>
                {
                    if (a == null) return;
                    TownPoliticsEvent.Instance.WarGoals[$"{c3.buildData.id}>{a.buildData.id}"] = "liberate";
                    TownPoliticsEvent.ApplyGoal(c3, a);
                    c.Assert(!TownPoliticsEvent.IsVassal(b), "C beat A: its vassal B freed");
                    if (ArtisanEvent.Enabled && ArtisanEvent.Instance.Spots.Count > 0)
                    {
                        var s = ArtisanEvent.Instance.Spots[0];
                        TownPoliticsEvent.Claim(b, s, false);
                        TownPoliticsEvent.Instance.WarGoals[$"{a.buildData.id}>{b.buildData.id}"] = "spot";
                        TownPoliticsEvent.ApplyGoal(a, b);
                        c.AssertEqual(a.buildData.id, TownPoliticsEvent.HolderOf(s), "B's spot taken by A");
                    }
                })
                .Step("a sect protects a town", c =>
                {
                    if (a == null) return;
                    var sect = ModMain.Store.Schools.FirstOrDefault(s => TownPoliticsEvent.MasterOf(s) != null);
                    if (sect == null) { c.Info("no sect"); return; }
                    TownPoliticsEvent.MakeVassal(sect, c3, true);
                    c.Assert(TownPoliticsEvent.BondOf(c3).Protectorate, "C: a protectorate");
                    c.AssertEqual(Rules.PROTECTORATE_RATE, TownPoliticsEvent.BondOf(c3).Rate, "a lighter tribute");
                    TownPoliticsEvent.OpenVassals(sect);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong), "the sect's Vassals window");
                }, 1500)
                .Step("the war goal drama", c =>
                {
                    if (a == null) return;
                    CloseAll(UIType.TextInfoLong);
                    TownPoliticsEvent.AskWarGoal(c3, a);
                    c.Assert(DramaUI() != null, "the drama of the goal");
                }, 1500)
                .Step("not now", c =>
                {
                    if (a == null) return;
                    c.Assert(ChooseOption(GameTool.LS("politics_goal_cancel")), "cancelled");
                    c.Assert(!TownPoliticsEvent.Instance.WarGoals.ContainsKey($"{a.buildData.id}>{c3.buildData.id}"), "no war");
                    TownPoliticsEvent.MakeVassal(a, b, false);
                    TownPoliticsEvent.OpenVassals(a);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong), "A's Vassals window");
                }, 1500)
                .Step("restore", c =>
                {
                    DismissDramas();
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    if (a == null) return;
                    var I = TownPoliticsEvent.Instance;
                    I.Vassals = JsonConvert.DeserializeObject<Dictionary<string, TownPoliticsEvent.Vassal>>((string)c.Bag["vassals"]);
                    I.WarGoals = JsonConvert.DeserializeObject<Dictionary<string, string>>((string)c.Bag["goals"]);
                    I.Levels = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["levels"]);
                    I.Stocks = JsonConvert.DeserializeObject<Dictionary<string, long[]>>((string)c.Bag["stocks"]);
                    I.HeldSpots = JsonConvert.DeserializeObject<Dictionary<string, string>>((string)c.Bag["held"]);
                    foreach (var t in ModMain.Store.Towns) if (budgets.TryGetValue(t.buildData.id, out var v)) MapBuildPropertyEvent.AddBuildProperty(t, v - MapBuildPropertyEvent.GetBuildProperty(t));
                    foreach (var s in ModMain.Store.Schools) if (budgets.TryGetValue(s.buildData.id, out var v)) MapBuildPropertyEvent.AddBuildProperty(s, v - MapBuildPropertyEvent.GetBuildProperty(s));
                    MapBuildPropertyEvent.Instance.TownMasters = JsonConvert.DeserializeObject<Dictionary<string, List<string>>>((string)c.Bag["masters"]);
                    foreach (var kv in lucks)
                    {
                        var u = FamilyEvent.Unit(kv.Key);
                        if (u == null) continue;
                        u.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                        u.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                        if (kv.Value == 2) u.AddLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                        else if (kv.Value == 1) u.AddLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    }
                    MapBuildPropertyEvent.ResetCaches();
                    c.AssertEqual(budgets[a.buildData.id], MapBuildPropertyEvent.GetBuildProperty(a), "budget of A restored");
                });
        }
    }
}
