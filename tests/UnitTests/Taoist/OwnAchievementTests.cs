using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UnitTests.Taoist
{
    /// <summary>
    /// The achievements of Taoist of its own (6.6.0, TaoistOwnAchievements): the list (unique ids, levels 1-6, the
    /// storylines and crafts covered) and its texts in every language. Their conditions in the game: TG-112.
    /// </summary>
    [TestClass]
    public class OwnAchievementTests
    {
        private static readonly List<(string id, string group, int level)> SPECS = TaoistOwnAchievements.Specs().ToList();

        [TestMethod, Description("Ids unique; levels 1-6; groups story / path")]
        public void Specs_WellFormed()
        {
            Assert.AreEqual(SPECS.Count, SPECS.Select(x => x.id).Distinct().Count(), "unique ids");
            Assert.IsTrue(SPECS.All(x => x.level >= 1 && x.level <= 6), "levels 1-6");
            Assert.IsTrue(SPECS.All(x => x.group == TaoistOwnAchievements.STORY || x.group == TaoistOwnAchievements.PATH), "groups");
        }

        [TestMethod, Description("One achievement a storyline (A-S) and a craft; every best ending is of a known line")]
        public void Specs_Cover_Lines_And_Crafts()
        {
            foreach (var l in TaoistOwnAchievements.LINES) Assert.IsTrue(SPECS.Any(x => x.id == "story_" + l), "line " + l);
            foreach (var c in TaoistOwnAchievements.CRAFTS) Assert.IsTrue(SPECS.Any(x => x.id == "craft_" + c), "craft " + c);
            foreach (var (ending, _) in TaoistOwnAchievements.BEST) CollectionAssert.Contains(TaoistOwnAchievements.LINES, ending.Substring(0, 1), ending);
            Assert.AreEqual(6, SPECS.Single(x => x.id == "best_L_ClearHeart").level, "Clear Heart: the highest level");
        }

        private static string ConfDir()
        {
            var dir = new DirectoryInfo(System.AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "3161035078"))) dir = dir.Parent;
            Assert.IsNotNull(dir, "repository root");
            return Path.Combine(dir.FullName, "3161035078", "ModProject", "ModConf");
        }

        private static HashSet<string> Keys(string path) =>
            new HashSet<string>(JArray.Parse(File.ReadAllText(path)).OfType<JObject>().Select(x => (string)x["key"]));

        [TestMethod, Description("The name and condition text of every achievement and the 2 group names exist in the main file and the 8 locales")]
        public void Texts_All_Languages()
        {
            var conf = ConfDir();
            var need = SPECS.SelectMany(x => { var k = TaoistOwnAchievements.TextKeys(x.id); return new[] { k.name, k.cond }; })
                .Concat(new[] { "ach_group_story", "ach_group_path" }).Distinct().ToList();
            var files = new[] { "" }.Concat(new[] { "de", "es", "fr", "ja", "la", "ru", "th", "vi" });
            foreach (var l in files)
            {
                var keys = Keys(Path.Combine(conf, l, "features_localText.json"));
                foreach (var k in need) Assert.IsTrue(keys.Contains(k), $"{k} in {l}/features_localText.json");
            }
        }
    }
}
