using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using static MOD_nE7UL2.AutoTest.LossTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-10 (BattleRewardEventV2, lost real duel, 6.6.0): without a body reconstruction item for its grade the player
    /// keeps its cultivation exp and falls into a coma once back on the map: a drama tells the months (1 for the test)
    /// and the spirit stones robbed, the months pass (time skip). The lose options are set for the test only; the player
    /// state is restored afterwards.
    /// </summary>
    public class TB10_LoseNoBodyItem : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TB-10";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TB-10", Feature = "BattleRewardEventV2", Title = "Battle lost without body reconstruction item: a coma, the exp kept", Overlay = false }
                .Step("setup", c =>
                {
                    SetupLoss(c);
                    BattleRewardEventV2.ComaMonthsOverride = 1;
                    Player.ClearExp();
                    Player.AddExp(500);
                    c.Bag["exp0"] = Player.GetExp();
                    c.Bag["money0"] = Player.GetUnitMoney();
                    c.Info($"grade {Player.GetGradeLvl()} (no body reconstruction item below grade 4), exp {c.Bag["exp0"]}; rule: {BattleRewardEventV2.ComaMonths(Player.GetGradeLvl())} months of coma (1 for the test)");
                })
                .LoseDuel()
                .Wait("coma drama", c =>
                {
                    if (LossNpc(c) == null) return true;
                    // the game's action course popup of a new character holds the queue of the dramas (ModLib)
                    if (g.ui.HasUI(UIType.ActionCourseInfo)) CloseAll(UIType.ActionCourseInfo);
                    return (DramaText() ?? string.Empty).Contains(Head());
                }, 30000, 1000)
                .Step("coma", c =>
                {
                    if (LossNpc(c) == null) return;
                    c.Info($"open drama: {DramaHelper.GetOpenDrama()?.GetType().Name ?? "none"}, queued: {DramaHelper.QueuedDramas}, action course popup: {g.ui.HasUI(UIType.ActionCourseInfo)}");
                    c.Assert(OnMap, "player back on the world map");
                    c.AssertEqual((int)c.Bag["exp0"], Player.GetExp(), "exp kept");
                    var (months, robbed) = BattleRewardEventV2.LastComa;
                    c.AssertEqual(1, months, "a coma of 1 month (the test's)");
                    c.AssertEqual((int)c.Bag["money0"] - robbed, Player.GetUnitMoney(), $"spirit stones robbed: {robbed:#,##0}");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_coma" || x.Key == "log_coma_robbed"), "Taoist log: the coma");
                    c.Bag["month0"] = GameHelper.GetGameTotalMonth();
                    c.Assert(ChooseOption(GameTool.LS("coma_o1")), "wake up: the months pass");
                }, 1500)
                .Wait("months passed", c => LossNpc(c) == null || (!TimeSkipEvent.Instance.IsProcessing && GameHelper.GetGameTotalMonth() > (int)c.Bag["month0"]), 180000, 2000)
                .Step("after", c =>
                {
                    if (LossNpc(c) == null) return;
                    c.Assert(GameHelper.GetGameTotalMonth() >= (int)c.Bag["month0"] + 1, "a month passed in the coma");
                    c.Assert(Player.GetExp() >= (int)c.Bag["exp0"], $"exp {c.Bag["exp0"]} -> {Player.GetExp()} (the month may add some)");
                }, 1000)
                .Step("restore", c => RestoreAfterLoss(c));
        }

        /// <summary>Start of the coma text (before the months).</summary>
        private static string Head() => GameTool.LS("coma_text").Split('{')[0];
    }
}
