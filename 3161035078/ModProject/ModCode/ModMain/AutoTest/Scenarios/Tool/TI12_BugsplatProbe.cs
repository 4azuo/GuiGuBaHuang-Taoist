using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Mod;
using System;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-12 (investigation, a tool: runs only with -Scenario TI-12): which state of a unit makes the game throw the
    /// NullReferenceException of the BugSplat reports. A: the bag of an NPC broken one way at a time (an equipped item not
    /// in the bag, an item whose id has no config, a null item, a null slot, no bag), then the game's
    /// UnitDataProps.GetEquipProps (groups 6: a unit entering a battle / a hit) and WorldUnitData.RewardPropMoney (the
    /// money of UnitTypeEvent) called; every state restored. B: in a duel, the MP of the player emptied, then AddMP of the
    /// game called: does it raise a hit (UnitHitDynIntHandler) inside, the loop of the StackOverflow reports 36-39
    /// (BattleModifyEvent.HitHandlerCalls / NestedHits). Changes the save (restored by run-autotest.ps1).
    /// </summary>
    public class TI12_BugsplatProbe : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TI-12";

        /// <summary>The game's calls on a unit: "ok (n)" or the exception.</summary>
        private static string Calls(WorldUnitBase u)
        {
            string equip, money;
            try { equip = $"ok ({u.data.unitData.propData.GetEquipProps(true, true)?.Count})"; }
            catch (Exception ex) { equip = $"{ex.GetType().Name}: {ex.Message.Split('\n')[0]}"; }
            try { u.data.RewardPropMoney(1); u.data.RewardPropMoney(-1); money = "ok"; }
            catch (Exception ex) { money = $"{ex.GetType().Name}: {ex.Message.Split('\n')[0]}"; }
            return $"GetEquipProps {equip}; RewardPropMoney {money}";
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            WorldUnitBase npc = null;
            return new Scenario { Id = "TI-12", Feature = "Autotest", Title = "Investigation: states of a unit behind the BugSplat errors", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("A: bag of an NPC broken one way at a time", c =>
                {
                    DismissDramas();
                    npc = Npcs.Where(x => !x.isDie && x.data.unitData.equips != null && x.data.unitData.equips.Any(s => !string.IsNullOrEmpty(s))).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC with equipment")) return;
                    var d = npc.data.unitData;
                    var props = d.propData;
                    c.Info($"NPC {npc.GetUnitId()}: equips [{string.Join(", ", d.equips)}], {props.allProps.Count} items");
                    var baseline = Calls(npc);
                    c.Info($"intact: {baseline}");
                    c.Assert(baseline.StartsWith("GetEquipProps ok") && baseline.EndsWith("RewardPropMoney ok"), "intact unit: both calls work");

                    var slot = Enumerable.Range(0, d.equips.Length).First(i => !string.IsNullOrEmpty(d.equips[i]));
                    var soleId = d.equips[slot];
                    var item = props.allProps.ToArray().FirstOrDefault(p => p != null && p.soleID == soleId);

                    // 1. an equipped item no longer in the bag (taken out without unequipping it)
                    if (item != null)
                    {
                        props.allProps.Remove(item);
                        c.Info($"1. equipped item {soleId} not in the bag: {Calls(npc)}");
                        props.allProps.Add(item);
                    }
                    // 2. an equipped item whose id has no config (a mod removed)
                    if (item != null)
                    {
                        var id = item.propsID;
                        item.propsID = 987654321;
                        c.Info($"2. equipped item {soleId} with an unknown id: {Calls(npc)}");
                        item.propsID = id;
                    }
                    // 3. an item of the bag (not equipped) with an unknown id
                    var other = props.allProps.ToArray().FirstOrDefault(p => p != null && p.soleID != soleId);
                    if (other != null)
                    {
                        var id = other.propsID;
                        other.propsID = 987654321;
                        c.Info($"3. an item of the bag with an unknown id: {Calls(npc)}");
                        other.propsID = id;
                    }
                    // 4. a null item in the bag
                    props.allProps.Add(null);
                    c.Info($"4. a null item in the bag: {Calls(npc)}");
                    props.allProps.RemoveAt(props.allProps.Count - 1);
                    // 5. a null equipment slot
                    Il2CppWriteHelper.SetItem(d.equips, slot, null);
                    c.Info($"5. a null equipment slot: {Calls(npc)}");
                    Il2CppWriteHelper.SetItem(d.equips, slot, soleId);
                    // 6. an equipment slot naming an item that does not exist
                    Il2CppWriteHelper.SetItem(d.equips, slot, "TI12_missing");
                    c.Info($"6. an equipment slot naming no item: {Calls(npc)}");
                    Il2CppWriteHelper.SetItem(d.equips, slot, soleId);
                    // 7. no bag list
                    var list = props.allProps;
                    Il2CppWriteHelper.SetField(props, "allProps", (Il2CppSystem.Object)null);
                    c.Info($"7. no bag list: {Calls(npc)}");
                    Il2CppWriteHelper.SetField(props, "allProps", list);
                    // 8. the bag without its unit info (back reference of UnitDataProps)
                    var info = props.unitInfo;
                    Il2CppWriteHelper.SetField(props, "unitInfo", (Il2CppSystem.Object)null);
                    c.Info($"8. bag without its unit info: {Calls(npc)}");
                    Il2CppWriteHelper.SetField(props, "unitInfo", info);
                    // 9. the bag without its world unit (cached back reference)
                    var owner = props._unit;
                    Il2CppWriteHelper.SetField(props, "_unit", (Il2CppSystem.Object)null);
                    c.Info($"9. bag without its world unit: {Calls(npc)}");
                    Il2CppWriteHelper.SetField(props, "_unit", owner);
                    // 10-12. the caches of the bag (by id, by soleID) missing, the unit without its bag
                    foreach (var field in new[] { "_allPropsTab", "_allProsSoleIDTab" })
                    {
                        var ptr = UnhollowerBaseLib.IL2CPP.Il2CppObjectBaseToPtrNotNull(props);
                        var f = UnhollowerBaseLib.IL2CPP.GetIl2CppField(UnhollowerBaseLib.IL2CPP.il2cpp_object_get_class(ptr), field);
                        if (f == IntPtr.Zero) { c.Info($"{field}: no field"); continue; }
                        var at = IntPtr.Add(ptr, (int)UnhollowerBaseLib.IL2CPP.il2cpp_field_get_offset(f));
                        var keep = System.Runtime.InteropServices.Marshal.ReadIntPtr(at);
                        UnhollowerBaseLib.IL2CPP.il2cpp_gc_wbarrier_set_field(ptr, at, IntPtr.Zero);
                        c.Info($"bag without its cache {field}: {Calls(npc)}");
                        UnhollowerBaseLib.IL2CPP.il2cpp_gc_wbarrier_set_field(ptr, at, keep);
                    }
                    Il2CppWriteHelper.SetField(d, "propData", (Il2CppSystem.Object)null);
                    c.Info($"unit without its bag: {Calls(npc)}");
                    Il2CppWriteHelper.SetField(d, "propData", props);
                    var after = Calls(npc);
                    c.Info($"restored: {after}");
                    c.AssertEqual(baseline, after, "unit restored");
                })
                .Step("C: an NPC that died, one destroyed", c =>
                {
                    var two = Npcs.Where(x => !x.isDie && x != npc && x.data.unitData.equips != null && x.data.unitData.equips.Any(s => !string.IsNullOrEmpty(s))).Take(2).ToList();
                    if (!c.Assert(two.Count == 2, "two NPCs with equipment")) return;
                    var dead = two[0];
                    c.Info($"before Die of {dead.GetUnitId()}: {Calls(dead)}");
                    try { dead.Die(); } catch (Exception ex) { c.Info($"Die: {ex.Message.Split('\n')[0]}"); }
                    c.Info($"after Die (isDie {dead.isDie}, unitInfo {(dead.data?.unitData?.propData?.unitInfo == null ? "null" : "set")}): {Calls(dead)}");
                    var gone = two[1];
                    c.Info($"before Destroy of {gone.GetUnitId()}: {Calls(gone)}");
                    try { gone.Destroy(); } catch (Exception ex) { c.Info($"Destroy: {ex.Message.Split('\n')[0]}"); }
                    string state;
                    try { state = $"isDie {gone.isDie}, data {(gone.data == null ? "null" : "set")}, unitInfo {(gone.data?.unitData?.propData?.unitInfo == null ? "null" : "set")}"; }
                    catch (Exception ex) { state = ex.GetType().Name; }
                    c.Info($"after Destroy ({state}): {Calls(gone)}");
                    DismissDramas();
                })
                .Step("E: units with a bag never initialized (unitInfo / caches null)", c =>
                {
                    string Bag(WorldUnitBase u)
                    {
                        var p = u?.data?.unitData?.propData;
                        if (p == null) return "no bag";
                        var ptr = UnhollowerBaseLib.IL2CPP.Il2CppObjectBaseToPtrNotNull(p);
                        var cls = UnhollowerBaseLib.IL2CPP.il2cpp_object_get_class(ptr);
                        bool Null(string field)
                        {
                            var f = UnhollowerBaseLib.IL2CPP.GetIl2CppField(cls, field);
                            return f != IntPtr.Zero && System.Runtime.InteropServices.Marshal.ReadIntPtr(IntPtr.Add(ptr, (int)UnhollowerBaseLib.IL2CPP.il2cpp_field_get_offset(f))) == IntPtr.Zero;
                        }
                        var bad = new[] { "unitInfo", "_allPropsTab", "_allProsSoleIDTab" }.Where(Null).ToList();
                        return bad.Count == 0 ? "ok" : "null " + string.Join(", ", bad);
                    }
                    var all = g.world.unit.GetUnits().ToArray().Where(x => x != null).ToList();
                    var broken = all.Select(u => Tuple.Create(u, Bag(u))).Where(t => t.Item2 != "ok").ToList();
                    c.Info($"{all.Count} units of the world, {broken.Count} with a bag not initialized");
                    foreach (var t in broken.Take(10)) c.Info($"  {t.Item1.GetUnitId()} (dead {t.Item1.isDie}): {t.Item2}");
                    // a new NPC made by the game as Taoist makes them in the month (FamilyEvent.GrowUp, NpcAutoEvent, StoryCasting)
                    var made = g.world.run.npc.AddUnit(1, 1)?.ToArray()?.FirstOrDefault();
                    if (made != null)
                    {
                        c.Info($"new NPC {made.GetUnitId()} right after AddUnit: bag {Bag(made)}; {Calls(made)}");
                        var mine = made;
                        ModDelayEvent.Instance.DelayEvent(TimeSkipEvent.Instance, () => DebugHelper.WriteLine($"TI-12: new NPC {mine.GetUnitId()} a frame later: bag {Bag(mine)}; {Calls(mine)}"), 50);
                    }
                    else c.Info("AddUnit made no NPC");
                }, 1000)
                .Step("D: teleport to every place of the trainer page (UpdateAllUI)", c =>
                {
                    DismissDramas();
                    if (TrainerEvent.Instance == null) { c.Info("trainer off in this save: no teleport page"); return; }
                    var home = Player.GetUnitPos();
                    var builds = TrainerEvent.Instance.TeleBuilds();
                    var failed = new System.Collections.Generic.List<string>();
                    var checkedN = 0;
                    foreach (var b in builds)
                    {
                        string where;
                        try
                        {
                            var pts = b.GetOpenBuildPoints();
                            if (pts == null || pts.Count == 0) { failed.Add($"{b.name} (area {b.gridData?.areaBaseID}): no open point"); continue; }
                            where = $"{b.name} (area {b.gridData.areaBaseID}, {pts[0].x}_{pts[0].y}, in world {g.world.build.GetBuild(b.buildData.id) != null})";
                            Player.data.unitData.SetPoint(pts[0]);
                        }
                        catch (Exception ex) { failed.Add($"{b.name}: point {ex.GetType().Name}"); continue; }
                        checkedN++;
                        try { SceneType.map?.world?.UpdateAllUI(); }
                        catch (Exception ex) { failed.Add($"{where}: UpdateAllUI {ex.GetType().Name}: {ex.Message.Split('\n')[0]}"); }
                    }
                    Player.data.unitData.SetPoint(home);
                    try { SceneType.map?.world?.UpdateAllUI(); } catch (Exception ex) { c.Info($"back home: {ex.Message.Split('\n')[0]}"); }
                    c.Info($"{builds.Count} places, {checkedN} teleports, {failed.Count} failing");
                    foreach (var f in failed.Take(20)) c.Info(f);
                    c.AssertEqual(home, Player.GetUnitPos(), "player back home");
                })
                .Step("B: duel", c =>
                {
                    npc = Npcs.Where(x => !HirePeopleEvent.IsHired(x) && !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    g.world.battle.IntoBattle(npc, MapBuildPropertyEvent.CATCH_SNEAKY_DUNGEON_ID, battleData: new WorldBattleData { npcUnit = npc });
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || (InBattle && ModBattleEvent.BattleUnits.ToArray().Any(x => x.IsWorldUnit() && !x.IsPlayer())); }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("B: AddMP of the game raises a hit?", c =>
                {
                    if (!InBattle) return;
                    ProtectPlayer();
                    var me = BattleUnitOf(Player)?.data?.TryCast<UnitDataHuman>();
                    if (!c.Assert(me != null, "battle data of the player")) return;
                    foreach (var mp in new[] { me.maxMP.value, 0 })
                    {
                        me.mp = mp;
                        var calls = BattleModifyEvent.HitHandlerCalls;
                        var nested = BattleModifyEvent.NestedHits;
                        var hp = me.hp;
                        string err = null;
                        try { me.AddMP(-10); } catch (Exception ex) { err = ex.Message.Split('\n')[0]; }
                        c.Info($"MP {mp} -> AddMP(-10): MP {me.mp}, HP {hp} -> {me.hp}, hits raised {BattleModifyEvent.HitHandlerCalls - calls} (nested {BattleModifyEvent.NestedHits - nested}){(err == null ? "" : $", error {err}")}");
                    }
                    me.mp = me.maxMP.value;
                }, 2000)
                .Step("win", c => { if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000);
        }
    }
}
