using ModLib.AutoTest;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Mod;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using System;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Progression
{
    /// <summary>
    /// TG-21 (SliceLifeQuestEvent/ChallengeQuestEvent): Quest chains have a consistent state.
    /// </summary>
    public class TG21_SliceLifeQuestEvent : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-21";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TG-21", Feature = "SliceLifeQuestEvent/ChallengeQuestEvent", Title = "Quest chains have a consistent state" }
                .Step("quests", c =>
                {
                    var s = SliceLifeQuestEvent.Instance;
                    c.AssertBetween(s.TaskLevel, 0, SliceLifeQuestEvent.TaskInfo.Count, "slice-life level");
                    var next = SliceLifeQuestEvent.TaskInfo.FirstOrDefault(x => x.TaskLevel == s.TaskLevel + 1);
                    if (next != null && next.ActiveCondition())
                        c.Assert(Player.GetTask(next.TaskId).ToArray().Any(), $"slice-life task {next.TaskId} active");
                    var ch = ChallengeQuestEvent.Instance;
                    c.AssertBetween(ch.TaskLevel, 0, ChallengeQuestEvent.TaskInfo.Count, "challenge level");
                    var chNext = ChallengeQuestEvent.TaskInfo.FirstOrDefault(x => x.TaskLevel == ch.TaskLevel + 1);
                    if (chNext != null)
                    {
                        c.Assert(Player.GetTask(chNext.TaskId).ToArray().Any(), $"challenge task {chNext.TaskId} active");
                        c.Assert(ch.CurrentWins < chNext.RequiredWins, $"wins {ch.CurrentWins} < required {chNext.RequiredWins}");
                    }
                })
                .Step("slice of life: the next level at once", c =>
                {
                    // 6.5.3: a level completed creates the next quest the same month (or tells the year it opens)
                    var s = SliceLifeQuestEvent.Instance;
                    var cur = SliceLifeQuestEvent.TaskInfo.FirstOrDefault(x => x.TaskLevel == s.TaskLevel + 1);
                    if (cur == null) { c.Skip("every level done"); return; }
                    var level0 = s.TaskLevel; var count0 = s.LastCount;
                    c.Bag["slice"] = level0; c.Bag["sliceCount"] = count0;
                    var task = s.AddTask() ?? Player.GetTask(cur.TaskId).ToArray().FirstOrDefault();
                    if (!c.Assert(task != null, $"quest of level {cur.TaskLevel} active")) return;
                    var t104 = task.TryCast<Task104>();
                    t104.taskData.curCount = t104.data.task104Item.requireNumber - 1;
                    s.OnMonthly();
                    c.AssertEqual(level0 + 1, s.TaskLevel, $"level {level0 + 1} completed");
                    var next = SliceLifeQuestEvent.TaskInfo.FirstOrDefault(x => x.TaskLevel == s.TaskLevel + 1);
                    var keys = TaoistLogEvent.Instance.Entries.Select(x => x.Key).ToList();
                    if (next == null) c.Assert(keys.Contains("log_slicelife_done"), "the last level: logged");
                    else if (next.ActiveCondition())
                    {
                        c.Assert(Player.GetTask(next.TaskId).ToArray().Any(), $"quest of level {next.TaskLevel} created at once");
                        c.Assert(keys.Contains("log_slicelife_level"), "Taoist log: the next level begins");
                    }
                    else c.Assert(keys.Contains("log_slicelife_locked"), $"Taoist log: level {next.TaskLevel} opens in year {next.FromYear}");
                })
                .Step("challenge: the next level at once", c =>
                {
                    var ch = ChallengeQuestEvent.Instance;
                    if (ch.TaskLevel >= ChallengeQuestEvent.TaskInfo.Count) { c.Skip("every level done"); return; }
                    c.Bag["challenge"] = ch.TaskLevel; c.Bag["wins"] = ch.CurrentWins;
                    c.Bag["defeated"] = ch.DefeatedOpponents.ToList();
                    var level0 = ch.TaskLevel;
                    ch.CompleteTask();
                    c.AssertEqual(level0 + 1, ch.TaskLevel, $"level {level0 + 1} completed");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_challenge_level"), "Taoist log");
                    var next = ChallengeQuestEvent.TaskInfo.FirstOrDefault(x => x.TaskLevel == ch.TaskLevel + 1);
                    if (next != null) c.Assert(Player.GetTask(next.TaskId).ToArray().Any(), $"quest of level {next.TaskLevel} created at once (out of a battle)");
                })
                .Step("restore", c =>
                {
                    var s = SliceLifeQuestEvent.Instance;
                    if (c.Bag.ContainsKey("slice"))
                    {
                        s.RemoveTask();
                        s.TaskLevel = (int)c.Bag["slice"];
                        s.LastCount = (int)c.Bag["sliceCount"];
                        if (s.TaskLevel > 0) s.AddLuck(); else s.RemoveLuck();
                        s.AddTask();
                    }
                    var ch = ChallengeQuestEvent.Instance;
                    if (c.Bag.ContainsKey("challenge"))
                    {
                        ch.RemoveTask();
                        ch.TaskLevel = (int)c.Bag["challenge"];
                        ch.CurrentWins = (int)c.Bag["wins"];
                        ch.DefeatedOpponents = (System.Collections.Generic.List<string>)c.Bag["defeated"];
                        if (ch.TaskLevel > 0) ch.AddLuck(); else ch.RemoveLuck();
                        ch.AddTask();
                    }
                    c.Info($"levels restored: slice of life {s.TaskLevel}, challenge {ch.TaskLevel}");
                });
        }
    }
}
