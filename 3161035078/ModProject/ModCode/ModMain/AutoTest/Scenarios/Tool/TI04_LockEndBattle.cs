using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Mod;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-04 (investigation, a tool: runs only with -Scenario TI-04): what the battle end lock of the game
    /// (SceneBattle.battleEnd.lockEndBattle, BattleEndMgr) holds, for a lock of ModLib's drama queue (a battle kept until
    /// its queued dramas are read). A duel started by code: (A) the lock on, every enemy killed: does the battle end by
    /// itself? (B) the lock off: does it end then, or must BattleEnd be called? (C) the lock on again, BattleEnd(true)
    /// called: does the lock hold BattleEnd itself? (D) the lock off. The states go to the checks (Info) of the run;
    /// the battle is ended by BattleEnd(true) at the end when it still runs.
    /// </summary>
    public class TI04_LockEndBattle : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TI-04";

        private static BattleEndMgr End => ModBattleEvent.SceneBattle?.battleEnd;

        private static int EnemiesAlive => !InBattle ? 0 : ModBattleEvent.BattleUnits.ToArray().Count(x => !x.isDie && x.data.unitType == UnitType.Monst);

        private static string State()
        {
            var e = End;
            if (e == null) return $"no battle end manager (in battle {InBattle}, on the map {OnMap})";
            return $"isEnd {e.isEnd}, isWin {e.isWin}, lock {e.lockEndBattle}, wait {e.battleEndWaitTime}, end UI {e.openBattleEndUI}, " +
                $"down time {e.battleDownTime}; enemies alive {EnemiesAlive}, in battle {InBattle}, on the map {OnMap}";
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            WorldUnitBase npc = null;
            var lock0 = false;
            return new Scenario { Id = Id, Feature = "Autotest", Title = "Investigation: the battle end lock of the game (lockEndBattle)", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("start a duel", c =>
                {
                    DismissDramas();
                    npc = Npcs.Where(x => !HirePeopleEvent.IsHired(x) && !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    g.world.battle.IntoBattle(npc, MapBuildPropertyEvent.CATCH_SNEAKY_DUNGEON_ID, battleData: new WorldBattleData { npcUnit = npc });
                })
                .Wait("battle loaded", c => { if (npc == null) return true; StartBattle(); ProtectPlayer(); return InBattle && ModBattleEvent.BattleUnits.ToArray().Any(x => x.IsWorldUnit() && !x.IsPlayer()); }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("A: lock on, the enemies killed", c =>
                {
                    if (End == null) return;
                    ProtectPlayer();
                    lock0 = End.lockEndBattle;
                    c.Info($"before: {State()}");
                    End.lockEndBattle = true;
                    foreach (var u in ModBattleEvent.BattleUnits.ToArray().Where(x => !x.isDie && x.data.unitType == UnitType.Monst))
                        c.Info($"kill {u.data.unitType}: {PlayerKill(u)}");
                    c.Info($"just after the kills: {State()}");
                }, 1000)
                .Step("A: 6 s later", c =>
                {
                    ProtectPlayer();
                    c.Info($"A (locked, no enemy left): {State()}");
                    c.Bag["A"] = End?.isEnd ?? true;
                    c.Snap("A: locked, no enemy");
                }, 6000)
                .Step("B: lock off", c =>
                {
                    if (End == null || End.isEnd) return;
                    End.lockEndBattle = false;
                    c.Info($"just after the unlock: {State()}");
                }, 500)
                .Step("B: 6 s later", c =>
                {
                    ProtectPlayer();
                    c.Info($"B (unlocked): {State()}");
                    c.Bag["B"] = End?.isEnd ?? true;
                    c.Snap("B: unlocked");
                }, 6000)
                .Step("C: lock on, BattleEnd(true) called", c =>
                {
                    if (End == null || End.isEnd) return;
                    End.lockEndBattle = true;
                    EndBattle(true);
                    c.Info($"just after BattleEnd(true) while locked: {State()}");
                }, 500)
                .Step("C: 6 s later", c =>
                {
                    ProtectPlayer();
                    c.Info($"C (locked, BattleEnd called): {State()}");
                    c.Snap("C: locked, BattleEnd called");
                }, 6000)
                .Step("D: lock off", c =>
                {
                    if (End == null || End.isEnd) return;
                    End.lockEndBattle = false;
                }, 6000)
                .Step("D: result", c =>
                {
                    c.Info($"D (unlocked after BattleEnd): {State()}");
                    var a = c.Bag.ContainsKey("A") && (bool)c.Bag["A"];
                    var b = c.Bag.ContainsKey("B") && (bool)c.Bag["B"];
                    c.Info($"summary: the battle ended by itself while locked: {a}; after the unlock: {b}");
                    if (End != null) End.lockEndBattle = lock0;
                    if (InBattle && End != null && !End.isEnd) { c.Info("still running: BattleEnd(true)"); EndBattle(true); }
                }, 1500)
                .Wait("back to the map", c => npc == null || LeaveBattle(), 90000, 2000)
                .Step("done", c => { if (npc != null) c.Assert(OnMap, "back on the world map"); }, 1000);
        }
    }
}
