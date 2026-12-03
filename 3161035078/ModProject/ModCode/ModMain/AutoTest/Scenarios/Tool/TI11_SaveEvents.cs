using EGameTypeData;
using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Mod;
using System;
using System.IO;
using System.Linq;
using UnhollowerBaseLib;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-11 (investigation, a tool: runs only with -Scenario TI-11): the SaveData event runs OnSave of the mods once per
    /// save (ModLib raises it before g.data.SaveData, the game raises it again inside: skipped), whoever saves:
    /// (1) GameHelper.SaveGame, (2) g.data.SaveData called directly (the path of the saves of the game), (3) two saves
    /// at once, (4) a save while a month runs spread over frames (OnSave finishes the month before the game writes),
    /// (5) the next month button of the map (month run of the game, its saves), (6) the same with no save of ModLib
    /// (does the game save by itself), each time the caches written and no new error in Player.log;
    /// (7) UnitDynPropertyEnum.Set replaces the DynInt of the unit and leaves the old object whole. Changes the save
    /// (restored by run-autotest.ps1).
    /// </summary>
    public class TI11_SaveEvents : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TI-11";

        private static string PlayerLog => Path.Combine(UnityEngine.Application.persistentDataPath, "Player.log");

        private static int CountInPlayerLog(string text)
        {
            try
            {
                using (var fs = new FileStream(PlayerLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var sr = new StreamReader(fs))
                {
                    var all = sr.ReadToEnd();
                    var n = 0;
                    for (var i = all.IndexOf(text, StringComparison.Ordinal); i >= 0; i = all.IndexOf(text, i + text.Length, StringComparison.Ordinal)) n++;
                    return n;
                }
            }
            catch { return -1; }
        }

        /// <summary>Counters at the start of a case.</summary>
        private class Mark
        {
            public int Handled, Skipped, Native, Epoch, Cast, Fnf, Month, Counter;
            public DateTime At;

            public static Mark Now() => new Mark
            {
                Handled = ModMaster.ModObj.SaveEventsHandled,
                Skipped = ModMaster.ModObj.SaveEventsSkipped,
                Native = SaveDiagnosticsHelper.NativeSaveResults,
                Epoch = GameHelper.SaveEpoch,
                Cast = CountInPlayerLog("InvalidCastException"),
                Fnf = CountInPlayerLog("FileNotFoundException"),
                Month = GameHelper.GetGameTotalMonth(),
                Counter = MonstStrongerEvent.Instance.Counter,
                At = DateTime.Now,
            };
        }

        /// <summary>The saves since the mark: each ran OnSave once; the caches written; no new error.</summary>
        private static void CheckSaves(AutoTestContext c, Mark m, string label, int expectModLib, int expectSkipped = -1)
        {
            var handled = ModMaster.ModObj.SaveEventsHandled - m.Handled;
            var skipped = ModMaster.ModObj.SaveEventsSkipped - m.Skipped;
            var native = SaveDiagnosticsHelper.NativeSaveResults - m.Native;
            var modlib = GameHelper.SaveEpoch - m.Epoch;
            c.Info($"{label}: saves of the game {native} (ModLib {modlib}), OnSave run {handled}, skipped {skipped}");
            if (expectModLib >= 0) c.AssertEqual(expectModLib, modlib, $"{label}: saves of ModLib");
            c.AssertEqual(native, handled, $"{label}: OnSave run once per save of the game");
            c.AssertEqual(expectSkipped >= 0 ? expectSkipped : modlib, skipped, $"{label}: SaveData raised again by the game inside a save of ModLib, skipped");
            if (native > 0) c.AssertEqual(true, SaveDiagnosticsHelper.LastNativeSaveSucceeded, $"{label}: last save succeeded");
            c.AssertEqual(m.Cast, CountInPlayerLog("InvalidCastException"), $"{label}: no new InvalidCastException");
            c.AssertEqual(m.Fnf, CountInPlayerLog("FileNotFoundException"), $"{label}: no new FileNotFoundException");
            if (handled > 0)
            {
                c.Assert(CacheHelper.FlushWrites(), $"{label}: cache files written");
                var file = CacheHelper.GetGameCacheFilePath(ModMain.ModObj.ModId, ModConst.MONST_STRONGER_EVENT);
                var ms = CacheHelper.ReadGameCacheFile<MonstStrongerEvent>(ModMain.ModObj.ModId, ModConst.MONST_STRONGER_EVENT);
                c.AssertEqual(MonstStrongerEvent.Instance.Counter, ms?.Counter ?? -1, $"{label}: cache on disk = memory (written at {(File.Exists(file) ? File.GetLastWriteTime(file).ToString("HH:mm:ss") : "-")})");
            }
        }

        /// <summary>A drama read through as a player does (an option chosen, the last one: leave / ignore; or the next line), never closed.</summary>
        private static void ReadDramas()
        {
            var opts = DramaHelper.GetDramaOptions();
            if (opts.Count > 0) DramaHelper.ChooseDramaOption(opts[opts.Count - 1].Item2);
            else DramaHelper.NextDramaLine();
        }

        /// <summary>
        /// The month run of the game is over and nothing saves. During the run the dramas are read through (closing one
        /// leaves the run waiting for its end: the month never ends); out of the run the confirmations are clicked.
        /// </summary>
        private static bool MonthDone(Mark m, bool[] clicked)
        {
            var running = g.world.run.isRunning || g.ui.HasUI(UIType.LoadingBar);
            ReadDramas();
            if (running) return false;
            ClickButton(CONFIRM);
            // the month did not start after 8 s (a window of the game in the way): closed, clicked once more
            if (!clicked[0] && GameHelper.GetGameTotalMonth() == m.Month && (DateTime.Now - m.At).TotalSeconds > 8)
            {
                clicked[0] = true;
                CloseAll();
                g.ui.GetUI<UIMapMain>(UIType.MapMain)?.uiPlayerInfo?.btnNextMonth?.onClick.Invoke();
            }
            return GameHelper.GetGameTotalMonth() > m.Month && !ModMaster.MonthInProgress
                && !GameHelper.IsSaveInProgress && !DataMgr.isSaveData && (DateTime.Now - m.At).TotalSeconds > 5;
        }
        /// <summary>
        /// Clicks the next month button of the map. The game first shows the temporary inventory when it holds items (it
        /// waits for the player there): emptied before (a test save, restored after the run).
        /// </summary>
        private static string NextMonth(AutoTestContext c)
        {
            DismissDramas();
            var temp = g.data.world.tempProps;
            var items = temp.allProps.ToArray();
            foreach (var p in items) temp.DelProps(p.propsID, p.propsCount);
            if (items.Length > 0) c.Info($"temporary inventory emptied ({items.Length} items)");
            CloseAll();
            var btn = g.ui.GetUI<UIMapMain>(UIType.MapMain)?.uiPlayerInfo?.btnNextMonth;
            if (btn == null || !btn.gameObject.activeInHierarchy || !btn.interactable) return "no next month button";
            btn.onClick.Invoke();
            return null;
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            Mark m = null;
            bool? r1 = null, r2 = null, r3 = null, r4 = null, r5 = null;
            var clicked = new bool[1];
            return new Scenario { Id = "TI-11", Feature = "Autotest", Title = "Investigation: SaveData events, saves of every path, next month button", Kind = ScenarioKind.Tool, Overlay = false }
                // (1) a save of ModLib
                .Step("ModLib save", c =>
                {
                    DismissDramas();
                    GameHelper.TickSaves();
                    m = Mark.Now();
                    MonstStrongerEvent.Instance.Counter += 3;
                    GameHelper.SaveGame(ok => r1 = ok);
                })
                .Wait("saved (ModLib)", c => r1.HasValue && !GameHelper.IsSaveInProgress, 60000, 200)
                .Step("checked (ModLib)", c =>
                {
                    c.AssertEqual(true, r1, "result");
                    CheckSaves(c, m, "ModLib save", 1);
                })
                // (2) the save path of the game: g.data.SaveData called directly
                .Step("direct save", c =>
                {
                    m = Mark.Now();
                    MonstStrongerEvent.Instance.Counter += 3;
                    g.data.SaveData(ActionHelper.TracedIl2Action<bool>(ok => r2 = ok));
                })
                .Wait("saved (direct)", c => r2.HasValue && !DataMgr.isSaveData, 60000, 200)
                .Step("checked (direct)", c =>
                {
                    c.AssertEqual(true, r2, "result");
                    CheckSaves(c, m, "direct save", 0);
                }, 500)
                // (3) two saves at once: one running, one follow-up
                .Step("two saves at once", c =>
                {
                    m = Mark.Now();
                    MonstStrongerEvent.Instance.Counter += 3;
                    GameHelper.SaveGame(ok => r3 = ok);
                    GameHelper.SaveGame(ok => r4 = ok);
                })
                .Wait("saved (two)", c => r3.HasValue && r4.HasValue && !GameHelper.IsSaveInProgress, 120000, 200)
                .Step("checked (two)", c =>
                {
                    c.AssertEqual(true, r3, "first result");
                    c.AssertEqual(true, r4, "follow-up result");
                    CheckSaves(c, m, "two saves", 2);
                })
                // (5) the next month button of the map: month run of the game and its saves
                .Step("next month button", c =>
                {
                    m = Mark.Now();
                    clicked[0] = false;
                    MonstStrongerEvent.Instance.Counter += 3;
                    var err = NextMonth(c);
                    c.Assert(err == null, $"next month clicked ({err ?? "ok"})");
                }, 1000)
                .Wait("month run done (button)", c => MonthDone(m, clicked), 300000, 500)
                .Step("checked (button)", c =>
                {
                    c.AssertEqual(m.Month + 1, GameHelper.GetGameTotalMonth(), "one month passed");
                    CheckSaves(c, m, "next month button", -1);
                    c.Assert(GameHelper.SaveEpoch > m.Epoch, "ModLib saved at the end of the month (OnWorldRunEnd)");
                })
                // (6) the same, no save of ModLib at the end of the month: does the game save by itself
                .Step("next month button, no save of ModLib", c =>
                {
                    m = Mark.Now();
                    clicked[0] = false;
                    ModMaster.NoSaveOnWorldRunEnd = true;
                    var err = NextMonth(c);
                    c.Assert(err == null, $"next month clicked ({err ?? "ok"})");
                }, 1000)
                .Wait("month run done (no ModLib save)", c => MonthDone(m, clicked), 300000, 500)
                .Step("checked (no ModLib save)", c =>
                {
                    ModMaster.NoSaveOnWorldRunEnd = false;
                    c.AssertEqual(m.Month + 1, GameHelper.GetGameTotalMonth(), "one month passed");
                    CheckSaves(c, m, "next month, no ModLib save", 0, 0);
                    var own = SaveDiagnosticsHelper.NativeSaveResults - m.Native;
                    c.Info(own > 0 ? $"the game saved by itself at the end of the month ({own}), seen by the patch" : "the game did not save by itself at the end of the month");
                })
                // (4) a save while a month runs spread over frames: OnSave finishes it before the game writes
                .Step("save during a sliced month", c =>
                {
                    DismissDramas();
                    m = Mark.Now();
                    ModMaster.NoSaveOnWorldRunEnd = true;
                    g.world.run.AddDay(g.world.run.roundDayMax + 1, false);
                    ModMaster.SliceNextMonth = 1;
                    EventHelper.CallGameEvent<WorldRunStart>(EGameType.WorldRunStart);
                    EventHelper.CallGameEvent<WorldRunEnd>(EGameType.WorldRunEnd);
                    ModMaster.SliceNextMonth = 0;
                    var inProgress = ModMaster.MonthInProgress;
                    c.Info($"month in progress before the save: {inProgress} ({ModMaster.MonthProgress:P0})");
                    MonstStrongerEvent.Instance.Counter += 3;
                    GameHelper.SaveGame(ok => r5 = ok);
                    c.AssertEqual(false, ModMaster.MonthInProgress, "the month finished by OnSave before g.data.SaveData");
                    if (!inProgress) c.Info("the month was not spread (done in one go): finish not tested");
                })
                .Wait("saved (sliced month)", c => r5.HasValue && !GameHelper.IsSaveInProgress, 60000, 200)
                .Step("checked (sliced month)", c =>
                {
                    ModMaster.NoSaveOnWorldRunEnd = false;
                    c.AssertEqual(true, r5, "result");
                    c.AssertEqual(m.Month + 1, GameHelper.GetGameTotalMonth(), "one month passed");
                    CheckSaves(c, m, "save during a sliced month", 1);
                })
                // (7) UnitDynPropertyEnum.Set: the field replaced, the old DynInt whole (its class pointer)
                .Step("UnitDynPropertyEnum.Set", c =>
                {
                    var d = Player.data.dynUnitData;
                    var mp = UnitDynPropertyEnum.Mp.Get(d);
                    var sp = UnitDynPropertyEnum.Sp.Get(d);
                    var dynClass = Il2CppClassPointerStore<DynInt>.NativeClassPtr;
                    var mpValue = mp.value;
                    c.AssertEqual(dynClass, IL2CPP.il2cpp_object_get_class(mp.Pointer), "class of the DynInt before");
                    UnitDynPropertyEnum.Mp.Set(d, sp);
                    var now = UnitDynPropertyEnum.Mp.Get(d);
                    c.AssertEqual(sp.Pointer, now.Pointer, "the field holds the new DynInt");
                    c.AssertEqual(dynClass, IL2CPP.il2cpp_object_get_class(mp.Pointer), "the old DynInt whole (class pointer)");
                    c.AssertEqual(dynClass, IL2CPP.il2cpp_object_get_class(sp.Pointer), "the new DynInt whole (class pointer)");
                    UnitDynPropertyEnum.Mp.Set(d, mp);
                    c.AssertEqual(mp.Pointer, UnitDynPropertyEnum.Mp.Get(d).Pointer, "restored");
                    c.AssertEqual(mpValue, UnitDynPropertyEnum.Mp.Get(d).value, "value unchanged");
                    r1 = null;
                    m = Mark.Now();
                    GameHelper.SaveGame(ok => r1 = ok);
                })
                .Wait("saved (last)", c => r1.HasValue && !GameHelper.IsSaveInProgress, 60000, 200)
                .Step("checked (last)", c =>
                {
                    c.AssertEqual(true, r1, "result");
                    CheckSaves(c, m, "last save", 1);
                });
        }
    }
}
