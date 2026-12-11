using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;

namespace UnitTests.Taoist
{
    /// <summary>HunterRules (6.6.2): the hunter fame, the trail, the scan marks, the troubles of a high fame (no game state).</summary>
    [TestClass]
    public class HunterRulesTests
    {
        [TestMethod, Description("Ranks: Novice 0, Tracker 100, Hunter 300, Famed Hunter 800, Legend 2000")]
        public void Fame_Ranks()
        {
            Check.Eq(0, HunterRules.RankOf(0), "Novice");
            Check.Eq(0, HunterRules.RankOf(99), "99: Novice");
            Check.Eq(1, HunterRules.RankOf(100), "Tracker");
            Check.Eq(2, HunterRules.RankOf(300), "Hunter");
            Check.Eq(3, HunterRules.RankOf(800), "Famed Hunter");
            Check.Eq(4, HunterRules.RankOf(5000), "Legend");
        }

        [TestMethod, Description("A kill: 10 x grade / (1 + fame / 2000); a failure: -5 x grade; fading -10 % a year from rank 2 after 2 idle years")]
        public void Fame_Gain_Loss_Fade()
        {
            Check.Eq(30, HunterRules.KillFame(3, 0), "grade 3, no fame: 30");
            Check.Eq(15, HunterRules.KillFame(3, 2000), "a Legend gets half");
            Check.Eq(10, HunterRules.KillFame(3, 4000), "a third at 4000");
            Check.Eq(1, HunterRules.KillFame(1, 1000000), "at least 1");
            Check.Eq(15, HunterRules.FailFame(3), "a failure: 5 x grade");
            Check.Eq(900, HunterRules.Faded(1000, 24), "rank 3, 2 idle years: -10 %");
            Check.Eq(1000, HunterRules.Faded(1000, 23), "not yet idle long enough");
            Check.Eq(150, HunterRules.Faded(150, 60), "rank 1 never fades");
        }

        [TestMethod, Description("The trail: step 8 + 2 a rank; chance 40 % + 5 % a rank, at most 65 %")]
        public void Trail_ByRank()
        {
            Check.Eq(8, HunterRules.TrackStep(8, 0), "a novice: 8");
            Check.Eq(16, HunterRules.TrackStep(8, 4), "a Legend: 16");
            Check.Eq(0.40, HunterRules.TrackChance(0.4, 0), 1e-9, "a novice: 40 %");
            Check.Eq(0.60, HunterRules.TrackChance(0.4, 4), 1e-9, "a Legend: 60 %");
            Check.Eq(0.65, HunterRules.TrackChance(0.6, 4), 1e-9, "capped at 65 %");
        }

        [TestMethod, Description("Suspicion 0..40; mark 20 + 15 x sense - 10 x grades above + suspicion (5..95); hide 50 + 20 x sense gap + 15 x grades above (30..95)")]
        public void Scan_Marks()
        {
            Check.Eq(20, HunterRules.Suspicion(true, 0, false, 0), "a taker: 20");
            Check.Eq(40, HunterRules.Suspicion(true, -500, true, 3), "everything: capped at 40");
            Check.Eq(0, HunterRules.Suspicion(false, 300, false, 0), "a friend: 0");
            Check.Eq(0, HunterRules.Suspicion(true, 300, false, 0), "a friend who took the bounty: 0");
            Check.Eq(70, HunterRules.MarkChance(2, 0, 20), 1e-9, "sense 2, a taker: 70 %");
            Check.Eq(40, HunterRules.MarkChance(2, 3, 20), 1e-9, "3 grades above: 40 %");
            Check.Eq(95, HunterRules.MarkChance(5, 0, 40), 1e-9, "capped at 95 %");
            Check.Eq(5, HunterRules.MarkChance(0, 5, 0), 1e-9, "at least 5 %");
            Check.Eq(50, HunterRules.HideChance(0, 0), 1e-9, "the same sense: 50 %");
            Check.Eq(85, HunterRules.HideChance(1, 1), 1e-9, "a level and a grade above: 85 %");
            Check.Eq(95, HunterRules.HideChance(3, 2), 1e-9, "capped at 95 %");
            Check.Eq(30, HunterRules.HideChance(-3, 1), 1e-9, "a weaker sense, only the realm above: 30 %");
        }

        [TestMethod, Description("A high fame: conspicuous +5 % a rank, targets flee 10 % x (rank - 2), blood debts 5 % x (rank + 1), choosy from rank 2")]
        public void HighFame_Troubles()
        {
            Check.Eq(20, HunterRules.Conspicuous(4), 1e-9, "a Legend: +20 % to be sensed");
            Check.Eq(0, HunterRules.FleeChance(2), 1e-9, "rank 2: nobody flees");
            Check.Eq(20, HunterRules.FleeChance(4), 1e-9, "a Legend: 20 %");
            Check.Eq(5, HunterRules.VengeanceChance(0), 1e-9, "a novice: 5 %");
            Check.Eq(25, HunterRules.VengeanceChance(4), 1e-9, "a Legend: 25 %");
            Check.Eq(1000L, HunterRules.ChoosyMin(1000, 1), "rank 1: any bounty");
            Check.Eq(1500L, HunterRules.ChoosyMin(1000, 2), "rank 2: 1.5 x");
            Check.Eq(2500L, HunterRules.ChoosyMin(1000, 4), "a Legend: 2.5 x");
        }

        [TestMethod, Description("Parties by the reward, shares by fame, the hire fee, the drop price, striking first, stale information")]
        public void Party_Hire_Strike()
        {
            Check.Eq(1, HunterRules.PartySize(4999, 1000), "below 5 x: alone");
            Check.Eq(2, HunterRules.PartySize(5000, 1000), "5 x: two");
            Check.Eq(3, HunterRules.PartySize(10000, 1000), "10 x: three");
            Check.Eq(4, HunterRules.PartySize(50000, 1000), "20 x and more: four");
            var sh = HunterRules.Shares(1000, new[] { 300, 100, 100 });
            Check.Eq(1000, sh.Sum(), "the shares sum to the reward");
            Check.Eq(500, sh[0], "fame 300: 400 / 800 of it");
            Check.Eq(250, sh[1], "fame 100: 200 / 800");
            Check.Eq(250, sh[2], "fame 100: 200 / 800");
            Check.Eq("573,285,142", string.Join(",", HunterRules.Shares(1000, new[] { 300, 100, 0 })), "fame 0 weighs 100: 400 / 200 / 100 of 700, the rest to the first");
            Check.Eq("334,333,333", string.Join(",", HunterRules.Shares(1000, new[] { 0, 0, 0 })), "the rounding to the first");
            Check.Eq(250L, HunterRules.HirePrice(1000, 0), "a novice: 25 %");
            Check.Eq(1250L, HunterRules.HirePrice(1000, 4), "a Legend: 125 %");
            Check.Eq(1200L, HunterRules.DropPrice(1000), "the drop: 1.2 x");
            Check.Eq(0, HunterRules.StrikeChance(2, true, 0), 1e-9, "sense 2: never");
            Check.Eq(85, HunterRules.StrikeChance(3, true, 0), 1e-9, "sense 3, a hunter it reads: 20 + 45 + 20");
            Check.Eq(32.5, HunterRules.StrikeChance(3, false, 2), 1e-9, "a stronger hunter, 2 grades above: half of 65");
            Check.Eq(true, HunterRules.Fresh(3), "3 months: fresh");
            Check.Eq(false, HunterRules.Fresh(4), "4 months: stale");
        }

        [TestMethod, Description("Commissions turned down: two free in a row, then 2 % of the fame each; the row shortens every 6 months; a job not done: 10 %")]
        public void Commission_Refusals()
        {
            Check.Eq(0, HunterRules.RefusalFameLoss(900, 1), "the first: free");
            Check.Eq(0, HunterRules.RefusalFameLoss(900, 2), "the second: free");
            Check.Eq(18, HunterRules.RefusalFameLoss(900, 3), "the third in a row: 2 % of 900");
            Check.Eq(1, HunterRules.RefusalFameLoss(10, 5), "at least 1");
            Check.Eq(0, HunterRules.RefusalFameLoss(0, 5), "no fame, nothing to lose");
            Check.Eq(3, HunterRules.RefusalsAfter(3, 5), "5 months: the row stays");
            Check.Eq(2, HunterRules.RefusalsAfter(3, 6), "6 months: one less");
            Check.Eq(0, HunterRules.RefusalsAfter(3, 60), "never below 0");
            Check.Eq(90, HunterRules.JobFailFameLoss(900), "a job not done: 10 %");
            Check.Eq(0, HunterRules.JobFailFameLoss(0), "no fame");
        }
    }
}
