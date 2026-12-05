using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Story;
using Newtonsoft.Json;
using System.IO;
using System.Linq;

namespace UnitTests.Taoist
{
    /// <summary>
    /// The history of the storylines (6.6.0, the "Stories" window of Taoist Settings): StoryState.AddHistory keeps the
    /// lines in order, at most HISTORY_MAX, a step shown again is not written twice, it goes through the save (JSON), and
    /// its texts exist in every language. The window and the recording in the game: the TS-xx scenarios.
    /// </summary>
    [TestClass]
    public class StoryHistoryTests
    {
        private static StoryLogEntry E(string role, string text, int month = 1, bool choice = false) =>
            new StoryLogEntry { Year = 1, Month = month, Role = role, Name = role, Text = text, Choice = choice };

        [TestMethod, Description("AddHistory: in order; empty texts dropped; a line shown again in the same month not written twice; choices always kept")]
        public void Order_And_Repeats()
        {
            var s = new StoryState { Id = "A" };
            s.AddHistory(E("", "Rain on the road."));
            s.AddHistory(E("A", "\"Who are you?\""));
            s.AddHistory(E("p", "Help her", choice: true));
            s.AddHistory(E("A", "  "));
            s.AddHistory(null);
            s.AddHistory(E("A", "\"Who are you?\""));                  // the step shown again (not enough spirit stones)
            s.AddHistory(E("p", "Help her", choice: true));            // chosen again: kept
            s.AddHistory(E("A", "\"Who are you?\"", month: 2));       // another month: kept
            Check.Eq(5, s.History.Count, "entries");
            Check.Eq("Rain on the road.", s.History[0].Text, "the oldest first");
            Check.Eq(2, s.History.Count(x => x.Choice), "both choices");
        }

        [TestMethod, Description("AddHistory: at most HISTORY_MAX entries, the oldest dropped")]
        public void Cap()
        {
            var s = new StoryState { Id = "G" };
            for (var i = 0; i < StoryState.HISTORY_MAX + 50; i++) s.AddHistory(E("W", "line " + i, i % 12 + 1));
            Check.Eq(StoryState.HISTORY_MAX, s.History.Count, "capped");
            Check.Eq("line 50", s.History[0].Text, "the oldest ones dropped");
            Check.Eq("line " + (StoryState.HISTORY_MAX + 49), s.History.Last().Text, "the newest kept");
        }

        [TestMethod, Description("The history goes through the save (JSON) and an old save without it reads an empty history")]
        public void Save()
        {
            var s = new StoryState { Id = "B" };
            s.AddHistory(E("H", "\"My debt...\""));
            s.AddHistory(E("!", "Merchant Prince"));
            var back = JsonConvert.DeserializeObject<StoryState>(JsonConvert.SerializeObject(s));
            Check.Eq(2, back.History.Count, "entries kept");
            Check.Eq("!", back.History[1].Role, "role kept");
            var old = JsonConvert.DeserializeObject<StoryState>("{\"Id\":\"B\",\"Act\":2}");
            Check.True(old.History != null && old.History.Count == 0, "an old save: an empty history", null);
        }

        [TestMethod, Description("Texts of the Stories window in the main localText and the 8 languages")]
        public void Texts()
        {
            var conf = Path.Combine(TestSetup.RepoRoot, "3161035078", "ModProject", "ModConf");
            var keys = new[] { "setting_stories", "story_hist_title", "story_hist_empty", "story_hist_ended", "story_hist_closed_title", "story_hist_act", "story_hist_none", "story_hist_closed" };
            foreach (var dir in new[] { conf }.Concat(new[] { "de", "es", "fr", "ja", "la", "ru", "th", "vi" }.Select(l => Path.Combine(conf, l))))
            {
                var all = string.Join("\n", Directory.GetFiles(dir, "*localText*.json").Select(File.ReadAllText));
                foreach (var k in keys) Check.True(all.Contains($"\"key\": \"{k}\""), $"{k} in {Path.GetFileName(dir)}", null);
            }
        }
    }
}
