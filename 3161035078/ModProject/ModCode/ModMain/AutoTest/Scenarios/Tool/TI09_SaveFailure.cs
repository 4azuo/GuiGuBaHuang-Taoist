using ModLib.AutoTest;
using ModLib.Helper;
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using UnhollowerBaseLib;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-09 (investigation, a tool: runs only with -Scenario TI-09): the save of a broken game, as reported ("Fail to save
    /// the game": InvalidCastException Int32 -> String in DataBase.Save). A boxed Int32 is put into a list of strings of the
    /// save (SchoolData.npcIn of a sect); then: the result of GameHelper.SaveGame (false, on the main thread), the save of
    /// the game called directly (the player's save: seen by ModLib's patch of DataMgr.SaveData), the path of the bad value
    /// found by SaveDiagnosticsHelper; the value taken out, the save works again. Changes the save (restored by
    /// run-autotest.ps1).
    /// </summary>
    public class TI09_SaveFailure : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TI-09";

        private const string MARK = "TI09_placeholder";

        /// <summary>Puts a boxed Int32 at the index of a list of strings (as a corrupted save holds it; also TX-13).</summary>
        internal static string PutInt(Il2CppSystem.Collections.Generic.List<string> list, int index, int value)
        {
            var listPtr = IL2CPP.Il2CppObjectBaseToPtrNotNull(list);
            // List<T>._items read from the object itself (field offset of il2cpp), not through the wrapper
            var field = IL2CPP.GetIl2CppField(IL2CPP.il2cpp_object_get_class(listPtr), "_items");
            if (field == IntPtr.Zero) return "no field _items";
            var arr = Marshal.ReadIntPtr(IntPtr.Add(listPtr, (int)IL2CPP.il2cpp_field_get_offset(field)));
            if (arr == IntPtr.Zero) return "_items null";
            var length = IL2CPP.il2cpp_array_length(arr);
            if (index < 0 || index >= length) return $"index {index} out of {length}";
            var intClass = IL2CPP.GetIl2CppClass("mscorlib.dll", "System", "Int32");
            if (intClass == IntPtr.Zero) return "no class System.Int32";
            DebugHelper.WriteLine($"TI-09: list {listPtr}, _items {arr} ({length}), Int32 class {intClass}, index {index}");
            var mem = Marshal.AllocHGlobal(4);
            try
            {
                Marshal.WriteInt32(mem, value);
                var boxed = IL2CPP.il2cpp_value_box(intClass, mem);
                if (boxed == IntPtr.Zero) return "box failed";
                DebugHelper.WriteLine($"TI-09: boxed {boxed}");
                var slot = IntPtr.Add(arr, 4 * IntPtr.Size + index * IntPtr.Size);
                IL2CPP.il2cpp_gc_wbarrier_set_field(arr, slot, boxed);
                DebugHelper.WriteLine("TI-09: written");
            }
            finally { Marshal.FreeHGlobal(mem); }
            return null;
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            var main = 0;
            bool? first = null, broken = null, fixedAgain = null, direct = null;
            int firstThread = -1, brokenThread = -1;
            Il2CppSystem.Collections.Generic.List<string> list = null;
            var index = -1;
            var probes = 0;
            var results = 0;
            var skipped = 0;
            var interval = 0;
            return new Scenario { Id = "TI-09", Feature = "Autotest", Title = "Investigation: save of a broken game, result and diagnostics", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("save", c =>
                {
                    DismissDramas();
                    main = Thread.CurrentThread.ManagedThreadId;
                    GameHelper.SaveGame(ok => { first = ok; firstThread = Thread.CurrentThread.ManagedThreadId; });
                })
                .Wait("saved", c => first.HasValue, 60000, 200)
                .Step("result of the save", c =>
                {
                    c.AssertEqual(true, first, "SaveGame result");
                    c.AssertEqual(main, firstThread, "callback on the main thread");
                    c.Info($"epoch {GameHelper.SaveEpoch}");
                })
                .Step("break the save", c =>
                {
                    foreach (var kv in g.data.buildSchool.allBuild)
                    {
                        var l = kv.Value?.npcIn;
                        if (l == null) continue;
                        list = l;
                        c.Info($"sect {kv.Key}: npcIn of {l.Count}");
                        break;
                    }
                    if (!c.Assert(list != null, "a sect with npcIn")) return;
                    list.Add(MARK);
                    index = list.Count - 1;
                    var err = PutInt(list, index, 12345);
                    if (!c.Assert(err == null, $"Int32 put into npcIn ({err ?? "ok"})")) { list.RemoveAt(index); index = -1; return; }
                    DebugHelper.WriteLine("TI-09: probe");
                    var bad = SaveDiagnosticsHelper.Probe();
                    DebugHelper.WriteLine($"TI-09: probe done, {bad.Count} block(s)");
                    foreach (var x in bad) c.Info(x.ToString());
                    c.Assert(bad.Any(x => x.Block == "buildSchool" && (x.Path ?? "").Contains("npcIn") && (x.Error ?? "").Contains("Int32")), "the probe finds the Int32 in npcIn");
                    probes = SaveDiagnosticsHelper.ProbeCount;
                    results = SaveDiagnosticsHelper.NativeSaveResults;
                    c.Assert(SaveDiagnosticsHelper.IsPatched, "DataMgr.SaveData patched");
                    // a probe of a scenario run just before (TX-13) would hold this one back: no interval for this save
                    interval = SaveDiagnosticsHelper.MinProbeIntervalMs;
                    SaveDiagnosticsHelper.MinProbeIntervalMs = 0;
                    GameHelper.SaveGame(ok => { broken = ok; brokenThread = Thread.CurrentThread.ManagedThreadId; });
                })
                .Wait("the save of the broken game ends", c => broken.HasValue, 200000, 200)
                .Wait("the diagnostics", c => SaveDiagnosticsHelper.ProbeCount > probes, 30000, 200)
                .Step("result and diagnostics", c =>
                {
                    c.AssertEqual(false, broken, "SaveGame result of the broken game");
                    c.AssertEqual(main, brokenThread, "callback on the main thread");
                    c.AssertEqual(false, GameHelper.LastSaveSucceeded, "LastSaveSucceeded");
                    c.AssertEqual(results + 1, SaveDiagnosticsHelper.NativeSaveResults, "the save of ModLib counted once");
                    c.Info($"probe: {SaveDiagnosticsHelper.LastProbeMs} ms");
                    foreach (var x in SaveDiagnosticsHelper.LastFailures) c.Info(x.ToString());
                    c.Assert(SaveDiagnosticsHelper.LastFailures.Any(x => (x.Path ?? "").Contains("npcIn")), "the diagnostics name npcIn");
                    c.Snap("after the failed save");
                    // the save of the game called directly, as the player's save (not through GameHelper): seen by the
                    // patch only; failing again within MinProbeIntervalMs, its probe is skipped (no second stop of the game)
                    SaveDiagnosticsHelper.MinProbeIntervalMs = interval; // the interval back: the direct save below is skipped
                    probes = SaveDiagnosticsHelper.ProbeCount;
                    results = SaveDiagnosticsHelper.NativeSaveResults;
                    skipped = SaveDiagnosticsHelper.SkippedProbeCount;
                    g.data.SaveData(ActionHelper.TracedIl2Action<bool>(ok => direct = ok));
                }, 1500)
                .Wait("the direct save ends", c => direct.HasValue && !DataMgr.isSaveData, 200000, 200)
                .Wait("the diagnostics of the direct save", c => SaveDiagnosticsHelper.SkippedProbeCount > skipped, 30000, 200)
                .Step("direct save seen", c =>
                {
                    c.AssertEqual(false, direct, "direct save result");
                    c.AssertEqual(results + 1, SaveDiagnosticsHelper.NativeSaveResults, "seen by the patch of DataMgr.SaveData");
                    c.AssertEqual(probes, SaveDiagnosticsHelper.ProbeCount, "second failure within the interval: no probe");
                    c.AssertEqual(skipped + 1, SaveDiagnosticsHelper.SkippedProbeCount, "second failure within the interval: probe skipped");
                    CloseAll();
                    DismissDramas();
                    // repaired: the value taken out
                    if (list != null && index >= 0 && index < list.Count) list.RemoveAt(index);
                    c.AssertEqual(0, SaveDiagnosticsHelper.Probe().Count, "nothing bad left");
                    GameHelper.SaveGame(ok => fixedAgain = ok);
                })
                .Wait("save again", c => fixedAgain.HasValue, 60000, 200)
                .Step("saved again", c => c.AssertEqual(true, fixedAgain, "SaveGame result after the repair"));
        }
    }
}
