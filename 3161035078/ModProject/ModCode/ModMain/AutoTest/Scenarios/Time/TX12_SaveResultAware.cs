using ModLib.AutoTest;
using ModLib.Helper;
using System;
using System.IO;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Time
{
    /// <summary>
    /// TX-12 (ModLib SaveRequestCoordinator / GameHelper.SaveGame(Action&lt;bool&gt;)): a save delivers its native
    /// bool to the owning callback; two SaveGame calls coalesce so the second callback belongs to the follow-up;
    /// ObserveSaveSince(require) fails closed when no save ran. Changes the save (restored by run-autotest.ps1).
    /// Requires ModLib with result-aware SaveGame (2.3.13+).
    /// </summary>
    public class TX12_SaveResultAware : IScenarioDefinition
    {
        public string Id => "TX-12";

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

        public Scenario Create()
        {
            return new Scenario { Id = "TX-12", Feature = "GameHelper.SaveGame/SaveRequestCoordinator", Title = "Result-aware save callbacks and coalesced follow-up" }
                .Step("single save callback", c =>
                {
                    c.Bag["cast"] = CountInPlayerLog("InvalidCastException");
                    c.Bag["epoch"] = GameHelper.SaveEpoch;
                    c.Bag["done"] = false;
                    c.Bag["ok"] = false;
                    GameHelper.SaveGame(ok =>
                    {
                        c.Bag["ok"] = ok;
                        c.Bag["done"] = true;
                    });
                })
                .Wait("save callback", c => (bool)c.Bag["done"] && !GameHelper.IsSaveInProgress, 60000, 200)
                .Step("single save asserts", c =>
                {
                    c.Assert((bool)c.Bag["ok"], "native save reported success");
                    c.AssertEqual(true, GameHelper.LastSaveSucceeded, "LastSaveSucceeded");
                    c.Assert(GameHelper.SaveEpoch > (int)c.Bag["epoch"], "SaveEpoch advanced");
                })
                .Step("overlapping saves", c =>
                {
                    c.Bag["first"] = null;
                    c.Bag["second"] = null;
                    c.Bag["firstDone"] = false;
                    c.Bag["secondDone"] = false;
                    var epoch = GameHelper.SaveEpoch;
                    c.Bag["epoch2"] = epoch;
                    GameHelper.SaveGame(ok => { c.Bag["first"] = ok; c.Bag["firstDone"] = true; });
                    GameHelper.SaveGame(ok => { c.Bag["second"] = ok; c.Bag["secondDone"] = true; });
                    c.Info($"overlapping SaveGame queued (epoch was {epoch})");
                })
                .Wait("both callbacks", c => (bool)c.Bag["firstDone"] && (bool)c.Bag["secondDone"] && !GameHelper.IsSaveInProgress, 120000, 200)
                .Step("overlap asserts", c =>
                {
                    c.AssertEqual(true, c.Bag["first"], "in-flight callback success");
                    c.AssertEqual(true, c.Bag["second"], "follow-up callback success");
                    c.Assert(GameHelper.SaveEpoch >= (int)c.Bag["epoch2"] + 2, "two coordinator saves (in-flight + follow-up)");
                    var before = (int)c.Bag["cast"];
                    var now = CountInPlayerLog("InvalidCastException");
                    if (before >= 0 && now >= 0)
                        c.AssertEqual(before, now, "no new InvalidCastException during TX-12 saves");
                })
                .Step("observe require without save", c =>
                {
                    c.Bag["obs"] = null;
                    var epoch = GameHelper.SaveEpoch;
                    GameHelper.ObserveSaveSince(epoch, requireSave: true, ok => c.Bag["obs"] = ok);
                })
                .Wait("observe idle", c => c.Bag["obs"] != null && !GameHelper.IsSaveInProgress, 10000, 100)
                .Step("observe require asserts", c =>
                {
                    c.AssertEqual(false, c.Bag["obs"], "ObserveSaveSince(require) is false when no save ran");
                });
        }
    }
}
