using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using System;
using System.Linq;

namespace UnitTests.Taoist
{
    /// <summary>NpcConceal: the values of the hidden NPC info (design docs/Taoist/09-NpcInfo-Concealment-Draft.md).</summary>
    [TestClass]
    public class NpcConcealTests
    {
        [TestMethod, Description("NpcConceal.Mask: hidden ???, first digit (453 -> 4xx, 12,345 -> 1x,xxx), exact; masking twice gives the same text")]
        public void Mask_ThreeLevels()
        {
            Check.Eq("4xx", NpcConceal.Mask("453", NpcConceal.Num.FirstDigit), "453");
            Check.Eq("1x,xxx", NpcConceal.Mask("12,345", NpcConceal.Num.FirstDigit), "12,345");
            Check.Eq("1xx/4xx", NpcConceal.Mask("130/462", NpcConceal.Num.FirstDigit), "a value / its max");
            Check.Eq("3xx%", NpcConceal.Mask("391%", NpcConceal.Num.FirstDigit), "a rate");
            Check.Eq("7", NpcConceal.Mask("7", NpcConceal.Num.FirstDigit), "one digit");
            Check.Eq("???/???", NpcConceal.Mask("130/462", NpcConceal.Num.Hidden), "hidden");
            Check.Eq("+Hp: ???", NpcConceal.Mask("+Hp: 2365", NpcConceal.Num.Hidden), "the words stay");
            Check.Eq("130/462", NpcConceal.Mask("130/462", NpcConceal.Num.Exact), "exact");
            var once = NpcConceal.Mask("29190/29190", NpcConceal.Num.FirstDigit);
            Check.Eq(once, NpcConceal.Mask(once, NpcConceal.Num.FirstDigit), "first digit twice");
            Check.Eq("???", NpcConceal.Mask("???", NpcConceal.Num.Hidden), "hidden twice");
            Check.Eq("???/???", NpcConceal.Mask("4xx/1x,xxx", NpcConceal.Num.Hidden), "a first-digit number hidden whole");
        }

        [TestMethod, Description("NpcConceal: realm in phases; D = dR + bonuses (at most +-4), hearsay at most +2; tables of the numbers, realm, portrait")]
        public void D_AndTables()
        {
            Check.Eq(1, NpcConceal.Realm(1, 1), "Qi Refining early");
            Check.Eq(30, NpcConceal.Realm(10, 3), "realm 10 late");
            Check.Eq(7, NpcConceal.D(3, 20, 0), "bonuses capped at +4");
            Check.Eq(-7, NpcConceal.D(-3, 0, 20), "bonuses capped at -4");
            Check.Eq(2, NpcConceal.D(9, 0, 0, close: false), "hearsay: at most +2");
            Check.Eq(-9, NpcConceal.D(-9, 0, 0, close: false), "hearsay never better than a close look");
            Check.Eq(1.5, NpcConceal.Perception(3, 400, -400, false, false), "sense +1.5, insight +1 at most, luck -1 at most");
            Check.Eq(-2.0, NpcConceal.Perception(0, 0, 0, true, true), "low focus and energy");
            Check.Eq(3.0, NpcConceal.Concealment(2, 2, true), "NPC sense +1, Dao heart +1, dark trait +1");

            Check.Eq(NpcConceal.Num.Exact, NpcConceal.NumOf(6), "D +6");
            Check.Eq(NpcConceal.Num.FirstDigit, NpcConceal.NumOf(5), "D +5");
            Check.Eq(NpcConceal.Num.FirstDigit, NpcConceal.NumOf(-2), "D -2");
            Check.Eq(NpcConceal.Num.Hidden, NpcConceal.NumOf(-3), "D -3");
            Check.Eq(NpcConceal.RealmShown.Full, NpcConceal.RealmOf(-2), "realm D -2");
            Check.Eq(NpcConceal.RealmShown.BigRealm, NpcConceal.RealmOf(-5), "realm D -5");
            Check.Eq(NpcConceal.RealmShown.Unfathomable, NpcConceal.RealmOf(-6), "realm D -6");
            Check.Eq(NpcConceal.Portrait.Clear, NpcConceal.PortraitOf(-5, false), "portrait dR -5");
            Check.Eq(NpcConceal.Portrait.Dark, NpcConceal.PortraitOf(-6, false), "portrait dR -6");
            Check.Eq(NpcConceal.Portrait.Silhouette, NpcConceal.PortraitOf(-9, false), "portrait dR -9");
            Check.Eq(NpcConceal.Portrait.Clear, NpcConceal.PortraitOf(-20, true), "God Eye");
        }

        [TestMethod, Description("NpcConceal.IntimTier: I0 enemy (<= -100) .. I5 confidant (>= 250)")]
        public void IntimTiers()
        {
            Check.Eq(0, NpcConceal.IntimTier(-100), "-100");
            Check.Eq(1, NpcConceal.IntimTier(-99), "-99");
            Check.Eq(1, NpcConceal.IntimTier(0), "0");
            Check.Eq(2, NpcConceal.IntimTier(50), "50");
            Check.Eq(3, NpcConceal.IntimTier(120), "120");
            Check.Eq(4, NpcConceal.IntimTier(180), "180: a friend (HirePeopleEvent)");
            Check.Eq(5, NpcConceal.IntimTier(250), "250");
            Check.Eq(5, NpcConceal.IntimTier(1000), "1000");
        }

        [TestMethod, Description("NpcConceal step 2: skills followed up to 1 big realm above; worn items hidden / kind / grade / full")]
        public void SkillsAndWornItems()
        {
            Check.True(NpcConceal.CanFollow(10, 7), "NPC 3 phases above: followed");
            Check.True(!NpcConceal.CanFollow(11, 7), "NPC 4 phases above: too fast");
            Check.Eq(NpcConceal.Worn.Hidden, NpcConceal.WornOf(-6, 10, true), "dR -6: hidden whatever D / I");
            Check.Eq(NpcConceal.Worn.Kind, NpcConceal.WornOf(-5, -3, false), "dR -5, D -3: the kind");
            Check.Eq(NpcConceal.Worn.Grade, NpcConceal.WornOf(0, -2, false), "D -2: the grade");
            Check.Eq(NpcConceal.Worn.Full, NpcConceal.WornOf(0, 6, false), "D +6: full");
            Check.Eq(NpcConceal.Worn.Full, NpcConceal.WornOf(-3, -4, true), "I3: full");
        }

        [TestMethod, Description("NpcConceal step 3: constitutions shown by dR, D, battle, intimacy (design 6b)")]
        public void Bodies()
        {
            Check.Eq(NpcConceal.Body.Hidden, NpcConceal.BodyOf(true, -6, 10, true, 0, false), "dR -6: nothing by the eye or battle");
            Check.Eq(NpcConceal.Body.Exact, NpcConceal.BodyOf(true, -6, -10, false, 5, false), "dR -6 but I5: the tier");
            Check.Eq(NpcConceal.Body.Type, NpcConceal.BodyOf(false, -6, -10, false, 4, false), "I4: the type");
            Check.Eq(NpcConceal.Body.Exact, NpcConceal.BodyOf(false, 0, 6, false, 0, false), "D +6: the tier");
            Check.Eq(NpcConceal.Body.Band, NpcConceal.BodyOf(true, 0, 3, false, 0, false), "outward, D +3: the band");
            Check.Eq(NpcConceal.Body.Type, NpcConceal.BodyOf(false, 0, 3, false, 0, false), "inward, D +3: the type");
            Check.Eq(NpcConceal.Body.Type, NpcConceal.BodyOf(true, 0, 0, false, 0, false), "outward, D 0: the type");
            Check.Eq(NpcConceal.Body.Hidden, NpcConceal.BodyOf(false, 0, 0, false, 0, false), "inward, D 0: hidden");
            Check.Eq(NpcConceal.Body.Type, NpcConceal.BodyOf(false, 0, 0, true, 0, false), "inward seen in battle: the type");
            Check.Eq(NpcConceal.Body.Special, NpcConceal.BodyOf(false, -3, -4, false, 0, false), "D -4: a special body");
            Check.Eq(NpcConceal.Body.Hidden, NpcConceal.BodyOf(true, -3, -6, false, 0, false), "D -6: hidden");
            Check.Eq(NpcConceal.Body.Exact, NpcConceal.BodyOf(false, -9, -20, false, 0, true), "full view");
            Check.Eq(NpcConceal.Band.Low, NpcConceal.BandOf(3), "tier 3 low");
            Check.Eq(NpcConceal.Band.Middle, NpcConceal.BandOf(4), "tier 4 middle");
            Check.Eq(NpcConceal.Band.High, NpcConceal.BandOf(9), "tier 9 high");
            Check.Eq(NpcConceal.Band.Peak, NpcConceal.BandOf(10), "tier 10 peak");
        }

        [TestMethod, Description("NpcConceal step 4: backfire levels, chances, guard, reactions")]
        public void Backfire()
        {
            Check.Eq(0, NpcConceal.BackfireLevel(-5), "D -5: none");
            Check.Eq(1, NpcConceal.BackfireLevel(-6), "D -6: B1");
            Check.Eq(2, NpcConceal.BackfireLevel(-9), "D -9: B2");
            Check.Eq(3, NpcConceal.BackfireLevel(-14), "D -14: B3");
            Check.Eq(4, NpcConceal.BackfireLevel(-15), "D -15: B4");
            Check.Eq(5, NpcConceal.BackfireLevel(-18), "D -18: B5");
            Check.Eq(40.0, NpcConceal.BackfireChance(1, 2, 0), "B1: 20 + 10 a NPC sense level");
            Check.Eq(30.0, NpcConceal.BackfireChance(2, 2, 50), "B2: 40 - luck 50 / 5");
            Check.Eq(80.0, NpcConceal.BackfireChance(5, 0, 1000), "luck at most -20");
            Check.Eq(0.0, NpcConceal.BackfireChance(0, 5, 0), "no level, no chance");
            Check.Eq(0.7, NpcConceal.BackfireGuard(3), "sense 3: -30 %");
            Check.Eq(0.5, NpcConceal.BackfireGuard(9), "at most -50 %");
            Check.Eq((5, 0, 0.0), NpcConceal.Reaction(0, 2), "kind: intimacy -5");
            Check.Eq((0, 25, 0.0), NpcConceal.Reaction(1, 1), "Middle Way B1: hatred 50 x 0.5");
            Check.Eq((0, 180, 20.0), NpcConceal.Reaction(2, 4), "Wicked B4: 120 x 1.5, duel 20 %");
            Check.Eq((0, 600, 40.0), NpcConceal.Reaction(3, 5, 1.5), "Evil B5 Vengeful: 200 x 2 x 1.5");
        }

        [TestMethod, Description("HirePeopleEvent.ConfirmText: the info of a Hire / Dismiss button (cost, reputation, team, pay) in its confirmation, empty lines left out")]
        public void HireConfirmText()
        {
            Check.Eq("Hire?\n16,225 (1,622/month)\n480 reputation", MOD_nE7UL2.Mod.HirePeopleEvent.ConfirmText("Hire?", "16,225 (1,622/month)", "480 reputation"), "question, cost, reputation");
            Check.Eq("Dismiss?\nTeam: A", MOD_nE7UL2.Mod.HirePeopleEvent.ConfirmText("Dismiss?", "Team: A", null), "no pay line for a friend");
            Check.Eq("Dismiss?", MOD_nE7UL2.Mod.HirePeopleEvent.ConfirmText("Dismiss?", "", null), "no info");
            // the game's message box holds 3 lines of about 28 characters: the question wraps, so with a cost and a reputation it is long
            Check.True(MOD_nE7UL2.Helper.InfoDialog.IsLong(MOD_nE7UL2.Mod.HirePeopleEvent.ConfirmText("Are you sure about adding this person?", "34,628 (3,462/month)", "480 reputation")), "hire confirmation: the text window");
            Check.True(!MOD_nE7UL2.Helper.InfoDialog.IsLong("Cost 306.\nAre you sure?"), "a short confirmation stays a message box");
        }

        [TestMethod, Description("NpcConceal: NPC talismans (talisman artisans), shop grades, log years, aura strength")]
        public void TalismansShopsAura()
        {
            Check.Eq(0.0, NpcConceal.NpcTalisman(0), "no talisman art");
            Check.Eq(1.0, NpcConceal.NpcTalisman(3), "rank 3: +1");
            Check.Eq(2.0, NpcConceal.NpcTalisman(4), "rank 4: +2");
            Check.Eq(4, NpcConceal.ShopGrade(2, false), "a town of area 2: up to grade 4");
            Check.Eq(6, NpcConceal.ShopGrade(2, true), "a city of area 2: up to grade 6");
            // the stock of a month is random: 1..5 of a low grade, 0..4 of a middle one, 0..2 of a high one (averages 3 / 2 / 1)
            var rnd = new System.Random(7);
            foreach (var (grade, min, max, avg) in new[] { (1, 1, 5, 3.0), (5, 0, 4, 2.0), (9, 0, 2, 1.0) })
            {
                var rolls = Enumerable.Range(0, 4000).Select(_ => NpcConceal.ShopStock(grade, rnd)).ToList();
                Check.Eq(min, rolls.Min(), $"grade {grade}: fewest {min} a month");
                Check.Eq(max, rolls.Max(), $"grade {grade}: most {max} a month");
                Check.True(Math.Abs(rolls.Average() - avg) < 0.1, $"grade {grade}: {avg} a month on average ({rolls.Average():0.00})");
            }
            Check.Eq(0, NpcConceal.DrawLimit(0), "no talisman art: draws nothing");
            Check.Eq(4, NpcConceal.DrawLimit(4), "rank 4: 4 talismans a month");
            Check.Eq(9, NpcConceal.ShopGrade(10, true), "at most grade 9");
            Check.Eq(5, NpcConceal.LOG_YEARS_I3, "I3: 5 years of log");
            Check.Eq(20, NpcConceal.LOG_YEARS_I4, "I4: 20 years");
            Check.Eq(0.25f, MOD_nE7UL2.Mod.NpcConcealEvent.AuraStrength(NpcConceal.Body.Type, 9), "type only: faint");
            Check.Eq(0.70, MOD_nE7UL2.Mod.NpcConcealEvent.AuraStrength(NpcConceal.Body.Exact, 10), 0.001, "peak tier shown: strong");
        }

        [TestMethod, Description("NpcConceal section 9: find factor by H, lose track chance")]
        public void FindFactor()
        {
            Check.Eq(1.5, NpcConceal.FindFactor(6), "H +6");
            Check.Eq(1.2, NpcConceal.FindFactor(3), "H +3");
            Check.Eq(1.0, NpcConceal.FindFactor(-2), "H -2");
            Check.Eq(0.5, NpcConceal.FindFactor(-5), "H -5");
            Check.Eq(0.2, NpcConceal.FindFactor(-8), "H -8");
            Check.Eq(0.0, NpcConceal.FindFactor(-9), "H -9");
            Check.Eq(0.0, NpcConceal.LoseTrackChance(1.5, 0), "sees through: keeps track");
            Check.Eq(25.0, NpcConceal.LoseTrackChance(0.5, 0), "x0.5: 25 %");
            Check.Eq(95.0, NpcConceal.LoseTrackChance(0.5, 70), "+ Track-Erasing 70");
            Check.Eq(100.0, NpcConceal.LoseTrackChance(0, 100), "Heaven-Veiling");
        }
    }
}
