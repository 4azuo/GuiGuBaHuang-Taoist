using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using static MOD_nE7UL2.AutoTest.LossTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-22 (BattleRewardEventV2 + S&amp;M, 6.6.0): "Lose exp when killed" on and "Coma when killed" off (the rule before
    /// 6.6.0): a lost real duel clears the exp of the phase and no coma follows. Lose options set for the test only;
    /// the player state restored afterwards.
    /// </summary>
    public class TB22_DefeatPenaltyExp : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TB-22";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TB-22", Feature = "BattleRewardEventV2", Title = "S&M lose exp when killed, no coma: the exp cleared", Overlay = false }
                .Step("setup", c =>
                {
                    SetupLoss(c, coma: false, lostExp: true);
                    BattleRewardEventV2.ComaMonthsOverride = 1;   // a coma would show: it must not come
                    Player.ClearExp();
                    Player.AddExp(500);
                    c.Bag["exp0"] = Player.GetExp();
                    c.Bag["month0"] = GameHelper.GetGameTotalMonth();
                    c.Info($"exp {c.Bag["exp0"]}, phase minimum {Player.GetMinExpCurrentPhase()}");
                })
                .LoseDuel()
                .Step("back on the map", c => { }, 6000)
                .Step("exp lost", c =>
                {
                    if (LossNpc(c) == null) return;
                    c.Assert(OnMap, "player back on the world map");
                    c.AssertEqual(Player.GetMinExpCurrentPhase(), Player.GetExp(), "exp of the phase lost");
                    c.Assert(!(DramaText() ?? string.Empty).Contains(GameTool.LS("coma_text").Split('{')[0]), "no coma drama");
                    c.Assert(!BattleRewardEventV2.PendingComa, "no coma pending");
                    c.AssertEqual((int)c.Bag["month0"], GameHelper.GetGameTotalMonth(), "no month passed");
                }, 500)
                .Step("restore", c => RestoreAfterLoss(c));
        }
    }
}
