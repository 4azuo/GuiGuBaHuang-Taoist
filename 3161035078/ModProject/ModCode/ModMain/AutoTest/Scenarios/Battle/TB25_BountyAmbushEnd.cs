using System.Linq;
using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Mod;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-25 (WantedEvent / MapBuildPropertyEvent, started by code): the ambush of a bounty hunter ends when the hunter
    /// dies, its summons still alive. A bounty on the player, a hunter ambushes it, the player fights: a monster on the
    /// hunter's side (as its summons) is kept alive, the hunter is killed: the battle ends as a win (the sneaky battle
    /// waited for every enemy and never ended: "stuck in the fight", 2026-12). The bounty removed.
    /// </summary>
    public class TB25_BountyAmbushEnd : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TB-25";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            WorldUnitBase hunter = null;
            WantedEvent.Bounty bounty = null;
            UnitCtrlBase summon = null;
            return new Scenario { Id = "TB-25", Feature = "WantedEvent", Title = "Bounty hunter ambush: the battle ends when the hunter dies, its summons alive", Overlay = false }
                .Step("bounty and ambush", c =>
                {
                    var w = WantedEvent.Instance;
                    if (!c.Assert(w != null, "bounties on")) return;
                    var town = ModMain.Store?.Towns?.FirstOrDefault(x => x != null);
                    hunter = Npcs.Where(x => !HirePeopleEvent.IsHired(x) && !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(town != null && hunter != null, "a town and a hunter")) return;
                    bounty = new WantedEvent.Bounty { TownId = town.buildData.id, TargetId = Player.GetUnitId(), PosterId = hunter.GetUnitId(), Reward = 3000 };
                    w.Bounties.Add(bounty);
                    // the player fights (option 0)
                    w.OnAmbushChoice(bounty, hunter, 0);
                    c.Assert(WantedEvent.HuntBattleBountyId == bounty.Id, "the ambush battle of the bounty");
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return hunter == null || (InBattle && ModBattleEvent.BattleUnits.ToArray().Any(x => x.IsWorldUnit() && !x.IsPlayer())); }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return hunter == null || StartBattle(); }, 60000, 1000)
                .Step("a summon of the hunter", c =>
                {
                    if (hunter == null || !InBattle) return;
                    var me = ModBattleEvent.PlayerUnit;
                    var pos = (UnityEngine.Vector2)me.transform.position + new UnityEngine.Vector2(3f, 0f);
                    summon = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(MapBuildBattleEvent.monstWaves[0][0], pos, UnitType.Monst, 1);
                    if (!c.Assert(summon != null, "a monster on the hunter's side")) return;
                    summon.AddState(UnitStateType.NotDie, float.MaxValue);
                    c.Assert(summon.IsEnemy(me), "an enemy of the player");
                }, 1500)
                .Step("the hunter dies", c =>
                {
                    if (hunter == null || !InBattle) return;
                    var u = ModBattleEvent.BattleUnits.ToArray().FirstOrDefault(x => x.IsWorldUnit() && !x.IsPlayer() && x.GetWorldUnit()?.GetUnitId() == hunter.GetUnitId());
                    if (!c.Assert(u != null, "the hunter in the battle")) return;
                    c.Info($"kill: {BattleHelper.Kill(u)}");
                }, 1500)
                // the battle ended: WantedEvent.OnBattleEndHandler cleared the ambush (nothing clicked meanwhile)
                .Wait("the battle ends", c => { ProtectPlayer(); return hunter == null || WantedEvent.HuntBattleBountyId == null; }, 30000, 1000)
                .Step("ended", c =>
                {
                    if (hunter == null) return;
                    c.Assert(WantedEvent.HuntBattleBountyId == null, "the ambush battle ended");
                    c.Info($"its summon when the battle ended: {(summon == null ? "none" : summon.isDie ? "dead" : "alive")}");
                })
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    if (bounty != null) WantedEvent.Instance?.Bounties.Remove(bounty);
                    c.Assert(OnMap, "back on the world map");
                });
        }
    }
}
