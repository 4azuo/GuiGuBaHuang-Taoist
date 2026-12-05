using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System.IO;
using System.Linq;

namespace UnitTests.Taoist
{
    /// <summary>
    /// 6.6.0: the special stats of the paths (TaoistSources), the traits of the monsters and the ward pills
    /// (SpecialMonsterEvent, WardPills), the special stats as battle power (UnitPowerCalHelper), their configs and texts.
    /// The game parts (levels of a unit, battles, Dao of Creation) are in the autotests TG-110, TB-23.
    /// </summary>
    [TestClass]
    public class SpecialStatsTests
    {
        private static double Of(TaoistSources.Gain[] gains, string stat, int level) => gains.Where(x => x.Stat == stat).Sum(x => x.Value(null, level));

        [TestMethod, Description("TaoistSources: the stats of the constitutions a tier (values at tier 10, whole nullify charges, a share of the base 0 without a unit)")]
        public void Constitutions()
        {
            var t = TaoistSources.CONST_STATS;
            Check.Eq(3d, Of(t[ConstitutionEvent.Kind.SwordBone], "SCritChance", 10), 0.0001, "Sword Bone: super crit +3 at tier 10");
            Check.Eq(0.3, Of(t[ConstitutionEvent.Kind.SwordBone], "SCritDamage", 10), 0.0001, "Sword Bone: super crit damage +0.3x");
            Check.Eq(10d, Of(t[ConstitutionEvent.Kind.Vajra], "BlockChanceMax", 10), 0.0001, "Vajra: block cap +10");
            Check.Eq(0d, Of(t[ConstitutionEvent.Kind.Vajra], "Nullify", 3), 0.0001, "Vajra: no nullify before tier 4");
            Check.Eq(1d, Of(t[ConstitutionEvent.Kind.Vajra], "Nullify", 4), 0.0001, "Vajra: 1 charge at tier 4");
            Check.Eq(2d, Of(t[ConstitutionEvent.Kind.Vajra], "Nullify", 10), 0.0001, "Vajra: 2 charges at tier 10");
            Check.Eq(0d, Of(t[ConstitutionEvent.Kind.Vajra], "BlockDmg", 10), 0.0001, "a share of the base: 0 without a unit");
            Check.Eq(2d, Of(t[ConstitutionEvent.Kind.DragonBlood], "StealHp", 10), 0.0001, "Dragon Blood: HP steal +2");
            Check.Eq(2d, Of(t[ConstitutionEvent.Kind.Thunder], "SCritChance", 10), 0.0001, "Thunder: super crit +2");
            Check.Eq(15d, Of(t[ConstitutionEvent.Kind.Pill], "ItemCD", 10), 0.0001, "Pill Body: item cooldowns -15 %");
            // without Dao of Creation (the unit tests): Venom Body gives nullify instead of its resistance to poison
            Check.Eq(2d, Of(t[ConstitutionEvent.Kind.Venom], "Nullify", 10), 0.0001, "Venom: 2 charges at tier 10 (no Dao of Creation)");
            Check.Eq(0d, Of(t[ConstitutionEvent.Kind.SwordBone], "SCritChance", 0), 0.0001, "not awakened: nothing");
            Check.True(TaoistSources.CONST_STATS.Values.SelectMany(x => x).All(g => StatBonus.IsStat(g.Stat)), "every stat open to the sources", null);
        }

        [TestMethod, Description("TaoistSources: body refining a realm, Dao heart / spirit sense a level, merit, artisan a rank")]
        public void OtherPaths()
        {
            Check.Eq(5d, Of(TaoistSources.BODY_STATS, "BlockChanceMax", 5), 0.0001, "body realm 5: block cap +5");
            Check.Eq(2d, Of(TaoistSources.BODY_STATS, "Nullify", 5), 0.0001, "body realm 5: 2 charges");
            Check.Eq(0d, Of(TaoistSources.BODY_STATS, "Nullify", 1), 0.0001, "body realm 1: none");
            Check.Eq(5d, Of(TaoistSources.HEART_STATS, "SkillCD", 5), 0.0001, "Dao heart 5: skill cooldowns -5 %");
            Check.Eq(2d, Of(TaoistSources.SENSE_STATS, "EvadeChance", 5), 0.0001, "spirit sense 5: evasion +2");
            Check.Eq(5d, Of(TaoistSources.SENSE_STATS, "EvadeChanceMax", 5), 0.0001, "spirit sense 5: evasion cap +5");
            Check.Eq(5d, Of(TaoistSources.ALCHEMY_STATS, "ItemCD", 5), 0.0001, "alchemy rank 5: item cooldowns -5 %");
            Check.Eq(10d, Of(TaoistSources.TALISMAN_STATS, "SummonPower", 5), 0.0001, "talismans rank 5: summons +10 %");
            foreach (var g in new[] { TaoistSources.BODY_STATS, TaoistSources.HEART_STATS, TaoistSources.SENSE_STATS, TaoistSources.MERIT_STATS, TaoistSources.ALCHEMY_STATS, TaoistSources.TALISMAN_STATS }.SelectMany(x => x))
                Check.True(StatBonus.IsStat(g.Stat), $"{g.Stat} open to the sources", null);
        }

        [TestMethod, Description("TaoistSources: the resistances (Dao of Creation) of every path at its top stay under 100 %, the statuses are DOC's, the storyline endings are well formed")]
        public void Resistances()
        {
            var statuses = new[] { "Burn", "Poison", "Bleed", "Chill", "Freeze", "Paralyze", "Stun", "ArmorBreak", "Weaken", "Knockback", "Seal", "Root", "Blind" };
            var all = TaoistSources.CONST_RESISTS.Values.SelectMany(x => x.Select(r => (r.status, r.per * 10)))
                .Concat(TaoistSources.BODY_RESISTS.Select(r => (r.status, r.per * 5)))
                .Concat(TaoistSources.HEART_RESISTS.Select(r => (r.status, r.per * 5)))
                .Concat(TaoistSources.SENSE_RESISTS.Select(r => (r.status, r.per * 5)))
                .Concat(TaoistSources.MERIT_RESISTS.Select(r => (r.status, r.per * 6))).ToList();
            Check.True(all.All(x => statuses.Contains(x.status)), "only statuses of Dao of Creation", string.Join(",", all.Select(x => x.status).Distinct()));
            foreach (var s in all.GroupBy(x => x.status))
                Check.True(s.Sum(x => x.Item2) <= 100, $"{s.Key}: {s.Sum(x => x.Item2)} % at the top of every path", null);
            Check.Eq(60d, TaoistSources.CONST_RESISTS[ConstitutionEvent.Kind.Venom].Sum(x => x.per) * 10, 0.0001, "Venom Body: poison 60 % at tier 10");
            Check.True(TaoistSources.STORY_RESISTS.All(e => statuses.Contains(e.status) && e.ending.Length > 2 && e.ending[1] == '_'), "storyline resistances", null);
            Check.True(TaoistSources.STORY_STATS.All(e => StatBonus.IsStat(e.stat) && e.ending[1] == '_'), "storyline stats", null);
            Check.True(TaoistSources.INFLICTS.All(x => statuses.Contains(x.status) && x.seconds > 0), "statuses put by the hits", null);
        }

        [TestMethod, Description("SpecialMonsterEvent traits: Swift evasion 5 + 2 a grade (at most 40), Ironhide 1 + grade / 3 charges, the status of each element trait")]
        public void MonsterTraits()
        {
            Check.Eq(7, SpecialMonsterEvent.SwiftEvade(1), "Swift grade 1: 7 %");
            Check.Eq(25, SpecialMonsterEvent.SwiftEvade(10), "Swift grade 10: 25 %");
            Check.Eq(40, SpecialMonsterEvent.SwiftEvade(30), "at most 40 %");
            Check.Eq(1, SpecialMonsterEvent.IronCharges(1), "Ironhide grade 1: 1 hit");
            Check.Eq(4, SpecialMonsterEvent.IronCharges(10), "Ironhide grade 10: 4 hits");
            Check.Eq("Burn", SpecialMonsterEvent.StatusOf(SpecialMonsterEvent.Trait.Burning), "Burning");
            Check.Eq("Poison", SpecialMonsterEvent.StatusOf(SpecialMonsterEvent.Trait.Venomous), "Venomous");
            Check.Eq("Chill", SpecialMonsterEvent.StatusOf(SpecialMonsterEvent.Trait.Frost), "Frost");
            Check.Eq("Paralyze", SpecialMonsterEvent.StatusOf(SpecialMonsterEvent.Trait.Thunder), "Thunder");
            Check.Eq(null, SpecialMonsterEvent.StatusOf(SpecialMonsterEvent.Trait.Swift), "Swift puts no status");
            // without Dao of Creation (the unit tests) only the traits that need nothing of it
            Check.True(SpecialMonsterEvent.Available().All(x => SpecialMonsterEvent.StatusOf(x) == null), "no status trait without Dao of Creation", null);
        }

        [TestMethod, Description("WardPills: the pill of each status, the ids of the configs (item, market), a pill for every status a monster trait puts")]
        public void WardPills_Configs()
        {
            Check.Eq(484410401, WardPills.For("Poison").Id, "Antidote: poison");
            Check.Eq(484410402, WardPills.For("Paralyze").Id, "Calm Spirit: paralysis");
            Check.Eq(484410403, WardPills.For("Chill").Id, "Frost-Fire: chill");
            Check.Eq(null, WardPills.For("Weaken"), "no pill against weaken");
            foreach (var t in new[] { SpecialMonsterEvent.Trait.Burning, SpecialMonsterEvent.Trait.Venomous, SpecialMonsterEvent.Trait.Frost, SpecialMonsterEvent.Trait.Thunder })
                Check.True(WardPills.For(SpecialMonsterEvent.StatusOf(t)) != null, $"a pill against {t}", null);
            var conf = Path.Combine(TestSetup.RepoRoot, "3161035078", "ModProject", "ModConf");
            var items = File.ReadAllText(Path.Combine(conf, "wardpill_itemProps.json"));
            var market = File.ReadAllText(Path.Combine(conf, "wardpill_townMarketItem.json"));
            foreach (var p in WardPills.PILLS)
            {
                Check.True(items.Contains($"\"{p.Id}\""), $"item {p.Id} in wardpill_itemProps.json", null);
                Check.True(market.Contains($"\"{p.Id}\""), $"item {p.Id} sold in the towns", null);
                Check.True(p.Percent > 0 && p.Percent <= 100, $"{p.Id}: {p.Percent} %", null);
            }
        }

        [TestMethod, Description("UnitPowerCalHelper.SpecialShare: the special stats as a share of the stats part (evade x 0.5, block cap x 0.3, a nullify charge 2 %, super crit x its multiplier, HP steal), 0..100 %")]
        public void SpecialPower()
        {
            Check.Eq(0d, UnitPowerCalHelper.SpecialShare(0, 0, 0, 0, 0, 0), 0.0001, "nothing");
            Check.Eq(0.05, UnitPowerCalHelper.SpecialShare(10, 0, 0, 0, 0, 0), 0.0001, "evade 10 %: +5 %");
            Check.Eq(0.06, UnitPowerCalHelper.SpecialShare(0, 0, 3, 0, 0, 0), 0.0001, "3 nullify charges: +6 %");
            Check.Eq(0.2, UnitPowerCalHelper.SpecialShare(0, 0, 0, 10, 0, 0), 0.0001, "super crit 10 % at x2: +20 %");
            Check.Eq(1d, UnitPowerCalHelper.SpecialShare(400, 400, 100, 100, 5, 100), 0.0001, "at most 100 %");
            Check.Eq(0d, UnitPowerCalHelper.SpecialShare(-50, 0, 0, 0, 0, 0), 0.0001, "a malus never below 0");
        }

        [TestMethod, Description("CultivateSpeed: exp x (1 + bonus), a growth threshold step / (1 + bonus), nothing without a bonus or for a loss; a stat of the sources (percent, cap 100)")]
        public void CultivateSpeed_Formulas()
        {
            Check.Eq(150, CultivateSpeed.Boost(100, 0.5), "exp +50 %");
            Check.Eq(100, CultivateSpeed.Boost(100, 0), "no bonus");
            Check.Eq(-30, CultivateSpeed.Boost(-30, 0.5), "a loss is not raised");
            Check.Eq(int.MaxValue, CultivateSpeed.Boost(int.MaxValue, 1), "no overflow");
            Check.Eq(50d, CultivateSpeed.Step(100, 1), 0.0001, "the next threshold twice as near at +100 %");
            Check.Eq(100d, CultivateSpeed.Step(100, -0.5), 0.0001, "a malus never moves it farther");
            Check.True(StatBonus.IsStat(CultivateSpeed.STAT), "open to the sources", null);
            Check.Eq("percent", StatBonus.UNITS[CultivateSpeed.STAT], "percent");
            Check.Eq(100d, StatBonus.CAPS[CultivateSpeed.STAT], 0.0001, "cap 100 %");
            var conf = Path.Combine(TestSetup.RepoRoot, "3161035078", "ModProject", "ModConf");
            foreach (var dir in new[] { conf }.Concat(new[] { "de", "es", "fr", "ja", "la", "ru", "th", "vi" }.Select(l => Path.Combine(conf, l))))
                Check.True(string.Join("\n", Directory.GetFiles(dir, "*localText*.json").Select(File.ReadAllText)).Contains("\"key\": \"adjType500010041\""), $"its name in {Path.GetFileName(dir)}", null);
        }

        [TestMethod, Description("Texts of 6.6.0: every key the code shows exists in the main localText (and its 8 languages)")]
        public void Texts()
        {
            var conf = Path.Combine(TestSetup.RepoRoot, "3161035078", "ModProject", "ModConf");
            var keys = new[] { "wardpill_n1", "wardpill_n2", "wardpill_n3", "wardpill_desc1", "wardpill_desc2", "wardpill_desc3", "log_ward_pill",
                "statsrc_title", "statsrc_battle", "statsrc_res_part", "statsrc_top", "statsrc_resist", "statsrc_inflict" }
                .Concat(TaoistSources.NAMES.Values)
                .Concat(System.Enum.GetNames(typeof(SpecialMonsterEvent.Trait)).Where(x => x != "None").Select(x => "monst_trait_" + x))
                .Concat(TaoistSources.RESIST_STATUSES.Select(x => "status_" + x)).ToList();
            var main = string.Join("\n", Directory.GetFiles(conf, "*localText*.json").Select(File.ReadAllText));
            foreach (var k in keys) Check.True(main.Contains($"\"key\": \"{k}\""), $"{k} in the main localText", null);
            foreach (var lang in new[] { "de", "es", "fr", "ja", "la", "ru", "th", "vi" })
            {
                var l = string.Join("\n", Directory.GetFiles(Path.Combine(conf, lang), "*localText*.json").Select(File.ReadAllText));
                foreach (var k in keys) Check.True(l.Contains($"\"key\": \"{k}\""), $"{k} in {lang}", null);
            }
            Check.True(main.Contains("\"key\": \"smcfgs252\""), "S&M No Monster Traits", null);
        }

        [TestMethod, Description("No string written into a field of a game object without the GC write barrier (ModLib Il2CppWriteHelper): the known fields of saved data and configs (skill slots, values of configs) are never set with '=' in the code of the mods")]
        public void NoUnbarrieredWrites()
        {
            var risky = new System.Text.RegularExpressions.Regex(@"\.(skillLeft|skillRight|step|ultimate|value[0-9]*|bornLuck|name|nickname)\s*=\s*[^=>]");
            // Unity properties (GameObject.name, Slider.value) call a setter; int fields of configs need no barrier
            var safeLhs = new System.Text.RegularExpressions.Regex(@"(go|gameObject|Go|obj|tw|txt|text|t|img|ui|btn|b|button|label|rt|holder|clone)\.name\s*=|\.Value\s*=|obj\.value = def\.FixValue|npcInitParameters\.GetItem\(1\)\.value = amount|item\.value = ModConst\.MAX_ATTRIBUTE");
            var roots = new[] { Path.Combine(TestSetup.RepoRoot, "3161035078", "ModProject", "ModCode", "ModMain"), Path.Combine(TestSetup.RepoRoot, "GuiGuBaHuang-ModLib", "ModLib") };
            var hits = roots.Where(Directory.Exists).SelectMany(r => Directory.GetFiles(r, "*.cs", SearchOption.AllDirectories))
                .Where(f => !f.Contains(Path.DirectorySeparatorChar + "AutoTest" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
                .SelectMany(f => File.ReadAllLines(f).Select((l, i) => (f, i, l)))
                .Where(x => !x.l.TrimStart().StartsWith("//") && !x.l.TrimStart().StartsWith("///") && risky.IsMatch(x.l) && !safeLhs.IsMatch(x.l) && !x.l.Contains("Il2CppWriteHelper"))
                .Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1}: {x.l.Trim()}").ToList();
            Check.True(hits.Count == 0, "no plain write of a string field of a game object", string.Join("\n", hits));
        }

        [TestMethod, Description("The destinies of the constitutions list their special stats: a tier of a constitution that gives some has them after its basic stats")]
        public void ConstitutionDescriptions()
        {
            var text = File.ReadAllText(Path.Combine(TestSetup.RepoRoot, "3161035078", "ModProject", "ModConf", "constluck_localText.json"));
            var doc = Newtonsoft.Json.Linq.JArray.Parse(text);
            foreach (var k in TaoistSources.CONST_STATS.Keys)
            {
                var id = 420300000 + ((int)k + 1) * 1000 + 10;
                var e = doc.FirstOrDefault(x => (string)x["key"] == $"constluck{id}desc");
                Check.True(e != null && ((string)e["en"]).Contains(" · "), $"{k} tier 10: its special stats in the description", (string)e?["en"]);
            }
        }
    }
}
