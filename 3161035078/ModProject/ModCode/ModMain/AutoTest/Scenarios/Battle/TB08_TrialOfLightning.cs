using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Mod;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-08 (RealTrialEvent, started by code): in the trial of lightning (dungeon 110081) the lightning units hit
    /// with a damage scaled on the player (attack x (game level and grade factors) - defense x thunder basis), and
    /// surviving the trial raises the player properties of the Trial role. Replaces the manual TM-25.
    /// </summary>
    public class TB08_TrialOfLightning : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TB-08";

        /// <summary>Trial of lightning dungeon (DungeonHelper.IsTrailOfLightning).</summary>
        public const int TRIAL_DUNGEON_ID = 110081;

        private static int ExpectedAttack()
        {
            var p = g.world.playerUnit;
            var atk = p.GetDynProperty(UnitDynPropertyEnum.Attack).value;
            var def = p.GetDynProperty(UnitDynPropertyEnum.Defense).value;
            var thunder = p.GetDynProperty(UnitDynPropertyEnum.BasisThunder).value;
            var cfg = RealTrialEvent.RealTrialConfigs;
            return (atk * (GameHelper.GetGameLevel().Parse<int>() * cfg.PowerUpOnGameLevel + p.GetGradeLvl() * cfg.PowerUpOnGradeLevel)).Parse<int>() - (def * thunder / 100);
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TB-08", Feature = "RealTrialEvent", Title = "Trial of lightning: damage scaled on the player, properties after surviving", Overlay = false }
                .Step("enter trial", c =>
                {
                    c.Bag["expected"] = ExpectedAttack();
                    c.Bag["props"] = UnitTypeEnum.Trial.PropIncRatio.Select(p => p.Values[0] as UnitPropertyEnum).Where(p => p != null)
                        .ToDictionary(p => p, p => Player.GetProperty<int>(p));
                    c.Info($"expected lightning attack {c.Bag["expected"]}");
                    g.world.battle.IntoBattle(new DataMap.MonstData { id = TRIAL_DUNGEON_ID, level = Player.GetGradeLvl() * 5 });
                })
                .Wait("battle loaded", c => { StartBattle(); return InBattle; }, 90000, 1000)
                .Wait("battle started", c => StartBattle(), 60000, 1000)
                .Wait("lightning units", c => !InBattle || ModBattleEvent.BattleUnits.ToArray().Any(x => !x.IsPlayer() && !x.IsPotmon() && !x.IsSummoned()), 60000, 1000)
                .Step("lightning damage", c =>
                {
                    if (!InBattle) return;
                    c.Assert(RealTrialEvent.IsInTrial, $"battle is the trial of lightning (dungeon {g.world.battle.data.dungeonBaseItem.id})");
                    var units = ModBattleEvent.BattleUnits.ToArray().Where(x => !x.IsPlayer() && !x.IsPotmon() && !x.IsSummoned()).ToList();
                    if (!c.Assert(units.Count > 0, $"{units.Count} trial units")) return;
                    var expected = (int)c.Bag["expected"];
                    c.Assert(units.All(x => x.data.attack.baseValue == expected), $"trial unit attack = {expected}: {string.Join(", ", units.Select(x => x.data.attack.baseValue).Distinct())}");
                }, 2000)
                .Wait("struck by lightning", c =>
                {
                    if (!InBattle) return true;
                    BattleHelper.KeepAlive();
                    var d = ModBattleEvent.PlayerUnit.data;
                    d.defense.baseValue = 0;   // the hits of a weak trial show over the regeneration
                    c.Bag.TryGetValue("hp", out var last);
                    c.Bag["hp"] = d.hp;
                    if (last == null || d.hp >= (int)last) return false;
                    c.Bag["struck"] = true;
                    c.Info($"HP {last} -> {d.hp} of {d.maxHP.value}, lightning attack {string.Join(", ", ModBattleEvent.BattleUnits.ToArray().Where(x => !x.IsPlayer()).Select(x => x.data.attack.value))}");
                    return true;
                }, 25000, 200)
                .Step("lightning", c => c.Assert(c.Bag.ContainsKey("struck"), "the lightning strikes the player"))
                .Wait("to its end", c =>
                {
                    if (!InBattle) return true;
                    BattleHelper.KeepAlive();
                    return ModBattleEvent.SceneBattle?.battleEnd?.isEnd == true;
                }, 60000, 500)
                .Step("over by itself", c => { c.Assert(!InBattle || ModBattleEvent.SceneBattle?.battleEnd?.isEnd == true, "the trial ends by itself"); if (InBattle && ModBattleEvent.SceneBattle?.battleEnd?.isEnd != true) EndBattle(true); }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("properties", c =>
                {
                    c.Assert(OnMap, "player back on the world map");
                    var before = (System.Collections.Generic.Dictionary<UnitPropertyEnum, int>)c.Bag["props"];
                    if (!c.Assert(before.Count > 0, $"{before.Count} trial properties")) return;
                    foreach (var p in before)
                        c.Assert(Player.GetProperty<int>(p.Key) > p.Value, $"{p.Key}: {p.Value} -> {Player.GetProperty<int>(p.Key)}");
                }, 2000)
                .Step("enter the trial of a breakthrough", c =>
                {
                    // the one the game opens for the breakthroughs (another dungeon than the trial above)
                    var grades = g.conf.roleGrade._allConfList.ToArray();
                    c.Assert(grades.All(x => x.dungeonID == RealTrialEvent.BREAKTHROUGH_DUNGEON), $"the trial of every realm: dungeon {string.Join(", ", grades.Select(x => x.dungeonID).Distinct())}");
                    c.Bag["thunder"] = ConstitutionEvent.Instance.Get(Player, ConstitutionEvent.Kind.Thunder);
                    c.Bag["expected"] = ExpectedAttack();
                    g.world.battle.IntoBattle(new DataMap.MonstData { id = RealTrialEvent.BREAKTHROUGH_DUNGEON, level = Player.GetGradeLvl() * 5 });
                })
                .Wait("trial loaded", c => { StartBattle(); return InBattle; }, 90000, 1000)
                .Wait("trial started", c => StartBattle(), 60000, 1000)
                .Step("the lightning of the game", c =>
                {
                    if (!InBattle) return;
                    c.Assert(g.world.battle.data.dungeonBaseItem.id == RealTrialEvent.BREAKTHROUGH_DUNGEON, $"dungeon {g.world.battle.data.dungeonBaseItem.id}");
                    c.Info($"lightning attack {string.Join(", ", ModBattleEvent.BattleUnits.ToArray().Where(x => !x.IsPlayer()).Select(x => x.data.attack.value))} (the formula of the mod: {c.Bag["expected"]}), player {ModBattleEvent.PlayerUnit.data.hp}/{ModBattleEvent.PlayerUnit.data.maxHP.value} HP");
                }, 1000)
                // survived to its end (30 s), not ended by the test; then the test leaves (the window of the breakthrough does it in the game)
                .Wait("survived", c => { if (InBattle) BattleHelper.KeepAlive(); return !InBattle || ConstitutionEvent.Instance.Get(Player, ConstitutionEvent.Kind.Thunder) > (int)c.Bag["thunder"]; }, 60000, 500)
                .Step("leave", c => { if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map again", c => LeaveBattle(), 90000, 2000)
                .Step("thunder points", c => c.AssertEqual((int)c.Bag["thunder"] + ConstitutionEvent.THUNDER_TRIAL_POINTS * System.Math.Max(1, Player.GetGradeLvl()),
                    ConstitutionEvent.Instance.Get(Player, ConstitutionEvent.Kind.Thunder), "Thunder Body: 10 x realm points"), 1000);
        }
    }
}
