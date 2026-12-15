using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using System.Linq;
using TaskKind = MOD_nE7UL2.Helper.PoliticsRules.TaskKind;
using PlotKind = MOD_nE7UL2.Helper.PoliticsRules.PlotKind;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace UnitTests.Taoist
{
    /// <summary>PoliticsRules (town politics step 1): the seat vote, the contribution ranks, the tasks, the master's judgement, deposing (no game state).</summary>
    [TestClass]
    public class PoliticsRulesTests
    {
        [TestMethod, Description("Seat: realm area - 1 (at least 1); seats 4 a town, 6 a city; yes chance 50 % + intimacy / 10 %, +10 % same side, -20 % jealous, 5..95 %")]
        public void Seat_Rules()
        {
            Check.Eq(1, PoliticsRules.SeatGrade(1), "area 1: realm 1");
            Check.Eq(4, PoliticsRules.SeatGrade(5), "area 5: realm 4");
            Check.Eq(4, PoliticsRules.Seats(false), "a town: 4 seats");
            Check.Eq(6, PoliticsRules.Seats(true), "a city: 6 seats");
            Check.Eq(0.5, PoliticsRules.YesChance(0, false, false), 1e-9, "no intimacy: 50 %");
            Check.Eq(0.75, PoliticsRules.YesChance(150, true, false), 1e-9, "150 and the same side: 75 %");
            Check.Eq(0.3, PoliticsRules.YesChance(0, false, true), 1e-9, "jealous: 30 %");
            Check.Eq(0.95, PoliticsRules.YesChance(5000, true, false), 1e-9, "at most 95 %");
            Check.Eq(0.05, PoliticsRules.YesChance(-5000, false, true), 1e-9, "at least 5 %");
        }

        [TestMethod, Description("A vote passes with more yes than no; a tie: the master's own vote")]
        public void Vote_Passes()
        {
            Check.True(PoliticsRules.Passes(3, 5, false), "3 of 5");
            Check.False(PoliticsRules.Passes(2, 5, true), "2 of 5");
            Check.True(PoliticsRules.Passes(2, 4, true), "a tie, the master for");
            Check.False(PoliticsRules.Passes(2, 4, false), "a tie, the master against");
        }

        [TestMethod, Description("Ranks 0 / 500 / 1,500 / 3,000; salary +20 % and rewards +10 % a rank; the master and the Heir vote twice")]
        public void Contribution_Ranks()
        {
            Check.Eq(0, PoliticsRules.RankOf(0), "Guardian");
            Check.Eq(0, PoliticsRules.RankOf(499), "499: Guardian");
            Check.Eq(1, PoliticsRules.RankOf(500), "Senior Guardian");
            Check.Eq(2, PoliticsRules.RankOf(1500), "Right Hand");
            Check.Eq(3, PoliticsRules.RankOf(9999), "Heir");
            Check.Eq(3, PoliticsRules.HEIR, "the Heir is rank 3");
            Check.Eq(1.6, PoliticsRules.SalaryRate(3), 1e-9, "Heir: salary +60 %");
            Check.Eq(1.2, PoliticsRules.RewardRate(2), 1e-9, "Right Hand: rewards +20 %");
            Check.Eq(1, PoliticsRules.VotesOf(2, false), "a Right Hand: 1 vote");
            Check.Eq(2, PoliticsRules.VotesOf(3, false), "the Heir: 2 votes");
            Check.Eq(2, PoliticsRules.VotesOf(0, true), "the master: 2 votes");
        }

        [TestMethod, Description("NPC guardians 3..12 a month (+1 a realm above the area); a gift: 1 contribution a 10 base taxes")]
        public void Contribution_Npc_Donate()
        {
            Check.Eq(3, PoliticsRules.NpcMonthly(0, 2, 3), "roll 0, under the area: 3");
            Check.Eq(12, PoliticsRules.NpcMonthly(0.999, 3, 3), "roll 0.999: 12");
            Check.Eq(5, PoliticsRules.NpcMonthly(0, 5, 3), "2 realms above: +2");
            Check.Eq(10, PoliticsRules.DonateContribution(10000, 100), "10,000 at a base tax of 100: 10");
            Check.Eq(0, PoliticsRules.DonateContribution(500, 100), "less than 10 base taxes: 0");
            Check.Eq(0, PoliticsRules.DonateContribution(500, 0), "no base tax: 0");
        }

        [TestMethod, Description("Tasks: contribution x (1 + area / 5), reward in base taxes x the rank, months, half lost on a failure")]
        public void Tasks()
        {
            Check.Eq(60, PoliticsRules.TaskContribution(TaskKind.Patrol, 0), "patrol, area 0: 60");
            Check.Eq(240, PoliticsRules.TaskContribution(TaskKind.Escort, 5), "escort, area 5: 120 x 2");
            Check.Eq(560, PoliticsRules.TaskContribution(TaskKind.Defend, 2), "defend, area 2: 400 x 1.4");
            Check.Eq(0, PoliticsRules.TaskContribution(TaskKind.Ambush, 5), "the master's errand gives none");
            Check.Eq(3000L, PoliticsRules.TaskReward(TaskKind.Tax, 100, 0), "tax: 30 base taxes");
            Check.Eq(15600L, PoliticsRules.TaskReward(TaskKind.Defend, 100, 3), "defend, Heir: 120 x 100 x 1.3");
            Check.Eq(2, PoliticsRules.TaskMonths(TaskKind.Patrol), "patrol: 2 months");
            Check.Eq(12, PoliticsRules.TaskMonths(TaskKind.Defend), "defend: 12 months");
            Check.Eq(50, PoliticsRules.FailContribution(100), "failed: half");
            Check.Eq(0.5, PoliticsRules.PayChance(1, 1, 0), 1e-9, "even power, no intimacy: 50 %");
            Check.Eq(0.95, PoliticsRules.PayChance(100, 0, 500), 1e-9, "at most 95 %");
        }

        [TestMethod, Description("The master's judgement: yield chance by intimacy, stand, age, merit, nature, realms; the plot by nature and power")]
        public void Judgement()
        {
            Check.Eq(0.4, PoliticsRules.YieldChance(0, 0, 0, false, 0, false, false, false, 0), 1e-9, "nothing: 40 %");
            Check.Eq(0.95, PoliticsRules.YieldChance(300, 400, 0, true, 2, true, false, false, 0), 1e-9, "a kind old friend: 95 %");
            Check.Eq(0.05, PoliticsRules.YieldChance(-200, 0, 400, false, 0, false, true, true, 2), 1e-9, "a wicked proud foe: 5 %");
            Check.Eq(0.2, PoliticsRules.YieldChance(0, 0, 0, false, 0, false, false, false, 2), 1e-9, "the heir 2 realms above: -20 %");
            Check.Eq(PlotKind.Duel, PoliticsRules.PlotOf(true, false, 120, 100), "proud and stronger: a duel");
            Check.Eq(PlotKind.Ambush, PoliticsRules.PlotOf(true, false, 110, 100), "proud, not stronger enough: an ambush");
            Check.Eq(PlotKind.Poison, PoliticsRules.PlotOf(false, true, 10, 100), "wicked: poison");
            Check.Eq(PlotKind.Ambush, PoliticsRules.PlotOf(false, false, 10, 100), "the others: an ambush");
            Check.Eq(0.1, PoliticsRules.NoticePoison(0, 0), 1e-9, "no sense, no alchemy: 10 %");
            Check.Eq(0.65, PoliticsRules.NoticePoison(3, 1), 1e-9, "sense 3, alchemy rank 1: 65 %");
            Check.Eq(2, PoliticsRules.Killers(1), "area 1: 2 killers");
            Check.Eq(3, PoliticsRules.Killers(4), "area 4: 3 killers");
            Check.Eq(4, PoliticsRules.Killers(9), "area 9: 4 killers");
        }

        [TestMethod, Description("Policies: 17 of a town, 11 of a sect, the exclusive pairs, slots 2 / 3 / 3")]
        public void Policies_List()
        {
            Check.Eq(17, PoliticsRules.TOWN_POLICIES.Length, "17 town policies");
            Check.Eq(11, PoliticsRules.SECT_POLICIES.Length, "11 sect policies");
            CollectionAssert.AreEquivalent(new[] { "heavy_tax", "war_chest" }, PoliticsRules.Opposites("light_tax"), "light taxes: against heavy taxes and the war chest");
            Check.Eq(0, PoliticsRules.Opposites("fortify").Length, "fortify: no opposite");
            Check.True(PoliticsRules.IsSectPolicy("crusade"), "crusade: a sect's");
            Check.False(PoliticsRules.IsSectPolicy("fortify"), "fortify: a town's");
            Check.Eq("heavy_tax", PoliticsRules.Opposite("light_tax"), "light <-> heavy taxes");
            Check.Eq("open_gates", PoliticsRules.Opposite("martial_law"), "martial law <-> open gates");
            Check.Eq<string>(null, PoliticsRules.Opposite("fortify"), "fortify: none");
            Check.Eq(2, PoliticsRules.PolicySlots(false, false), "a town: 2");
            Check.Eq(3, PoliticsRules.PolicySlots(false, true), "a city: 3");
            Check.Eq(3, PoliticsRules.PolicySlots(true, false), "a sect: 3");
        }

        [TestMethod, Description("Fit by nature and side (-0.4..0.4); yes chance 50 % + fit (repeal: -fit) + intimacy / 10 % + 20 % the master proposing")]
        public void Policies_Vote()
        {
            Check.Eq(0.3, PoliticsRules.Fit("hunt_demons", false, false, false, 1, false, false), 1e-9, "a righteous one: hunt the demons +0.3");
            Check.Eq(-0.3, PoliticsRules.Fit("hunt_demons", false, false, false, -1, false, false), 1e-9, "an evil one: -0.3");
            Check.Eq(0.25, PoliticsRules.Fit("merchant_guild", false, false, false, 0, true, false), 1e-9, "a merchant: the guild +0.25");
            Check.Eq(-0.4, PoliticsRules.Fit("blood_rituals", true, false, false, 1, false, false), 1e-9, "a kind righteous one: blood rituals -0.4 (clamped)");
            Check.Eq(0.4, PoliticsRules.Fit("blood_rituals", false, true, false, -1, false, false), 1e-9, "a wicked evil one: +0.4");
            Check.Eq(0.8, PoliticsRules.PolicyYesChance(0.3, false, 0, false), 1e-9, "liked: 80 %");
            Check.Eq(0.2, PoliticsRules.PolicyYesChance(0.3, true, 0, false), 1e-9, "its repeal: 20 %");
            Check.Eq(0.95, PoliticsRules.PolicyYesChance(0.3, false, 200, true), 1e-9, "the master proposing a friend: at most 95 %");
        }

        [TestMethod, Description("Stability: a tenth back to 50 a year, then the policies; tax x (0.75 + s / 200); the rates of the policies")]
        public void Policies_Effects()
        {
            Check.Eq(55, PoliticsRules.StabilityYear(50, 5), "50 + light taxes: 55");
            Check.Eq(41, PoliticsRules.StabilityYear(30, 9), "30: +2 back, +9: 41");
            Check.Eq(100, PoliticsRules.StabilityYear(100, 15), "at most 100");
            Check.Eq(0, PoliticsRules.StabilityYear(0, -20), "at least 0");
            Check.Eq(15, PoliticsRules.StabilityOf("martial_law"), "martial law +15");
            Check.Eq(1.0, PoliticsRules.StabilityTaxRate(50), 1e-9, "50: x1");
            Check.Eq(0.75, PoliticsRules.StabilityTaxRate(0), 1e-9, "0: x0.75");
            Check.Eq(1.25, PoliticsRules.StabilityTaxRate(100), 1e-9, "100: x1.25");
            Check.Eq(1.6, PoliticsRules.PolicyTaxRate("heavy_tax"), 1e-9, "heavy taxes x1.6");
            Check.Eq(1.2, PoliticsRules.PolicyPopulationRate("open_gates"), 1e-9, "open gates: mortals x1.2");
            Check.Eq(1.2, PoliticsRules.PolicyLivesRate("fortify", true), 1e-9, "fortify, defending: x1.2");
            Check.Eq(1.0, PoliticsRules.PolicyLivesRate("fortify", false), 1e-9, "fortify, attacking: x1");
            Check.Eq(1500L, PoliticsRules.PolicyBudget("merchant_guild", 10000, 0), "the guild: 15 % of the income");
            Check.Eq(-500L, PoliticsRules.PolicyBudget("fortify", 0, 10000), "fortify: -5 % of the budget");
            Check.Eq(20000L, PoliticsRules.SectBudget("pill_trade", 100, 0), "pill trade: 200 base taxes");
            Check.Eq(0.9, PoliticsRules.SectAreaPopulationRate("blood_rituals"), 1e-9, "blood rituals: the area's mortals x0.9");
            Check.Eq(0.5, PoliticsRules.WaveRate("guard_patrols", true), 1e-9, "guard patrols: waves x0.5");
            Check.Eq(0.75, PoliticsRules.WaveRate("beast_hunts", false), 1e-9, "a sect's beast hunts: the towns of the area x0.75");
            Check.Eq(0.5, PoliticsRules.WarTargetRate("isolation"), 1e-9, "isolation: wars against it x0.5");
            Check.Eq(1.2, PoliticsRules.PolicyLivesRate("war_chest", false), 1e-9, "war chest, attacking: x1.2");
            Check.Eq(0.7, PoliticsRules.PolicyTaxRate("isolation"), 1e-9, "isolation: taxes x0.7");
            Check.Eq(10, PoliticsRules.StabilityOf("festival"), "festivals +10");
            Check.Eq(-300L, PoliticsRules.PolicyBudget("festival", 0, 10000), "festivals: -3 % of the budget");
            foreach (var k in PoliticsRules.TOWN_POLICIES) Check.True(!PoliticsRules.IsSectPolicy(k), $"{k}: a town's");
            foreach (var k in PoliticsRules.SECT_POLICIES) Check.True(PoliticsRules.IsSectPolicy(k), $"{k}: a sect's");
        }

        [TestMethod, Description("Usurpation: who helps the town; the alliance's delay, size, return")]
        public void Usurpation()
        {
            Check.True(PoliticsRules.Helps(1, 5, 6, false, false), "righteous, a realm below: helps");
            Check.False(PoliticsRules.Helps(1, 3, 6, false, false), "3 realms below: no");
            Check.False(PoliticsRules.Helps(0, 9, 6, false, false), "neutral: no");
            Check.False(PoliticsRules.Helps(1, 9, 6, true, false), "the player's family: no");
            Check.Eq(36, PoliticsRules.AllianceDelay(0, 0), "nobody around, no karma: 36 months");
            Check.Eq(18, PoliticsRules.AllianceDelay(3, 0), "3 righteous masters: 18");
            Check.Eq(12, PoliticsRules.AllianceDelay(3, -2), "and karma -2: 12");
            Check.Eq(3, PoliticsRules.AllianceDelay(10, -5), "at least 3");
            Check.Eq(3, PoliticsRules.AllianceSize(0), "3 at first");
            Check.Eq(7, PoliticsRules.AllianceSize(2), "+2 a defense");
            Check.Eq(8, PoliticsRules.AllianceSize(9), "at most 8");
            Check.Eq(72, PoliticsRules.AllianceReturn(1), "back in 6 years after a defense");
            Check.Eq(120, PoliticsRules.AllianceReturn(9), "at most 10 years");
        }

        [TestMethod, Description("Resources and levels: production, prices, seats and policies by level, the cost of a level, the claim range")]
        public void Resources_Levels()
        {
            Check.Eq(220L, PoliticsRules.Production(PoliticsRules.Res.Timber, 2, 2000, 0, 0), "timber: 100 x 2 + 2000 / 100");
            Check.Eq(130L, PoliticsRules.Production(PoliticsRules.Res.Granite, 2, 2000, 0, 0), "granite: 60 x 2 + 2000 / 200");
            Check.Eq(900L, PoliticsRules.Production(PoliticsRules.Res.Iron, 3, 0, 2, 0), "iron: 150 x 3 x 2 veins");
            Check.Eq(0L, PoliticsRules.Production(PoliticsRules.Res.Herb, 3, 0, 2, 0), "no herb valley: no herb");
            Check.Eq(0L, PoliticsRules.Production(PoliticsRules.Res.Pearl, 9, 99999, 9, 9), "pearls: never made");
            Check.Eq(300L, PoliticsRules.Price(PoliticsRules.Res.Timber, 100, true), "timber bought: 2 x 100 x 1.5");
            Check.Eq(200000L, PoliticsRules.Price(PoliticsRules.Res.Pearl, 100, false), "a pearl: 2,000 base taxes");
            Check.Eq(1, PoliticsRules.StartLevel(false), "a town starts at 1");
            Check.Eq(3, PoliticsRules.StartLevel(true), "a city is level 3");
            Check.Eq(4, PoliticsRules.SeatsOf(1), "4 seats at level 1");
            Check.Eq(9, PoliticsRules.SeatsOf(6), "9 at level 6");
            Check.Eq(2, PoliticsRules.PolicySlotsOf(2), "2 policies at level 2");
            Check.Eq(5, PoliticsRules.PolicySlotsOf(6), "5 at level 6");
            var c3 = PoliticsRules.CostOf(3, 2);
            Check.Eq(9000000L, c3.Budget, "level 3, area 2: 3^2 x 1,000,000 (today's city upgrade)");
            Check.Eq(1600L, c3.Res[0], "timber 800 x area");
            Check.Eq(3, c3.Palace, "palace 3");
            var c6 = PoliticsRules.CostOf(6, 1);
            Check.Eq(10L, c6.Res[4], "10 pearls (not by area)");
            Check.Eq(8, c6.MasterGrade, "a master of realm 8");
            Check.Eq(8, PoliticsRules.ClaimRange(1), "claims within 8 cells at level 1");
            Check.Eq(18, PoliticsRules.ClaimRange(6), "18 at level 6");
        }

        [TestMethod, Description("War goals of an NPC, vassal slots, tribute, loyalty, rebellion")]
        public void Vassals()
        {
            Check.Eq("liberate", PoliticsRules.NpcGoal(true, false, true, true, true, true), "a kind master frees the vassals first");
            Check.Eq("annex", PoliticsRules.NpcGoal(true, false, false, true, false, false), "a proud master annexes a small town");
            Check.Eq("vassal", PoliticsRules.NpcGoal(true, false, false, false, false, false), "or makes a vassal");
            Check.Eq("spot", PoliticsRules.NpcGoal(false, true, false, false, true, false), "a wicked one takes a spot");
            Check.Eq("pillage", PoliticsRules.NpcGoal(false, false, false, false, false, false), "the others pillage");
            Check.Eq(0, PoliticsRules.VassalSlots(1), "level 1: no vassal");
            Check.Eq(2, PoliticsRules.VassalSlots(3), "level 3: 2");
            Check.Eq(8, PoliticsRules.VassalSlots(6), "level 6: 8");
            Check.Eq(2000L, PoliticsRules.Tribute(0.2, 10000, 99999), "20 % of 10,000");
            Check.Eq(500L, PoliticsRules.Tribute(0.2, 10000, 500), "at most the budget");
            Check.Eq(-5, PoliticsRules.LoyaltyYear(1, 0.2, 0, false, false, false, false, false), "an even bond: -5 a year");
            Check.Eq(5, PoliticsRules.LoyaltyYear(1, 0.2, 0, false, true, false, false, false), "the same side: +5");
            Check.Eq(-75, PoliticsRules.LoyaltyYear(0, 0.4, -400, true, false, false, true, true), "a proud master, a hated weak overlord, a lost war, low stability: -75");
            Check.Eq(0.0, PoliticsRules.RebelChance(20), 1e-9, "20: no rebellion");
            Check.Eq(0.3, PoliticsRules.RebelChance(10), 1e-9, "10: 30 %");
            Check.Eq(0.6, PoliticsRules.RebelChance(0), 1e-9, "0: 60 %");
        }

        [TestMethod, Description("Deposing: 40 % + 30 % the proof + (intimacy with the player - with the master) / 10 %; two thirds needed")]
        public void Depose()
        {
            Check.Eq(0.7, PoliticsRules.DeposeChance(0, 0, true), 1e-9, "the proof: 70 %");
            Check.Eq(0.4, PoliticsRules.DeposeChance(100, 100, false), 1e-9, "no proof, equal: 40 %");
            Check.Eq(0.05, PoliticsRules.DeposeChance(-500, 500, true), 1e-9, "loyal to the master: 5 %");
            Check.True(PoliticsRules.DeposePasses(4, 6), "4 of 6");
            Check.False(PoliticsRules.DeposePasses(3, 6), "3 of 6");
            Check.False(PoliticsRules.DeposePasses(0, 0), "no vote");
        }

        [TestMethod, Description("Fortify: the city wall x0.7, an NPC master raises it once the budget holds one wall (not 1.5)")]
        public void FortifyWalls()
        {
            Assert.AreEqual(1.0, Rules.WallCostRate(false));
            Assert.AreEqual(0.7, Rules.WallCostRate(true), 1e-9);
            Assert.AreEqual(1.5, Rules.NpcWallBudget(false, 1.5), 1e-9);
            Assert.AreEqual(1.0, Rules.NpcWallBudget(true, 1.5), 1e-9);
            Assert.AreEqual(0.8, Rules.NpcWallBudget(true, 0.8), 1e-9, "a lower config stays");
        }

        [TestMethod, Description("The resources at work: granite of the wall, iron of the guards, herbs of the mortals")]
        public void ResourceUpkeep()
        {
            Assert.AreEqual(150L * 3 * 2, Rules.WallGranite(3, 2), "wall level 2 in area 3: 900 granite");
            Assert.AreEqual(150L * 1 * 5, Rules.WallGranite(0, 5), "area at least 1");
            Assert.AreEqual(25L * 2 * 6, Rules.GuardIron(2, 6), "6 guards in area 2: 300 iron a year");
            Assert.AreEqual(6, Rules.ArmedGuards(6, false), "not armed: as many");
            Assert.AreEqual(9, Rules.ArmedGuards(6, true), "armed: x1.5");
            Assert.AreEqual(5, Rules.ArmedGuards(3, true), "4.5 rounded up");
            Assert.AreEqual(1L, Rules.HerbNeed(0), "at least one herb");
            Assert.AreEqual(5L, Rules.HerbNeed(10000), "10,000 mortals: 5 herbs");
            Assert.AreEqual(50L, Rules.HerbNeed(100000), "a big city: 50");
        }

        [TestMethod, Description("Town levels: the features of the mod by level (1-2 the game's own; the notices from 3, the commissions from 4, the market from 5, the board's jobs from 6)")]
        public void FeatureLevels()
        {
            Assert.AreEqual(3, PoliticsRules.FeatureLevel("wanted"));
            Assert.AreEqual(3, PoliticsRules.FeatureLevel("hire_team"));
            Assert.AreEqual(4, PoliticsRules.FeatureLevel("commission"));
            Assert.AreEqual(4, PoliticsRules.FeatureLevel("intel"));
            Assert.AreEqual(5, PoliticsRules.FeatureLevel("real_market"));
            Assert.AreEqual(6, PoliticsRules.FeatureLevel("board_jobs"));
            Assert.AreEqual(1, PoliticsRules.FeatureLevel("unknown"));
            // the palace and the houses (the clans' mansions) by the town level
            CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 5, 5 }, new[] { 1, 2, 3, 4, 5, 6 }.Select(l => PoliticsRules.PalaceMaxOf(l, 5)).ToArray());
            CollectionAssert.AreEqual(new[] { 3, 4, 5, 6, 6, 6 }, new[] { 1, 2, 3, 4, 5, 6 }.Select(l => PoliticsRules.HouseMaxOf(l, 6)).ToArray());
            Assert.IsTrue(System.Linq.Enumerable.All(PoliticsRules.FEATURE_LEVELS.Values,x => x >= 1 && x <= PoliticsRules.MAX_LEVEL));
        }

        [TestMethod, Description("Town levels: the sub-buildings cheaper from level 4, the highest wall by level")]
        public void LevelBuildings()
        {
            Assert.AreEqual(1.0, Rules.LevelBuildRate(1), 1e-9);
            Assert.AreEqual(1.0, Rules.LevelBuildRate(3), 1e-9);
            Assert.AreEqual(0.9, Rules.LevelBuildRate(4), 1e-9);
            Assert.AreEqual(0.7, Rules.LevelBuildRate(6), 1e-9);
            Assert.AreEqual(2, Rules.WallMaxOf(3, 5), "a city (level 3): wall 2");
            Assert.AreEqual(5, Rules.WallMaxOf(6, 5), "level 6: wall 5");
            Assert.AreEqual(4, Rules.WallMaxOf(6, 4), "at most the config");
            Assert.AreEqual(1, Rules.WallMaxOf(1, 5), "at least 1");
        }

        [TestMethod, Description("Intrigue: the election, the coup, the trial, the refugees")]
        public void Intrigue()
        {
            Assert.AreEqual(1, Rules.ElectionWinner(new[] { 2, 5, 3 }, new[] { 9.0, 1, 1 }), "the most votes");
            Assert.AreEqual(2, Rules.ElectionWinner(new[] { 4, 1, 4 }, new[] { 1.0, 9, 3 }), "a tie: the stronger");
            Assert.IsTrue(Rules.CoupBrews(-60, 2), "a hostile council with 2 plotters");
            Assert.IsFalse(Rules.CoupBrews(-60, 1), "one plotter: no coup");
            Assert.IsFalse(Rules.CoupBrews(-40, 3), "the council not hostile enough");
            Assert.IsTrue(Rules.CoupWins(300, 100, 0.7), "75 % of the power: a roll of 0.7 wins");
            Assert.IsFalse(Rules.CoupWins(300, 100, 0.8), "a roll of 0.8 loses");
            Assert.AreEqual(0.8, Rules.TrialChance(0, 0), 1e-9, "the ledgers: 80 %");
            Assert.AreEqual(0.95, Rules.TrialChance(500, 0), 1e-9, "at most 95 %");
            Assert.AreEqual(0.3, Rules.TrialChance(0, 500), 1e-9, "a friend of the accused");
            Assert.AreEqual((1000L, 0L), Rules.Refugees(10000, false), "a tenth to the winner");
            Assert.AreEqual((500L, 500L), Rules.Refugees(10000, true), "half to the towns of open gates");
        }

        [TestMethod, Description("Riots under 25 stability; the NPC answer; the vassals' troops")]
        public void RiotsAndTroops()
        {
            Assert.AreEqual(0, Rules.RiotChance(25), 1e-9, "25: calm");
            Assert.AreEqual(0.04, Rules.RiotChance(24), 1e-9, "24: 4 %");
            Assert.AreEqual(0.6, Rules.RiotChance(10), 1e-9, "10: 60 %");
            Assert.AreEqual(1.0, Rules.RiotChance(0), 1e-9, "0: every year");
            Assert.AreEqual(Rules.RiotAnswer.Appease, Rules.NpcRiotAnswer(true, 1000), "a kind master with a budget appeases");
            Assert.AreEqual(Rules.RiotAnswer.Crush, Rules.NpcRiotAnswer(true, 0), "a kind master without a budget crushes");
            Assert.AreEqual(Rules.RiotAnswer.Crush, Rules.NpcRiotAnswer(false, 1000), "the others crush");
            Assert.AreEqual(1.0, Rules.TroopsRate(0), 1e-9, "no vassal");
            Assert.AreEqual(1.2, Rules.TroopsRate(2), 1e-9, "2 vassals: +20 %");
            Assert.AreEqual(1.3, Rules.TroopsRate(8), 1e-9, "at most +30 %");
        }

        [TestMethod, Description("Areas: the leader areas, the ways Seal the borders closes, the weights, the slots, the votes of the assembly")]
        public void AreaLeaders()
        {
            Check.True(Rules.IsLeaderArea(2) && Rules.IsLeaderArea(8) && !Rules.IsLeaderArea(3) && !Rules.IsLeaderArea(1), "areas 2 4 6 8");
            Check.Eq("3", string.Join(",", Rules.SealedWays(2)), "area 2 seals 3");
            Check.Eq("3,5", string.Join(",", Rules.SealedWays(4)), "area 4 seals 3 and 5");
            Check.Eq("5,7", string.Join(",", Rules.SealedWays(6)), "area 6 seals 5 and 7");
            Check.Eq("7", string.Join(",", Rules.SealedWays(8)), "area 8 seals 7");
            Check.Eq(0, Rules.SealedWays(5).Length, 0, "an odd area seals nothing");
            Check.Eq(3, Rules.AssemblyWeight(true, 0), 0, "a sect weighs 3");
            Check.Eq(5, Rules.AssemblyWeight(false, 5), 0, "a town its level");
            Check.Eq(1, Rules.AssemblyWeight(false, 0), 0, "at least 1");
            Check.Eq(3, Rules.AreaSlots(false, 5), 0, "3 policies");
            Check.Eq(4, Rules.AreaSlots(false, Rules.MAX_LEVEL), 0, "4 for a leader of a level 6 town");
            Check.Eq(4, Rules.AreaSlots(true, 0), 0, "4 for a sect");
            Check.True(Rules.AreaPasses(6, 10, false, false), "enact: more than half");
            Check.False(Rules.AreaPasses(5, 10, false, true), "enact: half is not enough");
            Check.False(Rules.AreaPasses(6, 10, true, false), "a repeal against the leader: 2/3");
            Check.True(Rules.AreaPasses(7, 10, true, false), "7 of 10 repeal against the leader");
            Check.True(Rules.AreaPasses(6, 10, true, true), "a repeal with the leader: more than half");
            Check.True(Rules.CandidateScore(true, -500, false, 0) > Rules.CandidateScore(false, 999, true, 1), "a master votes for itself first");
            Check.True(Rules.AreaYesChance(0.8, false, 0) > 0.5 && Rules.AreaYesChance(0.8, true, 0) < 0.5, "a liked policy: yes to enact, no to repeal");
            Check.True(Rules.AreaFit("ban_demonic_arts", 1, false, false) > 0 && Rules.AreaFit("ban_demonic_arts", -1, false, false) < 0, "the ban: righteous for, evil against");
        }
    }
}
