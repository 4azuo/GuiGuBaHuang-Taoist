using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Mod;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-05 (investigation, a tool: runs only with -Scenario TI-05): where the time of a time skip goes. ModLib's
    /// DebugMode Fine on (the time of each phase of the month and of each handler, "【Profile】" blocks of the mod log after
    /// every month of the mods), then 10 years skipped without interruption (no NPC drama, the player hidden); the timing of
    /// the skip goes to the checks (Info), the profile to the log. DebugMode is set back after. Changes the save (restored by
    /// run-autotest.ps1).
    /// </summary>
    public class TI05_SkipProfile : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TI-05";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            var mode = DebugModeEnum.Info;
            return new Scenario { Id = "TI-05", Feature = "TimeSkipEvent", Title = "Investigation: profile of a 10-year time skip", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("profile on, skip 10 years", c =>
                {
                    DismissDramas();
                    mode = ModMaster.ModObj.ModLibConfigs.DebugMode;
                    ModMaster.ModObj.ModLibConfigs.DebugMode = DebugModeEnum.Fine;
                    EventHelper.TakeProfile();   // nothing of before in the first report
                    TimeSkipEvent.HidePlayer = true; TimeSkipEvent.NoInterrupt = true;
                    c.Bag["month"] = GameHelper.GetGameTotalMonth();
                    c.Info($"units: {g.world.unit.allUnits.Count}");
                    TimeSkipEvent.Instance.SkipTime(120);
                })
                .Wait("10 years pass", c => !TimeSkipEvent.Instance.IsProcessing, 3600000, 2000)
                .Step("timing", c =>
                {
                    ModMaster.ModObj.ModLibConfigs.DebugMode = mode;
                    TimeSkipEvent.HidePlayer = false; TimeSkipEvent.NoInterrupt = false;
                    DismissDramas();
                    var t = TimeSkipEvent.Instance.LastTiming;
                    c.Info($"10 years: {t}");
                    c.AssertEqual(120, GameHelper.GetGameTotalMonth() - (int)c.Bag["month"], "120 months passed");
                });
        }
    }
}
