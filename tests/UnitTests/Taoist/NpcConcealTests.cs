using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;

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
    }
}
