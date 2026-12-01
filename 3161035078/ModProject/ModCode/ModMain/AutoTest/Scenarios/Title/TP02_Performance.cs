using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Title
{
    /// <summary>
    /// TP-02 (performance, a tool: run by scripts/perf/run-perf.ps1, a new world each run): the resources of the game
    /// (PerfProbe: RAM, CPU, disk, GPU / frames) on the title screen (taken by TP-01), after the world is loaded, idle on the
    /// map, during each month that passes (sampled every second) and during a save; the S&amp;M settings of the run
    /// (perf.json: NPC amount, the options measured) are set by TP-01 before the world is created. The results go to
    /// perf-result.json (autotest folder) and the checks of the run.
    /// </summary>
    public class TP02_Performance : IScenarioDefinition
    {
        public string Id => "TP-02";

        /// <summary>The request of a performance run (perf.json in the autotest folder, written by run-perf.ps1).</summary>
        public class Request
        {
            public string Label { get; set; }
            public int Months { get; set; } = 3;
            public Dictionary<string, string> Sm { get; set; }
        }

        public class Result
        {
            public string Label, Version, Gpu;
            public int Npcs, Cores, VramMb, Months;
            public Dictionary<string, string> Sm;
            public PerfProbe.Snap Title, Loaded;
            public List<PerfProbe.Phase> Phases = new List<PerfProbe.Phase>();
            public double ModSavesMb;
        }

        /// <summary>The resources on the title screen (TP-01, before the world is created).</summary>
        public static PerfProbe.Snap Title { get; set; }

        public static string Folder => ModLib.AutoTest.AutoTestRunner.GetAutoTestFolder(ModMain.ModObj?.ModId ?? "nE7UL2");

        public static Request ReadRequest()
        {
            try
            {
                var f = Path.Combine(Folder, "perf.json");
                return File.Exists(f) ? JsonConvert.DeserializeObject<Request>(File.ReadAllText(f)) : null;
            }
            catch { return null; }
        }

        public Scenario Create()
        {
            Result r = null;
            PerfProbe.Snap start = null;
            var samples = new List<PerfProbe.Snap>();
            var month = 0;
            var lastSample = DateTime.MinValue;

            // a month of the game: started, sampled every second until it has passed, measured
            void Sample()
            {
                if ((DateTime.Now - lastSample).TotalSeconds < 1) return;
                lastSample = DateTime.Now;
                samples.Add(PerfProbe.Take("sample"));
            }

            var s = new Scenario { Id = Id, Feature = "Performance", Title = "Performance: RAM, CPU, disk, GPU by phase", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("world loaded", c =>
                {
                    var req = ReadRequest() ?? new Request { Label = "default", Months = 3 };
                    r = new Result
                    {
                        Label = req.Label, Months = req.Months, Sm = req.Sm, Version = MOD_nE7UL2.Const.ModConst.TAOIST_VERSION,
                        Npcs = Npcs.Count(), Cores = Environment.ProcessorCount, Title = Title, Loaded = PerfProbe.Take("world loaded"),
                    };
                    try { r.Gpu = UnityEngine.SystemInfo.graphicsDeviceName; r.VramMb = UnityEngine.SystemInfo.graphicsMemorySize; } catch { }
                    c.Info($"run '{r.Label}': {r.Npcs} NPCs, {r.Cores} cores, GPU {r.Gpu} ({r.VramMb} MB)");
                    if (Title != null) c.Info(PerfProbe.Line(Title));
                    c.Info(PerfProbe.Line(r.Loaded));
                    start = PerfProbe.Take("idle start");
                }, 10000)
                .Step("idle on the map", c =>
                {
                    var p = PerfProbe.Between("idle on the map (10 s)", start, PerfProbe.Take("idle end"));
                    r.Phases.Add(p);
                    c.Info(PerfProbe.Line(p));
                });
            for (var i = 1; i <= 12; i++)
            {
                var k = i;
                s.Step($"month {k}", c =>
                {
                    if (r == null || k > r.Months) return;
                    samples.Clear();
                    // the player hidden during the month (TimeSkipEvent.HidePlayer): no NPC drama stops it (the runner
                    // closes a drama without an answer, the month run of the game would wait for it until its timeout)
                    TimeSkipEvent.HidePlayer = true;
                    start = PerfProbe.Take($"month {k} start");
                    month = GameHelper.GetGameTotalMonth();
                    TimeSkipEvent.Instance.SkipTime(1);
                }, 500)
                .Wait($"month {k} passes", c =>
                {
                    if (r == null || k > r.Months) return true;
                    Sample();
                    return !TimeSkipEvent.Instance.IsProcessing && GameHelper.GetGameTotalMonth() > month;
                }, 900000, 200)
                .Step($"month {k} measured", c =>
                {
                    if (r == null || k > r.Months) return;
                    var p = PerfProbe.Between($"month {k}", start, PerfProbe.Take($"month {k} end"), samples);
                    r.Phases.Add(p);
                    c.Info(PerfProbe.Line(p));
                });
            }
            return s.Step("save", c =>
                {
                    TimeSkipEvent.HidePlayer = false;
                    if (r == null) return;
                    samples.Clear();
                    start = PerfProbe.Take("save start");
                    GameHelper.SaveGame();
                }, 500)
                .Wait("save done", c => { Sample(); return !DataMgr.isSaveData; }, 120000, 200)
                .Step("save measured", c =>
                {
                    if (r == null) return;
                    CacheHelper.FlushWrites();
                    var p = PerfProbe.Between("save", start, PerfProbe.Take("save end"), samples);
                    r.Phases.Add(p);
                    r.ModSavesMb = PerfProbe.FolderMb(Path.Combine(CacheHelper.GetCacheFolderName(ModMain.ModObj?.ModId ?? "nE7UL2"), "saves"));
                    c.Info(PerfProbe.Line(p));
                    c.Info($"Taoist save data (all saves of this machine): {r.ModSavesMb:0.0} MB");
                    var months = r.Phases.Where(x => x.Name.StartsWith("month")).ToList();
                    if (months.Count > 0)
                        c.Info($"months: {months.Average(x => x.Seconds):0.0} s on average, CPU {months.Average(x => x.CpuPercent):0} %, RAM peak {months.Max(x => x.PeakWorkingSetMb):0} MB");
                    var file = Path.Combine(Folder, $"perf-result-{r.Label}.json");
                    File.WriteAllText(file, JsonConvert.SerializeObject(r, Formatting.Indented));
                    c.Info($"results: {file}");
                    c.Snap("after the run");
                });
        }
    }
}
