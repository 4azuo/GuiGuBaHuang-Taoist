using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Story;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UnitTests.Taoist
{
    /// <summary>
    /// The storylines rewritten to their scripts (6.6.0, docs/Taoist/Storylines/): when the Thunder Remnant (K) may
    /// speak, the regrets of the Heart Demon's lake (L), and the texts of the scripted steps in every language. The
    /// steps themselves in the game: the TS-xx scenarios.
    /// </summary>
    [TestClass]
    public class StoryScriptTests
    {
        [TestMethod, Description("K opens only within RECENT_MONTHS of a breakthrough or a trial of lightning (0: never happened)")]
        public void K_Recent()
        {
            Assert.IsFalse(LineK_ThunderRemnant.Recent(100, 0, 0), "never broke through nor tried");
            Assert.IsTrue(LineK_ThunderRemnant.Recent(100, 100, 0), "a breakthrough this month");
            Assert.IsTrue(LineK_ThunderRemnant.Recent(102, 100, 0), "2 months after a breakthrough");
            Assert.IsFalse(LineK_ThunderRemnant.Recent(103, 100, 0), "3 months after: too late");
            Assert.IsTrue(LineK_ThunderRemnant.Recent(103, 100, 102), "a trial of lightning 1 month ago");
            Assert.IsFalse(LineK_ThunderRemnant.Recent(110, 100, 105), "both too old");
        }

        private static string[] Keys(int[] picked) => picked.Select(i => LineL_HeartDemon.REGRETS[i].key).ToArray();

        [TestMethod, Description("L1: no ending reached -> the 3 generic regrets")]
        public void L_Regrets_Generic()
        {
            CollectionAssert.AreEqual(new[] { "L1_1", "L1_2", "L1_3" }, Keys(LineL_HeartDemon.PickRegrets(_ => false)));
        }

        [TestMethod, Description("L1: the endings reached come first, one regret a text (A_Traitor and A_Fallen share one), generic ones fill the rest")]
        public void L_Regrets_FromEndings()
        {
            var reached = new HashSet<string> { "A_Traitor", "A_Fallen", "H_Ashes" };
            CollectionAssert.AreEqual(new[] { "L1_A", "L1_H", "L1_1" }, Keys(LineL_HeartDemon.PickRegrets(reached.Contains)));
        }

        [TestMethod, Description("L1: more than 3 regrets reached -> only the first 3 (in the order of REGRETS)")]
        public void L_Regrets_AtMostThree()
        {
            var reached = new HashSet<string> { "A_Traitor", "G_Rival", "H_Ashes", "I_Heir", "J_Demon" };
            CollectionAssert.AreEqual(new[] { "L1_A", "L1_G", "L1_H" }, Keys(LineL_HeartDemon.PickRegrets(reached.Contains)));
        }

        /// <summary>The keys of the scripted steps of H-L (story_ texts), checked in the main file and the 8 locales.</summary>
        private static readonly string[] SCRIPTED =
        {
            "H0_1", "H0_2", "H1_3", "H3_1", "H3_2", "H3_3", "H3_3_stay", "H4_1", "H4_2", "H4_3", "H5_host", "H5_1",
            "I0_1", "I0_2", "I0_1_o3", "I1_1_o3", "I1_3", "I1_3_o1", "I1_3_o2", "I3_after", "I3_robbed", "I4_gu", "I4_2", "I_gu_returns",
            "J1_1_o1", "J1_2_o3", "J1_3_o3", "J2_3", "J5_2", "J1_ran",
            "K0_1", "K0_2", "K0_3", "K1_3", "K2_3", "K3_1", "K3_2", "K3_3", "K4_last",
            "L0_1", "L0_2", "L0_3", "L0_dream_A", "L0_dream_B", "L0_dream_G", "L0_dream_H", "L0_faces", "L1_0",
            "L1_A", "L1_G", "L1_H", "L1_J", "L1_B", "L1_D", "L1_F", "L1_o3", "L2_3", "L2_nameless", "L_scar_returns",
            "F3_1_ledger", "G0_2_default", "G2_scarred", "G_rival_duel", "G_rival_duel_o1",
        };

        private static string ConfDir()
        {
            var dir = new DirectoryInfo(System.AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "3161035078"))) dir = dir.Parent;
            Assert.IsNotNull(dir, "repository root");
            return Path.Combine(dir.FullName, "3161035078", "ModProject", "ModConf");
        }

        private static Dictionary<string, JObject> Load(string path) =>
            JArray.Parse(File.ReadAllText(path)).OfType<JObject>().ToDictionary(x => (string)x["key"], x => x);

        [TestMethod, Description("Every scripted text of H-L exists in en/ch/tc/kr and in the 8 locales, with the same {0} arguments")]
        public void Scripted_Texts_All_Languages()
        {
            var conf = ConfDir();
            var main = Load(Path.Combine(conf, "story_localText.json"));
            foreach (var k in SCRIPTED.Select(x => "story_" + x))
            {
                Assert.IsTrue(main.ContainsKey(k), $"{k} in story_localText.json");
                var args = main[k]["en"].ToString().Contains("{0") ;
                foreach (var f in new[] { "ch", "tc", "kr" })
                    Assert.AreEqual(args, main[k][f].ToString().Contains("{0"), $"{k} {f}: the same arguments as en");
            }
            foreach (var l in new[] { "de", "es", "fr", "ja", "la", "ru", "th", "vi" })
            {
                var loc = Load(Path.Combine(conf, l, "story_localText.json"));
                foreach (var k in SCRIPTED.Select(x => "story_" + x))
                {
                    Assert.IsTrue(loc.ContainsKey(k), $"{k} in {l}/story_localText.json");
                    Assert.AreEqual(main[k]["en"].ToString().Contains("{0"), loc[k]["en|ch|tc|kr"].ToString().Contains("{0"), $"{k} {l}: the same arguments as en");
                }
            }
        }
    }
}
