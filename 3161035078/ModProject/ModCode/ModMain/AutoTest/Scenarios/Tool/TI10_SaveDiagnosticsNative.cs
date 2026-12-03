using ModLib.AutoTest;
using ModLib.Helper;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-10 (investigation, a tool: runs only with -Scenario TI-10): the save diagnostics of ModLib on the saves the game
    /// makes itself, and the cost of a probe. (1) DataMgr.SaveData(null), a save without a callback: seen by the patch (the
    /// null callback wrapped). (2) A month run of the game with no save of ModLib
    /// (ModMaster.NoSaveOnWorldRunEnd): whether the game saves by itself at the end of the month (a call made inside the
    /// game), and if it does, that the patch sees it. (3) Duration of a probe (3 runs). Changes the save (restored by run-autotest.ps1).
    /// </summary>
    public class TI10_SaveDiagnosticsNative : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TI-10";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            var results = 0;
            var epoch = 0;
            var runSeen = false;
            var month = 0;
            var waitFrom = 0L;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            return new Scenario { Id = "TI-10", Feature = "Autotest", Title = "Investigation: save diagnostics on the saves of the game itself", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("save without callback", c =>
                {
                    DismissDramas();
                    GameHelper.TickSaves();   // patch applied (ModDelayEvent does it too)
                    c.Assert(SaveDiagnosticsHelper.IsPatched, "DataMgr.SaveData patched");
                    results = SaveDiagnosticsHelper.NativeSaveResults;
                    epoch = GameHelper.SaveEpoch;
                    g.data.SaveData(null);
                })
                .Wait("its result", c => SaveDiagnosticsHelper.NativeSaveResults > results && !DataMgr.isSaveData, 60000, 200)
                .Step("seen", c =>
                {
                    c.AssertEqual(results + 1, SaveDiagnosticsHelper.NativeSaveResults, "SaveData(null) seen once by the patch (null callback wrapped)");
                    c.AssertEqual(true, SaveDiagnosticsHelper.LastNativeSaveSucceeded, "its result");
                    c.AssertEqual(epoch, GameHelper.SaveEpoch, "not a save of ModLib");
                })
                .Step("month run of the game, no save of ModLib", c =>
                {
                    DismissDramas();
                    CloseAll();
                    results = SaveDiagnosticsHelper.NativeSaveResults;
                    epoch = GameHelper.SaveEpoch;
                    month = GameHelper.GetGameTotalMonth();
                    runSeen = false;
                    ModLib.Mod.ModMaster.NoSaveOnWorldRunEnd = true;
                    g.world.run.AddDay(g.world.run.roundDayMax + 1, true);
                    c.Info($"month run asked (running at once: {g.world.run.isRunning})");
                    waitFrom = clock.ElapsedMilliseconds;
                }, 500)
                .Wait("the month ends", c =>
                {
                    if (g.world.run.isRunning) runSeen = true;
                    return GameHelper.GetGameTotalMonth() > month && !g.world.run.isRunning && clock.ElapsedMilliseconds - waitFrom > 3000;
                }, 300000, 100)
                .Wait("a save of the game, if any (20 s)", c => !DataMgr.isSaveData && clock.ElapsedMilliseconds - waitFrom > 20000, 120000, 500)
                .Step("saves at the end of the month", c =>
                {
                    ModLib.Mod.ModMaster.NoSaveOnWorldRunEnd = false;
                    DismissDramas();
                    var seen = SaveDiagnosticsHelper.NativeSaveResults - results;
                    c.Info($"month {month} -> {GameHelper.GetGameTotalMonth()}, month run of the game seen: {runSeen}");
                    c.Info($"saves of the game seen by the patch during the month: {seen} (ModLib saves: {GameHelper.SaveEpoch - epoch})");
                    c.AssertEqual(epoch, GameHelper.SaveEpoch, "ModLib did not save (NoSaveOnWorldRunEnd)");
                    if (seen > 0) c.AssertEqual(true, SaveDiagnosticsHelper.LastNativeSaveSucceeded, "the save of the game seen, result");
                    else c.Info("the game did not save by itself at the end of the month");
                })
                .Step("cost of a probe", c =>
                {
                    long max = 0;
                    for (var i = 0; i < 3; i++)
                    {
                        var bad = SaveDiagnosticsHelper.Probe();
                        c.AssertEqual(0, bad.Count, $"probe {i + 1}: nothing bad");
                        c.Info($"probe {i + 1}: {SaveDiagnosticsHelper.LastProbeMs} ms");
                        if (SaveDiagnosticsHelper.LastProbeMs > max) max = SaveDiagnosticsHelper.LastProbeMs;
                    }
                    c.Info($"units: {g.world.unit.GetUnits().Count}, year {g.world.run.roundMonth / 12 + 1}");
                    c.Assert(max < 10000, $"a probe takes less than 10 s ({max} ms)");
                });
        }
    }
}
