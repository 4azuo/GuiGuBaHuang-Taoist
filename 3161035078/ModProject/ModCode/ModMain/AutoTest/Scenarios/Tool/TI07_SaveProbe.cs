using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-07 (investigation, a tool: runs only with -Scenario TI-07): the data of the save the game can no longer write
    /// ("Fail to save the game": InvalidCastException Int32 -> String in DataBase.Save). Every data block of the game
    /// (g.data.*) is written to JSON as the game does; for a block that fails, the JSON path of the bad value (the writer's
    /// Path when it throws). Probed on the loaded save, then after a 5-year herb valley seclusion (the report of the bug).
    /// Changes the save (restored by run-autotest.ps1).
    /// </summary>
    public class TI07_SaveProbe : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TI-07";

        private static List<Tuple<string, Il2CppSystem.Object>> Blocks() => new List<Tuple<string, Il2CppSystem.Object>>
        {
            Tuple.Create("globle", (Il2CppSystem.Object)g.data.globle),
            Tuple.Create("world", (Il2CppSystem.Object)g.data.world),
            Tuple.Create("obj", (Il2CppSystem.Object)g.data.obj),
            Tuple.Create("grid", (Il2CppSystem.Object)g.data.grid),
            Tuple.Create("map", (Il2CppSystem.Object)g.data.map),
            Tuple.Create("terr", (Il2CppSystem.Object)g.data.terr),
            Tuple.Create("unit", (Il2CppSystem.Object)g.data.unit),
            Tuple.Create("unitLog", (Il2CppSystem.Object)g.data.unitLog),
            Tuple.Create("unitDie", (Il2CppSystem.Object)g.data.unitDie),
            Tuple.Create("buildSchool", (Il2CppSystem.Object)g.data.buildSchool),
            Tuple.Create("buildTown", (Il2CppSystem.Object)g.data.buildTown),
            Tuple.Create("buildHonorHill", (Il2CppSystem.Object)g.data.buildHonorHill),
            Tuple.Create("buildHonorVillage", (Il2CppSystem.Object)g.data.buildHonorVillage),
            Tuple.Create("buildCommon", (Il2CppSystem.Object)g.data.buildCommon),
        };

        /// <summary>Writes every block; returns the failures (block: path, error).</summary>
        public static List<string> Probe()
        {
            var bad = new List<string>();
            foreach (var b in Blocks())
            {
                if (b.Item2 == null) continue;
                Il2CppNewtonsoft.Json.JsonTextWriter w = null;
                try
                {
                    w = new Il2CppNewtonsoft.Json.JsonTextWriter(new Il2CppSystem.IO.StringWriter());
                    Il2CppNewtonsoft.Json.JsonSerializer.CreateDefault().Serialize(w, b.Item2);
                }
                catch (Exception ex)
                {
                    string path = null;
                    try { path = w?.Path; } catch { }
                    var msg = ex.Message.Split('\n')[0];
                    bad.Add($"{b.Item1}: path '{path}': {msg}");
                    DebugHelper.WriteLine($"TI-07: {b.Item1} cannot be written: path '{path}': {ex}");
                }
            }
            return bad;
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TI-07", Feature = "SeclusionEvent", Title = "Investigation: data of the save the game cannot write", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("probe the loaded save", c =>
                {
                    DismissDramas();
                    var bad = Probe();
                    foreach (var x in bad) c.Info(x);
                    c.Assert(bad.Count == 0, $"every data block of the loaded save can be written ({bad.Count} not)");
                })
                .Step("herb valley seclusion, 5 years", c =>
                {
                    DismissDramas();
                    TimeSkipEvent.HidePlayer = true; TimeSkipEvent.NoInterrupt = true;
                    var area = Math.Max(1, g.data.grid.GetGridData(Player.GetUnitPos())?.areaBaseID ?? 1);
                    c.Bag["month"] = GameHelper.GetGameTotalMonth();
                    SeclusionEvent.Instance.Start(SeclusionEvent.Kind.HerbValley, 60, area);
                    c.Assert(SeclusionEvent.IsSecluded, $"secluded (area {area})");
                })
                .Wait("5 years pass", c => !SeclusionEvent.IsSecluded && !TimeSkipEvent.Instance.IsProcessing, 1800000, 2000)
                .Step("probe after the seclusion", c =>
                {
                    TimeSkipEvent.HidePlayer = false; TimeSkipEvent.NoInterrupt = false;
                    DismissDramas();
                    c.Info($"months: {(int)c.Bag["month"]} -> {GameHelper.GetGameTotalMonth()}, {TimeSkipEvent.Instance.LastTiming}");
                    var bad = Probe();
                    foreach (var x in bad) c.Info(x);
                    c.Assert(bad.Count == 0, $"every data block can be written after the seclusion ({bad.Count} not)");
                });
        }
    }
}
