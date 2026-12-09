using System.Linq;
using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-21 (MeritEvent, 6.5.3, started by code): on the karma way the hits of the player drain HP. With karma -3
    /// (Damned) and half of its HP, the player hits its opponent in a duel: its HP rise by the drain (6 % of the damage,
    /// at most 3 % of its max HP a hit), the drain is counted. The merit of the player restored.
    /// </summary>
    public class TB21_KarmaLeech : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TB-21";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            WorldUnitBase npc = null;
            string merit = null;
            return new Scenario { Id = "TB-21", Feature = "MeritEvent", Title = "Karma: the hits of the player drain HP in a battle", Overlay = false }
                .Step("karma -3", c =>
                {
                    if (!c.Assert(MeritEvent.Enabled, "merit on")) return;
                    var d = MeritEvent.Get(Player);
                    merit = d == null ? null : Newtonsoft.Json.JsonConvert.SerializeObject(d);
                    MeritEvent.Add(Player, -2500 - (d?.Merit ?? 0), "merit_src_kill_good");
                    c.AssertEqual(-3, MeritEvent.Level(Player), "Damned (karma -3)");
                    npc = Npcs.Where(x => !HirePeopleEvent.IsHired(x) && !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(npc != null, "an NPC to fight")) return;
                    g.world.battle.IntoBattle(npc, MapBuildPropertyEvent.CATCH_SNEAKY_DUNGEON_ID, battleData: new WorldBattleData { npcUnit = npc });
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return npc == null || (InBattle && ModBattleEvent.BattleUnits.ToArray().Any(x => x.IsWorldUnit() && !x.IsPlayer())); }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return npc == null || StartBattle(); }, 60000, 1000)
                .Step("drain", c =>
                {
                    if (npc == null || !c.Assert(InBattle, "in the battle")) return;
                    var me = ModBattleEvent.PlayerUnit;
                    var enemy = ModBattleEvent.BattleUnits.ToArray().FirstOrDefault(x => x.IsWorldUnit() && !x.IsPlayer());
                    if (!c.Assert(me != null && enemy != null, "the player and its opponent")) return;
                    // half of the HP, then a hit that leaves the opponent alive
                    me.data.hp = me.data.maxHP.value / 2;
                    var hp0 = me.data.hp;
                    var drain0 = MeritEvent.LeechTotal;
                    // hits that leave the opponent alive (its shield takes the first ones; a hit may be evaded): the drain is a
                    // share of the damage dealt (raising its max HP raises its shield too: no damage at all)
                    var ehp0 = enemy.data.hp;
                    var dmg = System.Math.Max(10, enemy.data.maxHP.value / 3);
                    BattleModifyEvent.RecordedHits = new System.Collections.Generic.List<BattleModifyEvent.HitRecord>();
                    var ew = enemy.GetWorldUnit();
                    c.Info($"opponent {ew?.GetName()}: hp {enemy.data.hp}/{enemy.data.maxHP.value}, def {enemy.data.defense.value}, nullify {(ew == null ? 0 : StatBonus.Of(ew, "Nullify"))}, evade {(ew == null ? 0 : BattleModifyEvent.GetEvadeBase(ew) + BattleModifyEvent.GetEvadePlus(ew)):0.#} %");
                    var tries = 0;
                    var trace = new System.Collections.Generic.List<string>();
                    for (var i = 0; i < 8 && !enemy.isDie && enemy.data.hp > enemy.data.maxHP.value / 4; i++)
                    {
                        var before = me.data.hp;
                        PlayerHit(enemy, dmg); tries++;
                        trace.Add($"{before}->{me.data.hp} [{MeritEvent.LastLeech}]");
                    }
                    c.Info("the player's HP a hit: " + string.Join(" | ", trace));
                    var recs = BattleModifyEvent.RecordedHits;
                    BattleModifyEvent.RecordedHits = null;
                    c.Info($"{tries} hit(s), {recs.Count} through the pipeline (the others nullified / evaded): " + string.Join(" | ", recs.Select(x => $"raw {x.Raw} -> {x.Final} (guard {x.Guard})")));
                    var drained = MeritEvent.LeechTotal - drain0;
                    c.Info($"hit {dmg:#,##0}: opponent {ehp0:#,##0} -> {enemy.data.hp:#,##0}, player {hp0:#,##0} -> {me.data.hp:#,##0} / {me.data.maxHP.value:#,##0}");
                    c.Assert(drained > 0, $"HP drained: {drained:#,##0}");
                    c.Assert(me.data.hp > hp0, "the HP of the player rose");
                    c.Assert(drained <= (long)System.Math.Ceiling(me.data.maxHP.value * 0.03) * System.Math.Max(1, recs.Count), $"at most 3 % of the max HP a hit ({drained:#,##0} in {recs.Count} hits)");
                    c.Bag["hp"] = me.data.hp;
                }, 1500)
                .Step("drain kept", c =>
                {
                    // the screenshot of the step before shows the HP after the drain; then the player is kept alive
                    if (c.Bag.ContainsKey("hp")) c.Info($"player HP after the drain: {c.Bag["hp"]:#,##0}");
                    ProtectPlayer();
                }, 500)
                .Step("win", c => { ProtectPlayer(); if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    var id = Player.GetUnitId();
                    var d = MeritEvent.Get(Player);
                    if (d != null) { d.Merit = 0; d.Essence = 0; MeritEvent.Sync(Player); }
                    MeritEvent.Instance.Merits.Remove(id);
                    if (merit != null)
                    {
                        var old = Newtonsoft.Json.JsonConvert.DeserializeObject<MeritEvent.MeritData>(merit);
                        old.LuckGiven = 0;
                        MeritEvent.Instance.Merits[id] = old;
                        MeritEvent.Sync(Player);
                    }
                    c.Assert(OnMap, "back on the world map, merit restored");
                }, 1000);
        }
    }
}
