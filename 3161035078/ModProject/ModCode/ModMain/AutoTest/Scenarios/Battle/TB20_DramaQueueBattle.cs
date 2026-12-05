using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-20 (ModLib DramaHelper, battle started by code): the drama queue across a battle. A drama queued on the map
    /// (behind a drama of the game) waits through the battle and opens back on the map; a drama queued in the battle
    /// opens in the battle, not held behind the drama of the map (a drama in a battle pauses the step timers: the runner
    /// answers it after DramaTimeoutSec, the drama counter of DramaHelper tells what opened meanwhile).
    /// </summary>
    public class TB20_DramaQueueBattle : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TB-20";

        private static readonly UIType.UITypeBase[] DRAMAS = { UIType.DramaDialogue, UIType.DramaFortuitous, UIType.DramaHerdNPC, UIType.DramaDialogueBigTexture, UIType.DramaBigTexture };

        private static void CloseDramas()
        {
            foreach (var t in DRAMAS)
                if (g.ui.HasUI(t)) g.ui.CloseUI(t);
        }

        /// <summary>Opens a drama at once, as the game does (not queued).</summary>
        private static void OpenNow(string text)
        {
            DramaHelper.QueueDramas = false;
            try { Open(text); }
            finally { DramaHelper.QueueDramas = true; }
        }

        // type-1 dialogue with the player: the kind of drama a battle shows (stalkers, NPCs joining...)
        private static void Open(string text) => DramaHelper.OpenDrama1(text, new List<string> { "OK" }, null, Player, null);

        private static bool Shows(string text) => DramaHelper.GetOpenDrama() != null && DramaText().Contains(text);

        // holds the drama queue (a mod's busy check) while the held battle is checked
        private static bool _holdQueue;
        private static readonly Func<bool> HoldQueue = () => _holdQueue;

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            WorldUnitBase npc = null;
            return new Scenario { Id = "TB-20", Feature = "DramaHelper", Title = "Drama queue across a battle: the map's drama after the battle, the battle's in the battle", Overlay = false }
                .Step("a drama of the game on the map", c =>
                {
                    DismissDramas();
                    DramaHelper.ClearDramaQueue();
                    npc = Npcs.Where(x => !HirePeopleEvent.IsHired(x) && !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    OpenNow("TB-20 M0: a drama of the game");
                }, 800)
                .Step("a mod drama queued on the map, then a battle starts", c =>
                {
                    if (npc == null) return;
                    Open("TB-20 M1: queued on the map");
                    c.AssertEqual(1, DramaHelper.QueuedDramas, "M1 queued behind the game's drama");
                    // an option of the game's drama starts a battle (within the quiet period: M1 not opened yet)
                    CloseDramas();
                    g.world.battle.IntoBattle(npc, MapBuildPropertyEvent.CATCH_SNEAKY_DUNGEON_ID, battleData: new WorldBattleData { npcUnit = npc });
                }, 200)
                .Wait("battle loaded", c => { if (npc == null) return true; StartBattle(); ProtectPlayer(); return InBattle && ModBattleEvent.BattleUnits.ToArray().Any(x => x.IsWorldUnit() && !x.IsPlayer()); }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("the map's drama held in the battle", c =>
                {
                    if (npc == null) return;
                    ProtectPlayer();
                    c.Assert(InBattle, "in the battle");
                    c.Assert(!Shows("TB-20 M1"), "M1 not opened in the battle (queued on the map)");
                    c.AssertEqual(1, DramaHelper.QueuedDramas, "M1 still queued");
                    // a type-1 dialogue in a battle is a message of the battle (bottom right), not a window: it blocks
                    // nothing, the queue does not wait for it (B1 queued only for the 300 ms of a drama just opened)
                    OpenNow("TB-20 B0: a drama of the game in the battle");
                    c.Bag["opened"] = DramaHelper.OpenedDramas;
                    Open("TB-20 B1: queued in the battle");
                    c.Snap("B0 in the battle (a message of the battle)");
                }, 100)
                .Wait("B1 opens in the battle", c => { ProtectPlayer(); return npc == null || DramaHelper.OpenedDramas > (int)c.Bag["opened"]; }, 30000, 200)
                .Step("B1 in the battle, not behind M1", c =>
                {
                    if (npc == null) return;
                    ProtectPlayer();
                    c.Assert((DramaHelper.LastOpenedAt & DramaHelper.Screens.Battle) != 0, $"B1 opened in the battle (screens {DramaHelper.LastOpenedAt})");
                    c.Assert(InBattle, "still in the battle");
                    c.Assert(DramaHelper.GetOpenDrama() == null, "no drama window in the battle (a type-1 dialogue is a message of the battle)");
                    c.AssertEqual(1, DramaHelper.QueuedDramas, "M1 still queued (the map's drama does not hold the battle's)");
                }, 500)
                // the battle held while a drama of the battle waits (DramaHelper.HoldsBattleEnd): B2 queued (the queue held
                // by a busy check), the player hit hard, every enemy killed: no end, no death
                .Step("B2 queued: the battle held", c =>
                {
                    if (npc == null || !InBattle) return;
                    var p = ModBattleEvent.PlayerUnit;
                    p.DelState(UnitStateType.NotDie);   // the protection of the test off: the hold's own is checked
                    p.data.hp = p.data.maxHP.value;
                    c.Bag["lock0"] = ModBattleEvent.SceneBattle.battleEnd.lockEndBattle;
                    _holdQueue = true;
                    DramaHelper.QueueBusyChecks.Add(HoldQueue);
                    Open("TB-20 B2: queued in the battle, held");
                    c.AssertEqual(2, DramaHelper.QueuedDramas, "B2 queued (with M1)");
                    DramaHelper.UpdateBattleHold();
                    c.Assert(DramaHelper.BattleEndHeld, "the battle held");
                    c.Assert(ModBattleEvent.SceneBattle.battleEnd.lockEndBattle, "the game's end lock on");
                    c.Assert(p.IsState(UnitStateType.NotDie), "the player cannot die (NotDie)");
                    var foe = ModBattleEvent.BattleUnits.ToArray().FirstOrDefault(x => !x.isDie && x.data.unitType == UnitType.Monst);
                    if (foe != null) BattleHelper.Hit(p, p.data.hp + p.data.maxHP.value * 3, foe);
                    c.Assert(!p.isDie, $"the player alive after a deadly hit (hp {p.data.hp})");
                    // every enemy (the NPC of the battle too, not only the monsters): the battle ends when all are dead
                    foreach (var u in ModBattleEvent.BattleUnits.ToArray().Where(x => !x.isDie && x.IsEnemy(p)))
                        c.Info($"kill {u.data.unitType} {(u.IsWorldUnit() ? u.GetWorldUnit().GetName() : string.Empty)}: {PlayerKill(u)} (dead {u.isDie})");
                }, 6000)
                .Step("held: no end while B2 waits", c =>
                {
                    if (npc == null || !c.Bag.ContainsKey("lock0")) return;
                    c.Assert(InBattle && !ModBattleEvent.SceneBattle.battleEnd.isEnd, "the battle did not end (every enemy dead)");
                    c.Assert(DramaHelper.BattleEndHeld, "still held");
                    c.Snap("held: every enemy dead, B2 waiting");
                    // B2 may open now: read, the battle released
                    _holdQueue = false;
                    c.Bag["opened"] = DramaHelper.OpenedDramas;
                }, 100)
                .Wait("B2 opens", c => npc == null || !c.Bag.ContainsKey("lock0") || DramaHelper.OpenedDramas > (int)c.Bag["opened"], 15000, 200)
                .Wait("released: the game ends the battle", c =>
                {
                    if (npc == null || !c.Bag.ContainsKey("lock0") || !InBattle || ModBattleEvent.SceneBattle.battleEnd.isEnd) return true;
                    // an enemy alive again (a revive of another mod: seen lying with a golden ring): named in the evidence
                    if (!c.Bag.ContainsKey("alive"))
                    {
                        var me = ModBattleEvent.PlayerUnit;
                        var alive = ModBattleEvent.BattleUnits.ToArray().Where(x => !x.isDie && me != null && x.IsEnemy(me)).ToList();
                        if (alive.Count > 0)
                        {
                            c.Bag["alive"] = true;
                            c.Info($"enemies alive after the release: {string.Join(", ", alive.Select(x => $"{x.data.unitType} {(x.IsWorldUnit() ? x.GetWorldUnit().GetName() : string.Empty)} hp {x.data.hp}"))}");
                        }
                    }
                    return false;
                }, 15000, 200)
                .Step("released", c =>
                {
                    DramaHelper.QueueBusyChecks.Remove(HoldQueue);
                    if (npc == null || !c.Bag.ContainsKey("lock0")) return;
                    c.Assert(!DramaHelper.BattleEndHeld, "the battle released (B2 read)");
                    c.Assert(!InBattle || ModBattleEvent.SceneBattle.battleEnd.isEnd, "the game ended the battle by itself once released");
                    if (InBattle)
                    {
                        var p = ModBattleEvent.PlayerUnit;
                        c.AssertEqual((bool)c.Bag["lock0"], ModBattleEvent.SceneBattle.battleEnd.lockEndBattle, "the end lock of before back");
                        c.Assert(!p.IsState(UnitStateType.NotDie) && !p.isDie && p.data.hp >= 1, $"NotDie removed, the player alive (hp {p.data.hp})");
                    }
                }, 500)
                .Step("win", c =>
                {
                    if (npc == null) return;
                    CloseDramas();
                    c.AssertEqual(1, DramaHelper.QueuedDramas, "only M1 left");
                    c.Bag["opened"] = DramaHelper.OpenedDramas;
                    if (InBattle && !ModBattleEvent.SceneBattle.battleEnd.isEnd) EndBattle(true);
                }, 1500)
                // the queued M1 is held until the map is up (LeaveBattle closes the dramas it meets: the counter tells)
                .Wait("back to the map", c => npc == null || OnMap || LeaveBattle(), 90000, 2000)
                .Wait("M1 opens back on the map", c => npc == null || DramaHelper.OpenedDramas > (int)c.Bag["opened"], 15000, 200)
                .Step("done", c =>
                {
                    if (npc != null)
                    {
                        c.AssertEqual(DramaHelper.Screens.None, DramaHelper.LastOpenedAt, "M1 opened on the map (no battle, no loading window)");
                        c.Assert(OnMap, "on the map");
                        c.AssertEqual(0, DramaHelper.QueuedDramas, "the queue is empty");
                        c.Snap("M1 on the map");
                    }
                    _holdQueue = false;
                    DramaHelper.QueueBusyChecks.Remove(HoldQueue);
                    DramaHelper.ClearDramaQueue();
                    DismissDramas();
                }, 300);
        }
    }
}
