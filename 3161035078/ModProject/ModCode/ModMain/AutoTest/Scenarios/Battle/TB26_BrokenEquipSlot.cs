using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using static MOD_nE7UL2.AutoTest.LossTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-26 (EquipRepairHelper, ModLib; BattleRewardEventV2): an equipment slot naming an item that is gone. The game throws
    /// on it when it builds the equipment (measured on an NPC, caught), on the player this stopped the load of the map after a
    /// battle (a report: the loading screen forever). A duel lost with LostItemWhenDie and such a slot: back on the map, the
    /// slot emptied, no slot names a lost item.
    /// </summary>
    public class TB26_BrokenEquipSlot : IScenarioDefinition
    {
        private const string MISSING = "TB26_missing";

        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TB-26";

        /// <summary>Equipment slots of a unit whose item is not in its bag.</summary>
        private static List<string> Broken(WorldUnitBase u)
        {
            var bag = new HashSet<string>(u.data.unitData.propData.allProps.ToArray().Where(p => p != null).Select(p => p.soleID ?? string.Empty));
            return u.data.unitData.equips.Where(s => !string.IsNullOrEmpty(s) && !bag.Contains(s)).ToList();
        }

        private static string Try(Action act)
        {
            try { act(); return "ok"; }
            catch (Exception ex) { return string.Join(" | ", ex.ToString().Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).Take(8)); }
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TB-26", Feature = "BattleRewardEventV2", Title = "Equipment slot without its item: the map still loads after a battle", Overlay = false }
                .Step("the game on such a slot", c =>
                {
                    c.Assert(EquipRepairHelper.IsPatched, "MapWorldMgr.Init watched");
                    var geared = Npcs.Where(x => !x.isDie && x.data?.unitData?.equips != null && x.data.unitData.propData?.allProps != null && x.data.unitData.equips.Any(s => !string.IsNullOrEmpty(s))).ToList();
                    c.Info($"{geared.Count} NPCs with equipment, {geared.Count(x => Broken(x).Count > 0)} with a slot whose item is not in the bag");
                    c.Info($"player slots: [{string.Join(", ", Player.data.unitData.equips.Select(s => s == null ? "null" : $"'{s}'"))}]");
                    c.AssertEqual(0, Player.RepairEquips().Count, "intact player: nothing emptied");
                    if (!c.Assert(geared.Count > 0, "an NPC with equipment")) return;
                    var npc = geared.First();
                    var equips = npc.data.unitData.equips;
                    var slot = Enumerable.Range(0, equips.Length).First(i => !string.IsNullOrEmpty(equips[i]));
                    var soleId = equips[slot];
                    var item = npc.GetUnitProps().FirstOrDefault(p => p != null && p.soleID == soleId);
                    c.AssertEqual(0, npc.RepairEquips().Count, "intact NPC: nothing emptied");
                    c.Info($"CreateEquip of a missing item: {Try(() => npc.CreateEquip<WorldUnitEquipPropsEquip>(MISSING))}");
                    if (item != null)
                    {
                        var id = item.propsID;
                        item.propsID = 987654321;
                        c.Info($"CreateEquip of an item without config: {Try(() => npc.CreateEquip<WorldUnitEquipPropsEquip>(soleId))}");
                        c.AssertEqual("ok", Try(() => npc.UpdateConf()), "UpdateConf: the game accepts an item without config");
                        c.AssertEqual(0, npc.RepairEquips().Count, "such an item stays equipped");
                        item.propsID = id;
                    }
                    Il2CppWriteHelper.SetItem(equips, slot, MISSING);
                    var error = Try(() => npc.UpdateConf());
                    c.Info($"UpdateConf with a missing item: {error}");
                    c.Assert(error.Contains("NullReferenceException"), "the error of the report: UpdateConf throws on a missing item");
                    c.AssertEqual(1, npc.RepairEquips().Count, "the slot of a missing item is emptied");
                    c.AssertEqual("ok", Try(() => npc.UpdateConf()), "UpdateConf after the repair");
                    Il2CppWriteHelper.SetItem(equips, slot, soleId);
                })
                .Step("setup", c =>
                {
                    SetupLoss(c, lostItem: true);
                    c.Bag["repaired"] = EquipRepairHelper.RepairedCount;
                    // the test character wears nothing: a sellable ring in its first slot
                    var before = Player.data.unitData.equips.ToArray();
                    var ring = g.conf.ringBase._allConfList.ToArray().Select(r => g.conf.itemProps.GetItem(r.id)).FirstOrDefault(p => p != null && p.sale > 0);
                    if (c.Assert(ring != null, "a sellable ring"))
                    {
                        var had = new HashSet<string>(Player.GetUnitProps().Select(p => p.soleID));
                        Player.AddUnitProp(ring.id, 1);
                        var worn = Player.GetUnitProps(ring.id).ToArray().FirstOrDefault(p => !had.Contains(p.soleID));
                        if (c.Assert(worn != null, $"ring {ring.id} in the bag"))
                        {
                            c.Bag["ring"] = worn.soleID;
                            Il2CppWriteHelper.SetItem(Player.data.unitData.equips, 0, worn.soleID);
                            c.Assert(Player.GetEquippedProps().Any(p => p.soleID == worn.soleID), "the ring is worn");
                        }
                    }
                    c.Info($"player equipment: {string.Join(", ", Player.GetEquippedProps().Select(p => $"{p.soleID} ({p.propsID}, sale {p.propsInfoBase?.sale})"))}");
                    // the items of the player are put back at the end
                    c.Bag["equips"] = before;
                    c.Bag["items"] = Player.GetUnitProps().ToArray().Where(p => p != null && !(c.Bag.ContainsKey("ring") && p.soleID == (string)c.Bag["ring"])).ToList();
                })
                .Step("start duel", c => { if (LossNpc(c) != null) StartRealDuel(LossNpc(c)); })
                .Wait("battle loaded", c => { if (LossNpc(c) == null) return true; StartBattle(); return InBattle; }, 90000, 1000)
                .Wait("battle started", c => LossNpc(c) == null || StartBattle(), 60000, 1000)
                .Step("player dies", c =>
                {
                    var npc = LossNpc(c);
                    if (npc == null || !InBattle) return;
                    var p = ModLib.Mod.ModBattleEvent.PlayerUnit;
                    p.DelState(UnitStateType.NotDie);
                    p.Die(true, new MartialTool.HitData(BattleUnitOf(npc) ?? p, null, 0, 1, p.data.hp + p.data.maxHP.value));
                    c.Assert(p.isDie, "player unit killed by the opponent");
                    c.AssertEqual(0, Broken(Player).Count, "no slot names a lost item");
                    if (c.Bag.TryGetValue("ring", out var ring))
                        c.Info($"worn ring {(Player.GetUnitProps().ToArray().Any(q => q.soleID == (string)ring) ? "kept (luck)" : "lost")}, slot 0 '{Player.data.unitData.equips[0]}'");
                    c.Info($"slots emptied by ModLib, not by the game, in the loss: {EquipRepairHelper.RepairedCount - (int)c.Bag["repaired"]}");
                    // a slot broken by anything else (another mod)
                    Il2CppWriteHelper.SetItem(Player.data.unitData.equips, 0, MISSING);
                    c.AssertEqual(1, Broken(Player).Count, "a slot names an item that does not exist");
                }, 1500)
                .Wait("back to the map", c => LossNpc(c) == null || LeaveBattle(), 120000, 2000)
                .Step("on the map", c =>
                {
                    if (LossNpc(c) == null) return;
                    c.Assert(OnMap, "player back on the world map");
                    c.Assert(!g.ui.HasUI(UIType.Loading), "no loading screen left");
                    c.AssertEqual(0, Broken(Player).Count, "the broken slot emptied before the map was built");
                }, 2000)
                .Step("restore", c =>
                {
                    if (c.Bag.TryGetValue("items", out var o))
                    {
                        if (c.Bag.TryGetValue("ring", out var ring) && Player.GetUnitProps().ToArray().Any(p => p.soleID == (string)ring))
                            Player.RemoveUnitProp((string)ring);
                        var have = new HashSet<string>(Player.GetUnitProps().Where(p => p != null).Select(p => p.soleID));
                        foreach (var p in (List<DataProps.PropsData>)o)
                            if (!have.Contains(p.soleID)) { try { Player.AddUnitProp(p); } catch (Exception ex) { c.Info($"item {p.propsID} not given back: {ex.Message}"); } }
                        var bag = new HashSet<string>(Player.GetUnitProps().Where(p => p != null).Select(p => p.soleID));
                        var before = (string[])c.Bag["equips"];
                        for (var i = 0; i < before.Length; i++)
                            Il2CppWriteHelper.SetItem(Player.data.unitData.equips, i, before[i] != null && bag.Contains(before[i]) ? before[i] : string.Empty);
                    }
                    RestoreAfterLoss(c);
                });
        }
    }
}
