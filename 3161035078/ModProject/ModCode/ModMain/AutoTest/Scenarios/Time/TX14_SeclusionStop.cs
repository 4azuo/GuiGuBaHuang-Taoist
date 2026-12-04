using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Time
{
    /// <summary>
    /// TX-14 (SeclusionEvent / TimeSkipEvent, 6.6.0): a seclusion of a spirit vein (3 years) shows a "Stop" button on the
    /// progress window; pressed, the skip ends after the month in progress, the seclusion ends early and its summary
    /// says the player rose of its own will (the rewards of the months passed). Changes the save (restored by run-autotest.ps1).
    /// </summary>
    public class TX14_SeclusionStop : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TX-14";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TX-14", Feature = "SeclusionEvent", Title = "Seclusion stopped by the player: the Stop button of the progress", Overlay = false }
                .Step("start", c =>
                {
                    DismissDramas();
                    if (!c.Assert(SeclusionEvent.Instance != null && !SeclusionEvent.IsSecluded, "SeclusionEvent loaded, not secluded")) return;
                    TimeSkipEvent.HidePlayer = true; // no NPC drama: only the button stops it
                    c.Bag["month"] = GameHelper.GetGameTotalMonth();
                    c.Bag["exp"] = Player.GetExp();
                    SeclusionEvent.Instance.Start(SeclusionEvent.Kind.SpiritVein, 36);
                }, 3000)
                .Wait("the Stop button", c => TimeSkipEvent.StopButtonShown || !TimeSkipEvent.Instance.IsProcessing, 60000, 500)
                .Step("press Stop", c =>
                {
                    c.Assert(TimeSkipEvent.Instance.IsProcessing, "the skip is running");
                    c.Assert(TimeSkipEvent.StopButtonShown, "a Stop button on the progress window");
                    c.Snap("stop-button");
                    TimeSkipEvent.Instance.Stop();
                    c.Assert(TimeSkipEvent.Instance.StoppedByPlayer, "stopped by the player");
                }, 500)
                .Wait("the skip stops", c => !TimeSkipEvent.Instance.IsProcessing && !SeclusionEvent.IsSecluded, 300000, 1000)
                .Wait("the summary", c => (DramaText() ?? string.Empty).Contains(GameTool.LS("secl_stopped").Split('{')[0]), 60000, 1000)
                .Step("summary", c =>
                {
                    var passed = GameHelper.GetGameTotalMonth() - (int)c.Bag["month"];
                    c.Assert(passed > 0 && passed < 36, $"ended early: {passed} / 36 months");
                    c.Assert(Player.GetExp() > (int)c.Bag["exp"], $"exp of the months passed: {c.Bag["exp"]} -> {Player.GetExp()}");
                    c.Info(DramaText());
                }, 1500)
                .Step("restore", c =>
                {
                    DismissDramas();
                    TimeSkipEvent.HidePlayer = false;
                    c.Assert(!g.ui.HasUI(UIType.Loading), "loading window closed");
                });
        }
    }
}
