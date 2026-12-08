using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using System.IO;
using System.Linq;

namespace UnitTests.Taoist
{
    /// <summary>
    /// The achievements of Taoist (6.6.0, TaoistAchievements): P 100 a level, the value of a stat by level (nullify whole
    /// charges, the resistances of Dao of Creation), the stat of an achievement stable by its id and one of the pool, the
    /// tiers (difficulty, score, achieved in this save), the texts. In the game: TG-112, TT-10.
    /// </summary>
    [TestClass]
    public class AchievementTests
    {
        [TestMethod, Description("Penalty: 100 P a level, the level kept in 1..6")]
        public void Penalty()
        {
            Check.Eq(100, TaoistAchievements.Penalty(1), "level 1");
            Check.Eq(600, TaoistAchievements.Penalty(6), "level 6");
            Check.Eq(100, TaoistAchievements.Penalty(0), "below 1");
            Check.Eq(600, TaoistAchievements.Penalty(12), "above 6");
        }

        [TestMethod, Description("ValueOf: per level x the level; nullify whole charges (at least 1, 2 at 6); a resistance 2 % a level; an unknown stat 0; every stat of the pool open to StatBonus")]
        public void Values()
        {
            Check.Eq(3d, TaoistAchievements.ValueOf("EvadeChance", 6), 0.0001, "evasion 0.5 a level");
            Check.Eq(12d, TaoistAchievements.ValueOf("CultivateSpeed", 6), 0.0001, "cultivation speed 2 a level");
            Check.Eq(1d, TaoistAchievements.ValueOf("Nullify", 1), 0.0001, "nullify: at least 1 charge");
            Check.Eq(1d, TaoistAchievements.ValueOf("Nullify", 3), 0.0001, "1 charge at 3");
            Check.Eq(2d, TaoistAchievements.ValueOf("Nullify", 6), 0.0001, "2 at 6");
            Check.Eq(10d, TaoistAchievements.ValueOf(TaoistAchievements.RESIST + "Burn", 5), 0.0001, "resistance 2 % a level");
            Check.Eq(0d, TaoistAchievements.ValueOf("NoSuchStat", 3), 0.0001, "unknown");
            Check.True(TaoistAchievements.PerGrade("MinDamage") && !TaoistAchievements.PerGrade("EvadeChance"), "flat stats x realm", null);
            foreach (var s in TaoistAchievements.STAT_STEPS)
                Check.True(StatBonus.IsStat(s.stat), $"{s.stat} open to the sources", null);
            Check.True(StatBonus.STATS.All(s => TaoistAchievements.STAT_STEPS.Any(x => x.stat == s)), "every special stat of Taoist can be given", string.Join(",", StatBonus.STATS.Where(s => TaoistAchievements.STAT_STEPS.All(x => x.stat != s))));
        }

        [TestMethod, Description("StatOf: the same stat for the same id, a stat of the pool; with Dao of Creation the resistances join the pool")]
        public void Stat_Of_An_Achievement()
        {
            Check.Eq(TaoistAchievements.StatOf("game.101", false), TaoistAchievements.StatOf("game.101", false), "stable");
            var noDoc = Enumerable.Range(1, 300).Select(i => TaoistAchievements.StatOf("game." + i, false)).ToList();
            Check.True(noDoc.All(s => TaoistAchievements.STAT_STEPS.Any(x => x.stat == s)), "without Dao of Creation: stats only", null);
            Check.True(noDoc.Distinct().Count() > 10, $"spread over the pool ({noDoc.Distinct().Count()})", null);
            var doc = Enumerable.Range(1, 300).Select(i => TaoistAchievements.StatOf("game." + i, true)).ToList();
            Check.True(doc.Any(s => s.StartsWith(TaoistAchievements.RESIST)), "with Dao of Creation: resistances too", null);
        }

        [TestMethod, Description("StatOf: adding / removing Dao of Creation in a save changes only the achievements of a resistance")]
        public void StatOf_StableWithoutDoc()
        {
            var ids = Enumerable.Range(1, 500).Select(i => "game." + i).ToList();
            var changed = ids.Count(id => !TaoistAchievements.StatOf(id, true).StartsWith(TaoistAchievements.RESIST) && TaoistAchievements.StatOf(id, true) != TaoistAchievements.StatOf(id, false));
            Check.Eq(0, changed, "a stat of Taoist stays the same with or without Dao of Creation");
            var resist = ids.Count(id => TaoistAchievements.StatOf(id, true).StartsWith(TaoistAchievements.RESIST));
            Check.True(resist > 0 && resist < ids.Count / 2, $"some are resistances with Dao of Creation ({resist} / {ids.Count})", null);
        }

        [TestMethod, Description("Tiers: levels 3/5/6 at harder difficulties and higher scores; met only when achieved in this save, at the difficulty and the score")]
        public void Tiers()
        {
            var t = TaoistAchievements.TIERS;
            Check.True(t.Select(x => x.level).SequenceEqual(new[] { 3, 5, 6 }), "levels", null);
            Check.True(t.Zip(t.Skip(1), (a, b) => b.gameLvl > a.gameLvl && b.score > a.score).All(x => x), "each tier harder", null);
            var top = t[2];
            Check.True(TaoistAchievements.TierMet(true, false, top.gameLvl, top.score, top), "met", null);
            Check.True(!TaoistAchievements.TierMet(false, false, 5, 999999, top), "not achieved", null);
            Check.True(!TaoistAchievements.TierMet(true, true, 5, 999999, top), "achieved before the save", null);
            Check.True(!TaoistAchievements.TierMet(true, false, top.gameLvl - 1, 999999, top), "too easy", null);
            Check.True(!TaoistAchievements.TierMet(true, false, 5, top.score - 1, top), "score too low", null);
        }

        [TestMethod, Description("Texts of the achievements (Taoist and ModLib) in the main localText and the 8 languages")]
        public void Texts()
        {
            var conf = Path.Combine(TestSetup.RepoRoot, "3161035078", "ModProject", "ModConf");
            var lib = Path.Combine(TestSetup.RepoRoot, "GuiGuBaHuang-ModLib", "3385996759", "ModProject", "ModConf");
            var keys = new[] { "ach_title", "ach_button", "ach_cost", "ach_tier_name", "ach_tier_cond", "ach_resist", "ach_stat_grade", "statsrc_achieve", "log_achievements" };
            var libKeys = Enumerable.Range(82, 12).Select(i => $"libtxt9999900{i}").ToArray();
            foreach (var lang in new[] { "", "de", "es", "fr", "ja", "la", "ru", "th", "vi" })
            {
                var a = string.Join("\n", Directory.GetFiles(Path.Combine(conf, lang), "*localText*.json").Select(File.ReadAllText));
                foreach (var k in keys) Check.True(a.Contains($"\"key\": \"{k}\""), $"{k} in {(lang == "" ? "main" : lang)}", null);
                var b = string.Join("\n", Directory.GetFiles(Path.Combine(lib, lang), "*localText*.json").Select(File.ReadAllText));
                foreach (var k in libKeys) Check.True(b.Contains($"\"key\": \"{k}\""), $"ModLib {k} in {(lang == "" ? "main" : lang)}", null);
            }
        }
    }
}
