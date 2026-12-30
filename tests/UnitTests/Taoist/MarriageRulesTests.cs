using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;

namespace UnitTests.Taoist
{
    /// <summary>MarriageRules (6.6.2): nights, fatigue, fertility pills, gifts (no game state).</summary>
    [TestClass]
    public class MarriageRulesTests
    {
        [TestMethod, Description("Fatigue: +1 a night, -2 a month; levels Weary 3, Exhausted 6, Drained 10; at most 15")]
        public void Fatigue_Levels()
        {
            Check.Eq(0, MarriageRules.FatigueLevel(2.9f), "under 3: none");
            Check.Eq(1, MarriageRules.FatigueLevel(3f), "3: Weary");
            Check.Eq(2, MarriageRules.FatigueLevel(6f), "6: Exhausted");
            Check.Eq(3, MarriageRules.FatigueLevel(10f), "10: Drained");
            var f = 0f;
            for (var i = 0; i < 20; i++) f = MarriageRules.AddFatigue(f);
            Check.Eq(MarriageRules.MAX_FATIGUE, f, "capped");
            Check.Eq(11f, MarriageRules.Rest(15f, 2), "2 months: -4");
            Check.Eq(0f, MarriageRules.Rest(3f, 5), "never below 0");
            // 2 nights a month leave no fatigue
            f = 0f;
            for (var m = 0; m < 12; m++) { f = MarriageRules.AddFatigue(MarriageRules.AddFatigue(f)); f = MarriageRules.Rest(f, 1); }
            Check.Eq(0f, f, "2 nights a month: no fatigue left");
        }

        [TestMethod, Description("A night takes 20 stamina, 10 more a fatigue level")]
        public void NightEnergy_ByFatigue()
        {
            Check.Eq(20, MarriageRules.NightEnergy(0), "rested");
            Check.Eq(30, MarriageRules.NightEnergy(1), "Weary");
            Check.Eq(50, MarriageRules.NightEnergy(3), "Drained");
            Check.Eq(50, MarriageRules.NightEnergy(9), "at most Drained");
        }

        [TestMethod, Description("Fertility pills: tiers 1..3 add 2 / 4 / 6 points to the chance of a night; fatigue lowers it; no chance when the couple can have no more children")]
        public void ActChance_Pills()
        {
            Check.Eq(1, MarriageRules.PillTier(MarriageRules.PILL_IDS[0]), "tier 1");
            Check.Eq(3, MarriageRules.PillTier(MarriageRules.PILL_IDS[2]), "tier 3");
            Check.Eq(0, MarriageRules.PillTier(484410401), "a ward pill: not a fertility pill");
            Check.Eq(3f, MarriageRules.ActChance(3f, 0, 1f, 0, true), "no pill: the yearly chance");
            Check.Eq(5f, MarriageRules.ActChance(3f, 1, 1f, 0, true), "tier 1: +2");
            Check.Eq(7f, MarriageRules.ActChance(3f, 2, 1f, 0, true), "tier 2: +4");
            Check.Eq(9f, MarriageRules.ActChance(3f, 3, 1f, 0, true), "tier 3: +6");
            Check.Eq(18f, MarriageRules.ActChance(3f, 3, 2f, 0, true), "a provider doubles it");
            Check.True(MarriageRules.ActChance(3f, 3, 1f, 3, true) < MarriageRules.ActChance(3f, 3, 1f, 1, true), "drained < weary");
            Check.Eq(0f, MarriageRules.ActChance(3f, 3, 1f, 0, false), "no more children");
        }

        [TestMethod, Description("Births: the yearly chance of a young couple of grade 1 is 3 % (halved in 6.6.2)")]
        public void BirthRate_Lowered()
        {
            Check.Eq(3f, FamilyEvent.BIRTH_RATE, "BIRTH_RATE");
            Check.Eq(3f, FamilyEvent.BirthChance(0.1f, 1f, 0), "young couple of grade 1");
        }

        [TestMethod, Description("The pill as a gift: a woman not a partner offended, a man or a partner pleased, more for a higher tier")]
        public void Gift_Reactions()
        {
            Check.True(MarriageRules.GiftIntim(false, false, 1) < 0, "a woman stranger: offended");
            Check.True(MarriageRules.GiftIntim(true, false, 1) > 0, "a man: pleased");
            Check.True(MarriageRules.GiftIntim(false, true, 1) > 0, "the companion: pleased");
            Check.True(MarriageRules.GiftIntim(false, false, 3) < MarriageRules.GiftIntim(false, false, 1), "tier 3 offends more");
        }

        [TestMethod, Description("NPC couples swallow a pill they carry 10 % a month (a skip of several months: the chance of at least one)")]
        public void NpcPill_Chance()
        {
            Check.True(System.Math.Abs(MarriageRules.NpcPillChance(1) - 10f) < 0.001f, "1 month: 10 %");
            Check.True(MarriageRules.NpcPillChance(12) > 70f && MarriageRules.NpcPillChance(12) < 75f, "12 months: ~72 %");
        }

        [TestMethod, Description("Longing: stages at 6 / 12 / 24 / 36 months apart; faithful, romantic, vengeful long faster, carefree slower; faithful, family-oriented, traditional never cheat")]
        public void Longing_Rules()
        {
            Check.Eq(0, MarriageRules.LongingStage(5.9f), "under 6: none");
            Check.Eq(1, MarriageRules.LongingStage(6f), "6: missing");
            Check.Eq(4, MarriageRules.LongingStage(40f), "40: rift");
            Check.Eq(1.3f, MarriageRules.TraitRate(19, 0), "faithful: faster");
            Check.Eq(0.7f, MarriageRules.TraitRate(16, 0), "carefree: slower");
            Check.Eq(1f, MarriageRules.TraitRate(9, 13), "others: 1");
            Check.True(MarriageRules.NeverCheats(0, 19) && MarriageRules.NeverCheats(12, 0) && !MarriageRules.NeverCheats(17, 16), "faithful / family-oriented never cheat, romantic / carefree may");
            Check.Eq(12f, MarriageRules.LongingGain(12, 1f, 0, false, false), "a year apart in the same town: 12");
            Check.True(MarriageRules.LongingGain(12, 1f, 0, true, true) > MarriageRules.LongingGain(12, 1f, 3, false, false), "another town and a seclusion count more than a realm gap");
        }

        [TestMethod, Description("Races of Myriad Races (priors) for the storylines: the same race 100, devil and human -30, the most hostile race of a human is the devils")]
        public void Races_Relations()
        {
            Check.Eq(100, MOD_nE7UL2.Helper.RaceBridge.Relation("human", "human"), "same race");
            Check.Eq(-30, MOD_nE7UL2.Helper.RaceBridge.Relation("human", "devil"), "human / devil");
            Check.Eq(-30, MOD_nE7UL2.Helper.RaceBridge.Relation("devil", "human"), "the order does not matter");
            Check.Eq("devil", MOD_nE7UL2.Helper.RaceBridge.MostHostile("human"), "the most hostile to humans");
        }

        [TestMethod, Description("Cohesion of the races (TaoistApi VERSION 8): 0 without a provider; the provider read (cut to -100..100) and told of a change with its cause; a provider that throws: 0; null removes it")]
        public void Races_Cohesion()
        {
            Check.True(MOD_nE7UL2.Helper.TaoistApi.VERSION >= 8, "VERSION 8 or later", null);
            try
            {
                Check.Eq(0, MOD_nE7UL2.Helper.RaceBridge.Cohesion("human"), "no provider: 0");
                string got = null;
                MOD_nE7UL2.Helper.TaoistApi.RegisterRaceCohesionProvider("test", r => r == "human" ? 250 : -20, (r, d, c) => got = $"{r}|{d}|{c}", null);
                Check.Eq(100, MOD_nE7UL2.Helper.TaoistApi.RaceCohesion("human"), "cut to 100");
                Check.Eq(-20, MOD_nE7UL2.Helper.RaceBridge.Cohesion("devil"), "the provider's value");
                MOD_nE7UL2.Helper.RaceBridge.AddCohesion("human", -5, "race_cause_clan_brawl");
                Check.Eq("human|-5|race_cause_clan_brawl", got, "the change and its cause told");
                got = null;
                MOD_nE7UL2.Helper.RaceBridge.AddCohesion("human", 0, "x");
                Check.True(got == null, "a delta of 0 not told");
                MOD_nE7UL2.Helper.TaoistApi.RegisterRaceCohesionProvider("test", r => throw new System.Exception("boom"), null, null);
                Check.Eq(0, MOD_nE7UL2.Helper.RaceBridge.Cohesion("human"), "a provider that throws: 0");
            }
            finally
            {
                MOD_nE7UL2.Helper.TaoistApi.RegisterRaceCohesionProvider("test", null, null, null);
            }
            Check.Eq(0, MOD_nE7UL2.Helper.RaceBridge.Cohesion("human"), "null removes it");
        }

        [TestMethod, Description("Story T: the trial of the verdict harder by the witnesses against, easier by those for and a good audit; Story X: the answer by the points and the intimacy")]
        public void Late_Storylines()
        {
            Check.True(MOD_nE7UL2.Story.LineT_HeavenlyLedger.TrialExtra(0, 3, 0, false) > MOD_nE7UL2.Story.LineT_HeavenlyLedger.TrialExtra(3, 0, 2, false), "against makes it harder");
            Check.Eq(30, MOD_nE7UL2.Story.LineT_HeavenlyLedger.TrialExtra(0, 20, -5, true), "at most +30");
            Check.Eq(-10, MOD_nE7UL2.Story.LineT_HeavenlyLedger.TrialExtra(10, 0, 5, false), "at least -10");
            Check.True(MOD_nE7UL2.Story.LineX_MendingBond.Mends(210, 0f), "all three things done: mended");
            Check.False(MOD_nE7UL2.Story.LineX_MendingBond.Mends(60, 0f), "too little: parted");
            Check.True(MOD_nE7UL2.Story.LineX_MendingBond.Mends(100, 600f), "a high intimacy helps");
        }

        [TestMethod, Description("A jealous companion believes an explanation 40 % + intimacy / 10, within 20..90")]
        public void Explain_Chance()
        {
            Check.Eq(40f, MarriageRules.ExplainChance(0f), "intimacy 0");
            Check.Eq(90f, MarriageRules.ExplainChance(1000f), "high intimacy: 90");
            Check.Eq(20f, MarriageRules.ExplainChance(-500f), "enmity: 20");
        }
    }
}
