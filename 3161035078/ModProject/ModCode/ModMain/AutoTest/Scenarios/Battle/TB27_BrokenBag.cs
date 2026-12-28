using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using UnhollowerBaseLib;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using static MOD_nE7UL2.AutoTest.LossTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-27 (BattleRewardEventV2, WUnitHelper.TryRemoveUnitProp of ModLib): a bag the game cannot take an item from (a
    /// NullReferenceException in UnitDataProps.DelPropsItem, a report: the rest of the death was skipped). Which cache of the
    /// bag makes it throw (an NPC), then a duel lost with LostItemWhenDie and such a bag: no item doubled, the later parts of
    /// the death done.
    /// </summary>
    public class TB27_BrokenBag : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TB-27";

        /// <summary>Runs an action with a cache of the bag null, then puts the cache back (kept alive by its wrapper).</summary>
        private static void WithoutCache(DataUnit.UnitDataProps bag, string field, Action act)
        {
            var byId = bag._allPropsTab;
            var bySoleId = bag._allProsSoleIDTab;
            Il2CppWriteHelper.SetField(bag, field, (Il2CppObjectBase)null);
            try { act(); }
            finally { Il2CppWriteHelper.SetField(bag, field, field == "_allPropsTab" ? (Il2CppObjectBase)byId : bySoleId); }
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            string broken = null;
            return new Scenario { Id = "TB-27", Feature = "BattleRewardEventV2", Title = "Battle lost with a bag the game fails on: nothing doubled, the rest of the death done", Overlay = false }
                .Step("the game on such a bag", c =>
                {
                    var npc = Npcs.FirstOrDefault(x => !x.isDie && x.data?.unitData?.propData?._allPropsTab != null);
                    if (!c.Assert(npc != null, "an NPC")) return;
                    // one kind a try: an item half taken by the game leaves the caches of its kind wrong
                    var herbs = new Queue<int>(g.conf.itemProps._allConfList.ToArray().Where(x => x.IsHerbItem() != null && x.sale > 0 && x.isOverlay == 1 && npc.GetUnitPropCount(x.id) == 0).Take(5).Select(x => x.id));
                    if (!c.AssertEqual(5, herbs.Count, "5 herbs the NPC has not")) return;
                    var herb = herbs.Dequeue();
                    var bag = npc.data.unitData.propData;
                    npc.AddUnitProp(herb, 1);
                    var intact = npc.GetUnitProps(herb).First();
                    c.Assert(npc.TryRemoveUnitProp(intact) && npc.GetUnitPropCount(herb) == 0, "intact bag: item removed, true");
                    c.Assert(!npc.TryRemoveUnitProp(intact) && !npc.TryRemoveUnitProp(null), "an item not in the bag, no item: false");
                    foreach (var field in new[] { "_allPropsTab", "_allProsSoleIDTab" })
                    {
                        foreach (var guarded in new[] { false, true })
                        {
                            herb = herbs.Dequeue();
                            npc.AddUnitProp(herb, 3);
                            var item = npc.GetUnitProps(herb).First();
                            var soleId = item.soleID;
                            var error = "ok";
                            var removed = false;
                            WithoutCache(bag, field, () =>
                            {
                                try { if (guarded) removed = npc.TryRemoveUnitProp(item); else npc.RemoveUnitProp(soleId); }
                                catch (Exception ex) { error = ex.ToString(); }
                            });
                            var left = bag.allProps.ToArray().Any(p => p != null && p.soleID == soleId);
                            c.Info($"no {field}, {(guarded ? "TryRemoveUnitProp" : "RemoveUnitProp")}: {string.Join(" | ", error.Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).Take(5))}; item {(left ? "still in" : "out of")} the bag, count {item.propsCount}");
                            if (guarded)
                            {
                                c.AssertEqual("ok", error, $"no {field}: TryRemoveUnitProp does not throw");
                                c.AssertEqual(!left, removed, $"no {field}: the result tells whether the item left the bag");
                                if (left) c.AssertEqual(3, item.propsCount, $"no {field}: the item that stays keeps its count");
                            }
                            // MelonLoader 0.5.4 shows no frame of the game (UnitDataProps.DelPropsItem in the report, 0.6+), only DataProps.DelProps
                            else if (error.Contains("NullReferenceException") && error.Contains("DataProps.DelProps")) broken = broken ?? field;
                            if (left) bag.allProps.Remove(item);
                            bag.Init(bag.unitInfo);
                        }
                    }
                    c.Assert(broken != null, $"the error of the report (NullReferenceException in DelProps) with a missing cache: {broken}");
                })
                .Step("setup", c =>
                {
                    if (SetupLoss(c, lostItem: true) == null) return;
                    // the items of the player are put back at the end
                    c.Bag["items"] = Player.GetUnitProps().Where(p => p != null).ToList();
                    var ids = g.conf.itemProps._allConfList.ToArray().Where(x => x.IsHerbItem() != null && x.sale > 0).Take(5).Select(x => x.id).ToArray();
                    foreach (var id in ids) Player.AddUnitProp(id, 1);
                    c.Bag["ids"] = ids;
                    c.Bag["sum"] = ids.Select(id => Player.GetUnitPropCount(id) + LossNpc(c).GetUnitPropCount(id)).ToArray();
                })
                .Step("start duel", c => { if (LossNpc(c) != null) StartRealDuel(LossNpc(c)); })
                .Wait("battle loaded", c => { if (LossNpc(c) == null) return true; StartBattle(); return InBattle; }, 90000, 1000)
                .Wait("battle started", c => LossNpc(c) == null || StartBattle(), 60000, 1000)
                .Step("player dies", c =>
                {
                    var npc = LossNpc(c);
                    if (npc == null || broken == null || !InBattle) { c.Skip("no battle or no broken bag"); return; }
                    var p = ModLib.Mod.ModBattleEvent.PlayerUnit;
                    string State() => $"player bag {Player.data.unitData.propData.allProps.Count}, herbs {string.Join("/", ((int[])c.Bag["ids"]).Select(id => Player.GetUnitPropCount(id)))}; killer bag {npc.data.unitData.propData.allProps.Count}, herbs {string.Join("/", ((int[])c.Bag["ids"]).Select(id => npc.GetUnitPropCount(id)))}";
                    c.Info($"before the death: {State()}");
                    var intim = Player.data.unitData.relationData.GetIntim(npc.GetUnitId());
                    p.DelState(UnitStateType.NotDie);
                    WithoutCache(Player.data.unitData.propData, broken, () =>
                    {
                        p.Die(true, new MartialTool.HitData(BattleUnitOf(npc) ?? p, null, 0, 1, p.data.hp + p.data.maxHP.value));
                        c.Info($"after the death, cache {(Player.data.unitData.propData._allPropsTab == null ? "still missing" : "made again by the game")}: {State()}");
                    });
                    c.Info($"cache put back: {State()}");
                    c.Assert(p.isDie, "player unit killed by the opponent");
                    var ids = (int[])c.Bag["ids"];
                    var now = ids.Select(id => Player.GetUnitPropCount(id) + npc.GetUnitPropCount(id)).ToArray();
                    c.AssertEqual(string.Join(", ", (int[])c.Bag["sum"]), string.Join(", ", now), "no item doubled or gone (player + killer)");
                    c.Assert(Player.data.unitData.relationData.GetIntim(npc.GetUnitId()) < intim, "the parts after the items done: the dead hates the killer");
                }, 1500)
                .Wait("back to the map", c => LossNpc(c) == null || LeaveBattle(), 120000, 2000)
                .Step("restore", c =>
                {
                    if (c.Bag.TryGetValue("items", out var o))
                    {
                        // the caches of the bag built again from its items
                        Player.data.unitData.propData.Init(Player.data.unitData.propData.unitInfo);
                        var had = (List<DataProps.PropsData>)o;
                        var have = new HashSet<string>(Player.GetUnitProps().Where(p => p != null).Select(p => p.soleID));
                        foreach (var p in had)
                            if (!have.Contains(p.soleID)) { try { Player.AddUnitProp(p); } catch (Exception ex) { c.Info($"item {p.propsID} not given back: {ex.Message}"); } }
                    }
                    c.Assert(OnMap, "player back on the world map");
                    RestoreAfterLoss(c);
                }, 2000);
        }
    }
}
