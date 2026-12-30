using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;
using System.Reflection;

namespace UnitTests.Taoist
{
    /// <summary>SMScoreEvent (what the S&amp;M score P does) and DamageInfo formulas (no game state).</summary>
    [TestClass]
    public class SMScoreTests
    {
        [TestMethod, Description("SMScoreEvent.Tier: <0 Leisurely, 0 Mortal, 10k Seeker, 30k Ascetic, 60k Asura, 100k Heaven Defier")]
        public void Tier_Thresholds()
        {
            Check.Eq(0, SMScoreEvent.Tier(-1), "-1 P");
            Check.Eq(1, SMScoreEvent.Tier(0), "0 P");
            Check.Eq(1, SMScoreEvent.Tier(9999), "9,999 P");
            Check.Eq(2, SMScoreEvent.Tier(10000), "10,000 P");
            Check.Eq(3, SMScoreEvent.Tier(30000), "30,000 P");
            Check.Eq(4, SMScoreEvent.Tier(60000), "60,000 P");
            Check.Eq(5, SMScoreEvent.Tier(100000), "100,000 P");
            Check.Eq(5, SMScoreEvent.Tier(int.MaxValue), "max");
            Check.Eq(SMScoreEvent.TIER_MIN.Length, SMScoreEvent.TIER_ICONS.Length, "an icon per tier");
        }

        [TestMethod, Description("SMOptions (TaoistApi 9): every property of the S&M configs listed once or hidden, every label a localText key")]
        public void Options_Complete()
        {
            var listed = SMOptions.SECTIONS.SelectMany(s => s.Options).ToList();
            var known = listed.Select(o => o.Property).Concat(SMOptions.HIDDEN).ToList();
            var props = typeof(SMGlobalConfigsEvent).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(x => x.GetSetMethod() != null).Select(x => x.Name).ToList();
            Check.None(props.Except(known).ToList(), "options of SMGlobalConfigsEvent not in SMOptions");
            Check.None(known.GroupBy(x => x).Where(x => x.Count() > 1).Select(x => x.Key).ToList(), "options listed twice");
            var keys = JArray.Parse(File.ReadAllText(TestSetup.Repo("3161035078", "ModProject", "ModConf", "ui_smcfgs_localText.json"))).Select(x => (string)x["key"]).ToList();
            var used = SMOptions.SECTIONS.Select(s => s.Title).Concat(listed.Select(o => o.Label)).Concat(listed.SelectMany(o => o.Items ?? new string[0]));
            Check.None(used.Except(keys).ToList(), "texts of SMOptions not in ui_smcfgs_localText.json");
        }

        private class Configs { public float AddAtkRate { get; set; } public bool Onelife { get; set; } public int ChildSurname { get; set; } }

        [TestMethod, Description("SMOptions.ValueOf: a rate in points of %, a toggle 0 / 1, a choice its index")]
        public void Options_Values()
        {
            var c = new Configs { AddAtkRate = 0.35f, Onelife = true, ChildSurname = 2 };
            double V(string p) => SMOptions.ValueOf(SMOptions.SECTIONS.SelectMany(s => s.Options).Single(o => o.Property == p), c);
            Check.Eq(35d, V("AddAtkRate"), 0.001, "+35 %");
            Check.Eq(1d, V("Onelife"), 0.001, "on");
            Check.Eq(2d, V("ChildSurname"), 0.001, "the third item");
        }

        [TestMethod, Description("S&M score of GrowUpSpeed: 4,000 x (3 / v - 1) rounded to 100 (0 at the default 3); NPCAmount: above 2,000")]
        public void GrowUpSpeed_And_NpcAmount_Score()
        {
            Check.Eq(8000, SMGlobalConfigsEvent.GrowUpSpeedScore(1), "1 month");
            Check.Eq(2000, SMGlobalConfigsEvent.GrowUpSpeedScore(2), "2 months");
            Check.Eq(0, SMGlobalConfigsEvent.GrowUpSpeedScore(3), "3 months (default)");
            Check.Eq(-1000, SMGlobalConfigsEvent.GrowUpSpeedScore(4), "4 months");
            Check.Eq(-2000, SMGlobalConfigsEvent.GrowUpSpeedScore(6), "6 months");
            Check.Eq(-3000, SMGlobalConfigsEvent.GrowUpSpeedScore(12), "12 months");
            Check.Eq(-3500, SMGlobalConfigsEvent.GrowUpSpeedScore(24), "24 months");
            Check.Eq(8000, SMGlobalConfigsEvent.GrowUpSpeedScore(0), "0 read as 1");
            Check.Eq(0, SMGlobalConfigsEvent.NpcAmountScore(2000), "2,000 NPCs (default)");
            Check.Eq(-1000, SMGlobalConfigsEvent.NpcAmountScore(1000), "1,000 NPCs");
            Check.Eq(8000, SMGlobalConfigsEvent.NpcAmountScore(10000), "10,000 NPCs");
        }

        [TestMethod, Description("Idea 1 - SMScoreEvent.RewardPercent / RewardMultiplier: P / 2,000 %, clamped to -20 .. +50 %")]
        public void Reward_Clamped()
        {
            Check.Eq(0f, SMScoreEvent.RewardPercent(0), "0 P");
            Check.Eq(5f, SMScoreEvent.RewardPercent(10000), "10,000 P: +5 %");
            Check.Eq(50f, SMScoreEvent.RewardPercent(100000), "100,000 P: +50 %");
            Check.Eq(50f, SMScoreEvent.RewardPercent(1000000), "1,000,000 P: still +50 %");
            Check.Eq(-20f, SMScoreEvent.RewardPercent(-1000000), "-1,000,000 P: -20 %");
            Check.Eq(1.2d, SMScoreEvent.RewardMultiplier(40000), "40,000 P: x1.2");
        }

        [TestMethod, Description("Idea 1 - SMScoreEvent.Scale: count x multiplier, the fraction rounded up when the roll is under it, never below 0")]
        public void Scale_Rounds_ByRoll()
        {
            Check.Eq(120, SMScoreEvent.Scale(100, 1.2d, 0.5d), "100 x 1.2");
            Check.Eq(2, SMScoreEvent.Scale(2, 1.2d, 0.5d), "2.4, roll 0.5: 2");
            Check.Eq(3, SMScoreEvent.Scale(2, 1.2d, 0.3d), "2.4, roll 0.3: 3");
            Check.Eq(0, SMScoreEvent.Scale(0, 1.5d, 0d), "nothing stays nothing");
            Check.Eq(80, SMScoreEvent.Scale(100, 0.8d, 0.5d), "100 x 0.8");
        }

        [TestMethod, Description("Idea 4 - start bonus: P / 10,000 ability points (max 10), P / 5 spirit stones (max 20,000), none at 0 P or less")]
        public void StartBonus()
        {
            Check.Eq(0, SMScoreEvent.StartAbilityPoints(-5000), "negative P");
            Check.Eq(0, SMScoreEvent.StartStones(0), "0 P");
            Check.Eq(5, SMScoreEvent.StartAbilityPoints(50000), "50,000 P: 5 points");
            Check.Eq(10000, SMScoreEvent.StartStones(50000), "50,000 P: 10,000 stones");
            Check.Eq(SMScoreEvent.MAX_START_ABILITY_POINTS, SMScoreEvent.StartAbilityPoints(500000), "points capped");
            Check.Eq(SMScoreEvent.MAX_START_STONES, SMScoreEvent.StartStones(500000), "stones capped");
        }

        [TestMethod, Description("Idea 5 - SMScoreEvent.InheritShare: 100 % from 0 P, linear down to 50 % at -20,000 P, 50 % below")]
        public void InheritShare_Falls()
        {
            Check.Eq(1f, SMScoreEvent.InheritShare(50000), "positive P");
            Check.Eq(1f, SMScoreEvent.InheritShare(0), "0 P");
            Check.Eq(0.75f, SMScoreEvent.InheritShare(-10000), "-10,000 P");
            Check.Eq(0.5f, SMScoreEvent.InheritShare(-20000), "-20,000 P");
            Check.Eq(0.5f, SMScoreEvent.InheritShare(-90000), "-90,000 P");
        }

        [TestMethod, Description("Idea 3 - SMScoreEvent.HeavenUnlocked: the rare encounter from the tier Ascetic (30,000 P)")]
        public void Heaven_Unlock()
        {
            Check.False(SMScoreEvent.HeavenUnlocked(29999), "29,999 P");
            Check.True(SMScoreEvent.HeavenUnlocked(30000), "30,000 P");
            Check.True(SMScoreEvent.HeavenUnlocked(200000), "200,000 P");
        }

        [TestMethod, Description("DamageInfo.HitsToKill / Final: hits to bring the HP to 0, final value of an example hit")]
        public void DamageInfo_Hits()
        {
            Check.Eq(0, DamageInfo.HitsToKill(0, 100), "no damage: never");
            Check.Eq(4, DamageInfo.HitsToKill(30, 100), "30 of 100 HP: 4 hits");
            Check.Eq(1, DamageInfo.HitsToKill(500, 100), "one hit");
            Check.Eq(0, DamageInfo.Final(new System.Collections.Generic.List<System.Tuple<string, int>>()), "no step");
            Check.Eq(80, DamageInfo.Final(new System.Collections.Generic.List<System.Tuple<string, int>> { System.Tuple.Create("base", 100), System.Tuple.Create("min", 80) }), "last step");
            Check.Eq(DamageInfo.BASIS.Length, DamageInfo.BASIS_ICONS.Length, "an icon per basis");
        }

        [TestMethod, Description("TaoistLogEvent.Icon: an icon per feature of the entry key, a default for the others")]
        public void TaoistLog_Icons()
        {
            Check.Eq("zm_lingshi", TaoistLogEvent.Icon("log_loan_borrow"), "loan");
            Check.Eq("zm_renshu", TaoistLogEvent.Icon("log_family_birth"), "family");
            Check.Eq("daoli", TaoistLogEvent.Icon("log_score_start"), "S&M score");
            Check.Eq("xingyun", TaoistLogEvent.Icon("something_else"), "default");
            Check.Eq("xingyun", TaoistLogEvent.Icon(null), "no key");
        }
    }
}
