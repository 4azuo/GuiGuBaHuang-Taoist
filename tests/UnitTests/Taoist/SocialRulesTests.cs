using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using System.Linq;
using M = MOD_nE7UL2.Helper.SocialRules.Meeting;

namespace UnitTests.Taoist
{
    [TestClass]
    public class SocialRulesTests
    {
        [TestMethod, Description("Meetings in a town: the chance of a bad one by the sides, natures and intimacy")]
        public void BadChance()
        {
            Assert.AreEqual(0.25, SocialRules.BadChance(0, 0, false, false, 0), 1e-9);
            Assert.AreEqual(0.55, SocialRules.BadChance(1, -1, false, false, 0), 1e-9, "opposite sides");
            Assert.AreEqual(0.15, SocialRules.BadChance(1, 1, false, false, 0), 1e-9, "same side");
            Assert.AreEqual(0.55, SocialRules.BadChance(0, 0, true, true, 0), 1e-9, "two bad natures");
            Assert.AreEqual(0.05, SocialRules.BadChance(1, 1, false, false, 300), 1e-9, "friends of the same side: at least 5 %");
            Assert.AreEqual(0.90, SocialRules.BadChance(1, -1, true, true, -300), 1e-9, "at most 90 %");
        }

        [TestMethod, Description("Meetings: what they are, and their intimacy")]
        public void Pick()
        {
            Assert.AreEqual(M.Brawl, SocialRules.Pick(0.1, 0.1, 0.3, false));
            Assert.AreEqual(M.Quarrel, SocialRules.Pick(0.1, 0.25, 0.3, false));
            Assert.AreEqual(M.Brawl, SocialRules.Pick(0.1, 0.25, 0.3, true), "a bad nature: brawls more");
            Assert.AreEqual(M.Chat, SocialRules.Pick(0.5, 0.1, 0.3, false));
            Assert.AreEqual(M.Drink, SocialRules.Pick(0.5, 0.6, 0.3, false));
            Assert.AreEqual(M.Dao, SocialRules.Pick(0.5, 0.9, 0.3, false));
            Assert.IsTrue(SocialRules.IntimOf(M.Chat) > 0 && SocialRules.IntimOf(M.Drink) > 0 && SocialRules.IntimOf(M.Dao) > 0);
            Assert.IsTrue(SocialRules.IntimOf(M.Quarrel) < 0 && SocialRules.IntimOf(M.Brawl) < SocialRules.IntimOf(M.Quarrel));
        }

        [TestMethod, Description("Areas: the spots by area, the town conflicts only in areas 2-8")]
        public void Areas()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 0, 2, 0, 2, 0, 2, 0, 0, 0 }, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }.Select(PoliticsRules.SpotsOfArea).ToArray());
            Assert.IsFalse(PoliticsRules.TownConflicts(1));
            Assert.IsTrue(PoliticsRules.TownConflicts(2) && PoliticsRules.TownConflicts(8));
            Assert.IsFalse(PoliticsRules.TownConflicts(9) || PoliticsRules.TownConflicts(10));
        }

        [TestMethod, Description("Start levels of the towns by area: 1 in area 1, 6 in 9+, else one 5-6, two 3-4, the rest 1-2")]
        public void StartLevels()
        {
            var rnd = new System.Random(7);
            CollectionAssert.AreEqual(new[] { 1 }, PoliticsRules.StartLevels(1, new[] { false }, rnd.NextDouble));
            CollectionAssert.AreEqual(new[] { 6 }, PoliticsRules.StartLevels(9, new[] { true }, rnd.NextDouble));
            for (var run = 0; run < 200; run++)
            {
                var cities = new[] { false, true, false, false, false, false, false };
                var l = PoliticsRules.StartLevels(3, cities, rnd.NextDouble);
                Assert.AreEqual(1, l.Count(x => x >= 5), "one town 5-6");
                Assert.AreEqual(2, l.Count(x => x == 3 || x == 4), "two towns 3-4");
                Assert.AreEqual(4, l.Count(x => x <= 2), "the rest 1-2");
                Assert.IsTrue(l[1] >= 5, "the city takes the top place");
            }
            var two = PoliticsRules.StartLevels(4, new[] { false, false }, rnd.NextDouble);
            Assert.IsTrue(two.Count(x => x >= 5) == 1 && two.Count(x => x == 3 || x == 4) == 1, "two towns: 5-6 and 3-4");
        }

        [TestMethod, Description("The depth of the politics: the frame-up, the bandits, the outcasts, the just causes, the sect pills")]
        public void Schemes()
        {
            // a wicked master frames or poisons by the roll; a proud strong one duels; the others an ambush
            Assert.AreEqual(PoliticsRules.PlotKind.Frame, PoliticsRules.PlotOf(false, true, 1, 1, 0.2));
            Assert.AreEqual(PoliticsRules.PlotKind.Poison, PoliticsRules.PlotOf(false, true, 1, 1, 0.7));
            Assert.AreEqual(PoliticsRules.PlotKind.Duel, PoliticsRules.PlotOf(true, true, 2, 1, 0.2));
            Assert.AreEqual(PoliticsRules.PlotKind.Ambush, PoliticsRules.PlotOf(false, false, 1, 1, 0.2));
            // the trial: the evidence and the intimacies; more than half guilty
            Assert.AreEqual(0.6, PoliticsRules.GuiltyChance(60, 0, 0), 1e-9);
            Assert.AreEqual(0.4, PoliticsRules.GuiltyChance(60, 0, 200), 1e-9, "a friend of the player");
            Assert.AreEqual(0.95, PoliticsRules.GuiltyChance(100, 500, 0), 1e-9, "at most 95 %");
            Assert.IsTrue(PoliticsRules.Guilty(3, 5) && !PoliticsRules.Guilty(2, 4), "more than half");
            // bandits: 35 % up to area 4, +5 % an area, 20 % under joint caravans
            Assert.AreEqual(0.35, PoliticsRules.BanditChance(3, false), 1e-9);
            Assert.AreEqual(0.45, PoliticsRules.BanditChance(6, false), 1e-9);
            Assert.AreEqual(0.2, PoliticsRules.BanditChance(6, true), 1e-9);
            Assert.AreEqual(3, PoliticsRules.Bandits(6));
            // outcasts: never a righteous one; more with the player's karma
            Assert.AreEqual(0, PoliticsRules.EvilJoinChance(1, 500, -3));
            Assert.AreEqual(0.15, PoliticsRules.EvilJoinChance(-1, 0, 0), 1e-9);
            Assert.AreEqual(0.45, PoliticsRules.EvilJoinChance(-1, 0, -3), 1e-9);
            Assert.AreEqual(0.8, PoliticsRules.EvilJoinChance(-1, 1000, -3), 1e-9, "at most 80 %");
            // just causes: the first that holds
            Assert.AreEqual(PoliticsRules.Cause.None, PoliticsRules.CauseOf(0, false, false, false, false, false));
            Assert.AreEqual(PoliticsRules.Cause.Hatred, PoliticsRules.CauseOf(-200, false, false, false, false, false));
            Assert.AreEqual(PoliticsRules.Cause.Spot, PoliticsRules.CauseOf(0, true, false, false, false, false));
            Assert.AreEqual(PoliticsRules.Cause.Rebel, PoliticsRules.CauseOf(-300, true, true, true, true, true));
            Assert.AreEqual(PoliticsRules.Cause.None, PoliticsRules.CauseOf(0, false, false, false, true, false), "a usurper's town: a cause for the righteous only");
            Assert.AreEqual(PoliticsRules.Cause.Usurper, PoliticsRules.CauseOf(0, false, false, false, true, true));
            Assert.AreEqual(PoliticsRules.Cause.Grudge, PoliticsRules.CauseOf(0, false, false, true, false, false));
            // a vassal sect's pills
            Assert.AreEqual(5, PoliticsRules.SectPills(0.4));
            Assert.AreEqual(3, PoliticsRules.SectPills(0.2));
            Assert.AreEqual(50L * 4 * 3, PoliticsRules.SectHerbs(0.2, 4));
        }

        [TestMethod, Description("The goods of a clan house a year by its district (x level x area; market: a pearl from level 4)")]
        public void ClanGoods()
        {
            CollectionAssert.AreEqual(new long[] { 0, 36, 18, 0, 0 }, PoliticsRules.ClanGoods('C', 3, 2), "craftsmen: iron and granite");
            CollectionAssert.AreEqual(new long[] { 0, 0, 0, 24, 0 }, PoliticsRules.ClanGoods('N', 2, 3), "noble quarter: herbs");
            CollectionAssert.AreEqual(new long[] { 30, 0, 0, 0, 0 }, PoliticsRules.ClanGoods('R', 1, 2), "residential: timber");
            CollectionAssert.AreEqual(new long[] { 30, 0, 0, 0, 0 }, PoliticsRules.ClanGoods('O', 1, 2), "outskirts: timber");
            CollectionAssert.AreEqual(new long[] { 0, 0, 0, 0, 0 }, PoliticsRules.ClanGoods('M', 3, 5), "market below level 4: nothing");
            CollectionAssert.AreEqual(new long[] { 0, 0, 0, 0, 1 }, PoliticsRules.ClanGoods('M', 4, 5), "market: a pearl");
            CollectionAssert.AreEqual(new long[] { 0, 0, 0, 0, 0 }, PoliticsRules.ClanGoods('R', 0, 5), "no house");
        }
    }
}
