using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.IO;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Time
{
    /// <summary>
    /// TX-13 (TimeSkipEvent checkpoint saves): repeated 5-year skips (60 months) with sliced and unsliced monthly
    /// processing. Records InvalidCastException counts in Player.log (does not suppress or rewrite data). When Dao of
    /// Creation (<c>rLvJjS</c> / assembly present) is loaded, runs the same pair again. Prefer identical disposable
    /// starting saves across a parallel matrix outside this scenario. Requires ModLib result-aware SaveGame.
    /// </summary>
    public class TX13_SeclusionSaveMatrix : IScenarioDefinition
    {
        public string Id => "TX-13";

        private const int FIVE_YEARS = 60;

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

        private static bool DaoOfCreationLoaded()
        {
            try
            {
                return AppDomain.CurrentDomain.GetAssemblies().Any(a =>
                {
                    var n = a.GetName().Name ?? string.Empty;
                    return n.IndexOf("rLvJjS", StringComparison.OrdinalIgnoreCase) >= 0
                        || n.IndexOf("DaoOfCreation", StringComparison.OrdinalIgnoreCase) >= 0
                        || n.IndexOf("Creation", StringComparison.OrdinalIgnoreCase) >= 0 && n.IndexOf("Dao", StringComparison.OrdinalIgnoreCase) >= 0;
                });
            }
            catch { return false; }
        }

        private static Scenario SkipFiveYears(Scenario s, string label, int? sliceMs)
        {
            return s
                .Step(label + ": start", c =>
                {
                    DismissDramas();
                    TimeSkipEvent.HidePlayer = true;
                    TimeSkipEvent.NoInterrupt = true;
                    TimeSkipEvent.FullSimulation = false;
                    TimeSkipEvent.SliceOverrideMs = sliceMs;
                    c.Bag["month"] = GameHelper.GetGameTotalMonth();
                    c.Bag["cast"] = CountInPlayerLog("InvalidCastException");
                    c.Bag["interrupted"] = false;
                    TimeSkipEvent.Instance.SkipTime(FIVE_YEARS);
                })
                .Wait(label + ": wait", c => !TimeSkipEvent.Instance.IsProcessing, 3600000, 2000)
                .Step(label + ": assert", c =>
                {
                    TimeSkipEvent.SliceOverrideMs = null;
                    var passed = GameHelper.GetGameTotalMonth() - (int)c.Bag["month"];
                    var t = TimeSkipEvent.Instance.LastTiming;
                    c.Info($"{label}: {t}; Interrupted={TimeSkipEvent.Instance.Interrupted}");
                    c.Assert(!TimeSkipEvent.Instance.Interrupted, $"{label}: skip completed without checkpoint interrupt");
                    c.AssertEqual(FIVE_YEARS, passed, $"{label}: 60 months passed");
                    c.AssertEqual(TimeSkipEvent.SAVES, t.GameRuns, $"{label}: {TimeSkipEvent.SAVES} game-month checkpoints");
                    c.Assert(!GameHelper.IsSaveInProgress, $"{label}: save idle");
                    c.Assert(GameHelper.LastSaveSucceeded != false, $"{label}: last save not a recorded failure");
                    var before = (int)c.Bag["cast"];
                    var now = CountInPlayerLog("InvalidCastException");
                    if (before >= 0 && now >= 0)
                        c.AssertEqual(before, now, $"{label}: no new InvalidCastException in Player.log");
                    else
                        c.Info($"{label}: Player.log not readable for InvalidCast count");
                    DismissDramas();
                    TimeSkipEvent.HidePlayer = false;
                    TimeSkipEvent.NoInterrupt = false;
                });
        }

        public Scenario Create()
        {
            var s = new Scenario
            {
                Id = "TX-13",
                Feature = "TimeSkipEvent/SaveGame",
                Title = "Five-year skip matrix: sliced/unsliced (± Dao of Creation when loaded)",
                Overlay = false
            };
            s = SkipFiveYears(s, "Taoist sliced", TimeSkipEvent.MONTH_SLICE_MS);
            s = SkipFiveYears(s, "Taoist unsliced", 0);
            s = s.Step("dao of creation gate", c =>
            {
                var doc = DaoOfCreationLoaded();
                c.Bag["doc"] = doc;
                c.Info(doc
                    ? "Dao of Creation assembly detected — running DOC sliced/unsliced pair"
                    : "Dao of Creation not loaded — skipping DOC legs (run the same disposable save with rLvJjS enabled for the full matrix)");
            });
            // DOC legs: same steps; SkipFiveYears always runs — gate by early-out inside start when !doc
            s = s
                .Step("DOC sliced: start", c =>
                {
                    if (!(bool)c.Bag["doc"]) { c.Info("skip DOC sliced"); return; }
                    DismissDramas();
                    TimeSkipEvent.HidePlayer = true; TimeSkipEvent.NoInterrupt = true; TimeSkipEvent.FullSimulation = false;
                    TimeSkipEvent.SliceOverrideMs = TimeSkipEvent.MONTH_SLICE_MS;
                    c.Bag["monthDocS"] = GameHelper.GetGameTotalMonth();
                    c.Bag["castDocS"] = CountInPlayerLog("InvalidCastException");
                    TimeSkipEvent.Instance.SkipTime(FIVE_YEARS);
                })
                .Wait("DOC sliced: wait", c => !(bool)c.Bag["doc"] || !TimeSkipEvent.Instance.IsProcessing, 3600000, 2000)
                .Step("DOC sliced: assert", c =>
                {
                    TimeSkipEvent.SliceOverrideMs = null;
                    if (!(bool)c.Bag["doc"]) return;
                    var passed = GameHelper.GetGameTotalMonth() - (int)c.Bag["monthDocS"];
                    c.Assert(!TimeSkipEvent.Instance.Interrupted, "DOC sliced: no interrupt");
                    c.AssertEqual(FIVE_YEARS, passed, "DOC sliced: 60 months");
                    var before = (int)c.Bag["castDocS"];
                    var now = CountInPlayerLog("InvalidCastException");
                    if (before >= 0 && now >= 0)
                        c.AssertEqual(before, now, "DOC sliced: no new InvalidCastException");
                    DismissDramas();
                    TimeSkipEvent.HidePlayer = false; TimeSkipEvent.NoInterrupt = false;
                })
                .Step("DOC unsliced: start", c =>
                {
                    if (!(bool)c.Bag["doc"]) { c.Info("skip DOC unsliced"); return; }
                    DismissDramas();
                    TimeSkipEvent.HidePlayer = true; TimeSkipEvent.NoInterrupt = true; TimeSkipEvent.FullSimulation = false;
                    TimeSkipEvent.SliceOverrideMs = 0;
                    c.Bag["monthDocU"] = GameHelper.GetGameTotalMonth();
                    c.Bag["castDocU"] = CountInPlayerLog("InvalidCastException");
                    TimeSkipEvent.Instance.SkipTime(FIVE_YEARS);
                })
                .Wait("DOC unsliced: wait", c => !(bool)c.Bag["doc"] || !TimeSkipEvent.Instance.IsProcessing, 3600000, 2000)
                .Step("DOC unsliced: assert", c =>
                {
                    TimeSkipEvent.SliceOverrideMs = null;
                    if (!(bool)c.Bag["doc"]) return;
                    var passed = GameHelper.GetGameTotalMonth() - (int)c.Bag["monthDocU"];
                    c.Assert(!TimeSkipEvent.Instance.Interrupted, "DOC unsliced: no interrupt");
                    c.AssertEqual(FIVE_YEARS, passed, "DOC unsliced: 60 months");
                    var before = (int)c.Bag["castDocU"];
                    var now = CountInPlayerLog("InvalidCastException");
                    if (before >= 0 && now >= 0)
                        c.AssertEqual(before, now, "DOC unsliced: no new InvalidCastException");
                    DismissDramas();
                    TimeSkipEvent.HidePlayer = false; TimeSkipEvent.NoInterrupt = false;
                });
            return s;
        }
    }
}
