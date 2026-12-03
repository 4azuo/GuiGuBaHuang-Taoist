using ModLib.AutoTest;
using ModLib.Helper;
using System;
using System.Diagnostics;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-08 (investigation, a tool: runs only with -Scenario TI-08): a string written into an array of the game through
    /// the indexer of Unhollower (Il2CppStringArray[i] = s: a new Il2Cpp string, stored with no GC write barrier) while
    /// the incremental GC of the game runs. Every NPC's heart art slots (unitData.abilitys, saved) are written again with
    /// their own value, frame after frame, with garbage made to keep the GC busy; then every data block is written to
    /// JSON (TI-07): a slot whose string was collected holds another object ("Fail to save the game", Int32 -> String).
    /// Changes the save (restored by run-autotest.ps1).
    /// </summary>
    public class TI08_ArrayWriteBarrier : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TI-08";

        public const int STRESS_MS = 90000;

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            var watch = new Stopwatch();
            long writes = 0;
            return new Scenario { Id = "TI-08", Feature = "Autotest", Title = "Investigation: array writes with no GC write barrier", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("probe before", c =>
                {
                    DismissDramas();
                    var bad = TI07_SaveProbe.Probe();
                    foreach (var x in bad) c.Info(x);
                    c.Assert(bad.Count == 0, $"every data block can be written before ({bad.Count} not)");
                    watch.Start();
                })
                .Wait("write the heart art slots again and again", c =>
                {
                    foreach (var u in g.world.unit.GetUnits().ToArray())
                    {
                        var a = u?.data?.unitData?.abilitys;
                        if (a == null) continue;
                        for (var i = 0; i < a.Length; i++)
                        {
                            var s = a[i];
                            if (string.IsNullOrEmpty(s)) continue;
                            a[i] = s;   // as Dao of Creation's SkillForgeEvent.NpcCreate: a new Il2Cpp string, no barrier
                            writes++;
                        }
                    }
                    // garbage: the incremental GC keeps marking between the frames
                    for (var k = 0; k < 20000; k++) new Il2CppSystem.Object();
                    return watch.ElapsedMilliseconds >= STRESS_MS;
                }, STRESS_MS + 60000, 50)
                .Step("probe after", c =>
                {
                    c.Info($"{writes} slot writes in {watch.ElapsedMilliseconds / 1000} s");
                    var bad = TI07_SaveProbe.Probe();
                    foreach (var x in bad) c.Info(x);
                    c.Assert(bad.Count == 0, $"every data block can be written after the writes ({bad.Count} not)");
                });
        }
    }
}
