using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.AutoTest.Scenarios.Tool;
using MOD_nE7UL2.Mod;
using System;
using System.IO;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Time
{
    /// <summary>
    /// TX-13 (TimeSkipEvent, save points): a 5-year skip (a seclusion) with the months of the mods spread over frames,
    /// the same in one frame (SliceOverrideMs = 0), then a skip of a game whose save fails: it stops at its first save
    /// point, even with NoInterrupt (only the dramas / battles of the tests go on). Each skip: months passed, month runs
    /// of the game, saves of ModLib (one a save point), last save, no new InvalidCastException in Player.log. With Dao
    /// of Creation loaded the same skips run with it (noted in the infos). Changes the save (restored by run-autotest.ps1).
    /// </summary>
    public class TX13_SeclusionSaveMatrix : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TX-13";

        private const int FIVE_YEARS = 60;
        private const int ONE_YEAR = 12;
        private const string MARK = "TX13_placeholder";

        private static string PlayerLog => Path.Combine(UnityEngine.Application.persistentDataPath, "Player.log");

        /// <summary>Times the text is in Player.log (-1 when not readable).</summary>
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

        private static bool DaoOfCreationLoaded() =>
            AppDomain.CurrentDomain.GetAssemblies().Any(a => (a.GetName().Name ?? string.Empty).IndexOf("rLvJjS", StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>Starts a skip of the months: player hidden, no drama stop, the months of the mods sliced as given (null: default).</summary>
        private static void StartSkip(AutoTestContext c, int months, int? sliceMs)
        {
            DismissDramas();
            TimeSkipEvent.HidePlayer = true;
            TimeSkipEvent.NoInterrupt = true;
            TimeSkipEvent.FullSimulation = false;
            TimeSkipEvent.SliceOverrideMs = sliceMs;
            c.Bag["month"] = GameHelper.GetGameTotalMonth();
            c.Bag["epoch"] = GameHelper.SaveEpoch;
            c.Bag["cast"] = CountInPlayerLog("InvalidCastException");
            TimeSkipEvent.Instance.SkipTime(months);
        }

        /// <summary>Settings of the tests back to normal.</summary>
        private static void EndSkip()
        {
            TimeSkipEvent.SliceOverrideMs = null;
            TimeSkipEvent.HidePlayer = false;
            TimeSkipEvent.NoInterrupt = false;
            DismissDramas();
        }

        /// <summary>A 5-year skip and its checks.</summary>
        private static Scenario FiveYears(Scenario s, string label, int? sliceMs) => s
            .Step($"{label}: 5 years", c => StartSkip(c, FIVE_YEARS, sliceMs))
            .Wait($"{label}: the skip ends", c => !TimeSkipEvent.Instance.IsProcessing && !GameHelper.IsSaveInProgress, 3600000, 2000)
            .Step($"{label}: checked", c =>
            {
                var t = TimeSkipEvent.Instance.LastTiming;
                var saves = GameHelper.SaveEpoch - (int)c.Bag["epoch"];
                c.Info($"{label}: {t}; saves of ModLib {saves}");
                c.Assert(!TimeSkipEvent.Instance.Interrupted, $"{label}: not stopped");
                c.AssertEqual(FIVE_YEARS, GameHelper.GetGameTotalMonth() - (int)c.Bag["month"], $"{label}: months passed");
                c.AssertEqual(TimeSkipEvent.SAVES, t.GameRuns, $"{label}: month runs of the game (save points)");
                c.AssertEqual(TimeSkipEvent.SAVES, saves, $"{label}: one save of ModLib a save point");
                c.AssertEqual(true, GameHelper.LastSaveSucceeded, $"{label}: last save");
                var before = (int)c.Bag["cast"];
                var now = CountInPlayerLog("InvalidCastException");
                if (before >= 0 && now >= 0) c.AssertEqual(before, now, $"{label}: no new InvalidCastException");
                else c.Info($"{label}: Player.log not readable");
                c.Assert(!g.ui.HasUI(UIType.Loading), $"{label}: loading window closed");
                EndSkip();
            });

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            Il2CppSystem.Collections.Generic.List<string> list = null;
            var index = -1;
            bool? repaired = null;
            var s = new Scenario { Id = "TX-13", Feature = "TimeSkipEvent", Title = "Time skip save points: 5 years sliced / one frame, a failed save stops the skip", Overlay = false }
                .Step("mods", c => c.Info(DaoOfCreationLoaded() ? "Dao of Creation loaded: the skips run with it" : "Dao of Creation not loaded: Taoist only"));
            s = FiveYears(s, "sliced", null);
            s = FiveYears(s, "one frame", 0);
            return s
                .Step("broken save: 1 year", c =>
                {
                    foreach (var kv in g.data.buildSchool.allBuild)
                    {
                        if (kv.Value?.npcIn == null) continue;
                        list = kv.Value.npcIn;
                        break;
                    }
                    if (!c.Assert(list != null, "a sect with npcIn")) return;
                    list.Add(MARK);
                    index = list.Count - 1;
                    var err = TI09_SaveFailure.PutInt(list, index, 12345);
                    if (!c.Assert(err == null, $"Int32 put into npcIn ({err ?? "ok"})")) { list.RemoveAt(index); index = -1; return; }
                    StartSkip(c, ONE_YEAR, null);
                })
                .Wait("broken save: the skip ends", c => index < 0 || !TimeSkipEvent.Instance.IsProcessing && !GameHelper.IsSaveInProgress, 1200000, 2000)
                .Step("broken save: stopped at the first save point", c =>
                {
                    if (index < 0) return;
                    var passed = GameHelper.GetGameTotalMonth() - (int)c.Bag["month"];
                    c.Info($"broken save: {TimeSkipEvent.Instance.LastTiming}");
                    c.Assert(TimeSkipEvent.Instance.Interrupted, "stopped (even with NoInterrupt)");
                    c.AssertEqual(TimeSkipEvent.SaveEvery(ONE_YEAR), passed, "months passed: up to the first save point");
                    c.AssertEqual(false, GameHelper.LastSaveSucceeded, "the save failed");
                    c.Assert(!g.ui.HasUI(UIType.Loading), "loading window closed");
                    EndSkip();
                    CloseAll();
                    // repaired: the value taken out, saved again
                    if (index < list.Count) list.RemoveAt(index);
                    index = -1;
                    GameHelper.SaveGame(ok => repaired = ok);
                })
                .Wait("saved after the repair", c => repaired.HasValue || list == null, 120000, 200)
                .Step("saved", c =>
                {
                    if (list != null) c.AssertEqual(true, repaired, "save after the repair");
                    EndSkip();
                });
        }
    }
}
