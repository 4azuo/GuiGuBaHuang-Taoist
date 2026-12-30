using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using static MOD_nE7UL2.AutoTest.LossTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-28 (BattleRewardEventV2 / TimeSkipEvent, 6.6.13): a lost duel for a place in a sect (the battle takes the
    /// DungeonBase row of the duel for Elder) brings no coma; a coma stopped by a drama wakes the player up, told with its
    /// own notice, not the one of a time skip. The player state is restored afterwards.
    /// </summary>
    public class TB28_SectDuelComa : IScenarioDefinition
    {
        private const int ELDER_DUEL = 100404;
        private const string EVENT_TEXT = "TB-28: a visitor";
        private const string EVENT_OPTION = "TB-28 OK";

        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TB-28";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TB-28", Feature = "BattleRewardEventV2/TimeSkipEvent", Title = "Sect duel lost: no coma; a coma stopped by an event: the player wakes up", Overlay = false }
                .Step("setup", c =>
                {
                    SetupLoss(c);
                    BattleRewardEventV2.ComaMonthsOverride = 1;   // a coma would show: it must not come
                    c.Bag["month0"] = GameHelper.GetGameTotalMonth();
                    c.Bag["money0"] = Player.GetUnitMoney();
                })
                .Step("start duel", c => { if (LossNpc(c) != null) StartRealDuel(LossNpc(c)); })
                .Wait("battle loaded", c => { if (LossNpc(c) == null) return true; StartBattle(); return InBattle; }, 90000, 1000)
                .Wait("battle started", c => LossNpc(c) == null || StartBattle(), 60000, 1000)
                .Step("player dies", c =>
                {
                    var npc = LossNpc(c);
                    if (npc == null || !InBattle) return;
                    c.Assert(!DungeonHelper.IsSectPromotion(), "a duel on the map is not a sect duel");
                    g.world.battle.data.dungeonBaseItem = g.conf.dungeonBase.GetItem(ELDER_DUEL);
                    c.Assert(DungeonHelper.IsSectPromotion() && DungeonHelper.IsRealBattle(), "the duel for Elder: a sect duel, flagged real");
                    BattleHelper.Kill(ModLib.Mod.ModBattleEvent.PlayerUnit, BattleUnitOf(npc));
                }, 1500)
                .Wait("back to the map", c => LossNpc(c) == null || LeaveBattle(), 120000, 2000)
                .Step("wait for a coma", c => { }, 6000)
                .Step("no coma", c =>
                {
                    if (LossNpc(c) == null) return;
                    c.Assert(OnMap, "player back on the world map");
                    c.Assert(!BattleRewardEventV2.PendingComa, "no coma pending");
                    c.Assert(!(DramaText() ?? string.Empty).Contains(GameTool.LS("coma_text").Split('{')[0]), "no coma drama");
                    c.AssertEqual((int)c.Bag["month0"], GameHelper.GetGameTotalMonth(), "no month passed");
                    c.AssertEqual((int)c.Bag["money0"], Player.GetUnitMoney(), "not robbed");
                }, 500)
                .Step("coma, then an event", c =>
                {
                    DismissDramas();
                    TimeSkipEvent.Instance.SkipTime(3, coma: true);
                    DramaHelper.OpenDrama2(EVENT_TEXT, new List<string> { EVENT_OPTION }, x => { }, "hundengshangren");
                })
                .Wait("the event stops the coma", c => TimeSkipEvent.Instance.Interrupted, 60000, 500)
                .Wait("awake", c => { ChooseOption(EVENT_OPTION); return !TimeSkipEvent.Instance.IsProcessing; }, 180000, 1000)
                .Wait("notice", c => (InfoDialog.LastText ?? string.Empty).Contains(Told()), 60000, 1000)
                .Step("woken up", c =>
                {
                    c.Assert(TimeSkipEvent.Instance.Done < 3, $"awake early: {TimeSkipEvent.Instance.Done} / 3 months");
                    c.Assert((InfoDialog.LastText ?? string.Empty).Contains(Told()), $"notice of the coma: {InfoDialog.LastText}");
                }, 1000)
                .Step("restore", c => RestoreAfterLoss(c));
        }

        /// <summary>The notice of the coma stopped now.</summary>
        private static string Told() => TimeSkipEvent.InterruptedText(TimeSkipEvent.Instance.Done, TimeSkipEvent.Instance.Total, TimeSkipEvent.Instance.InterruptReason, coma: true);
    }
}
