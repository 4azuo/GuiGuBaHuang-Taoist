using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using P = MOD_nE7UL2.Helper.SummonRules.Power;

namespace UnitTests.Taoist
{
    /// <summary>The sect guardian and the venerable tortoise (AnchorRules): a share of the boss of their realm.</summary>
    [TestClass]
    public class AnchorRulesTests
    {
        [TestMethod, Description("The boss of a realm: the area boss of the game, at the level realm x 5; realms out of 1..10 clamped")]
        public void ReferenceBoss()
        {
            Assert.AreEqual(101171, AnchorRules.ReferenceBossId(1));
            Assert.AreEqual(109172, AnchorRules.ReferenceBossId(10));
            Assert.AreEqual(101171, AnchorRules.ReferenceBossId(0), "below 1");
            Assert.AreEqual(109172, AnchorRules.ReferenceBossId(12), "above 10");
            Assert.AreEqual(15, AnchorRules.ReferenceLevel(3));
            Assert.AreEqual(50, AnchorRules.ReferenceLevel(11));
        }

        [TestMethod, Description("The guardian: twice the HP of the boss, its attack and defense; the tortoise: as the boss; a share left out: 1, a broken one: 0")]
        public void Shares()
        {
            var boss = new P(100, 10, 1000);
            var r = AnchorRules.Of(boss, AnchorRules.DefaultSectGuardian());
            Assert.AreEqual(100, r.Atk, 1e-9); Assert.AreEqual(10, r.Def, 1e-9); Assert.AreEqual(2000, r.Hp, 1e-9);
            r = AnchorRules.Of(boss, AnchorRules.DefaultTortoise());
            Assert.AreEqual(1000, r.Hp, 1e-9); Assert.AreEqual(10, r.Def, 1e-9);
            r = AnchorRules.Of(boss, new Dictionary<string, double> { [AnchorRules.MHP] = -5 });
            Assert.AreEqual(100, r.Atk, 1e-9, "left out: 1");
            Assert.AreEqual(0, r.Hp, 1e-9, "broken: 0");
            Assert.AreEqual(100, AnchorRules.Basis(100, AnchorRules.DefaultSectGuardian()), 1e-9);
            Assert.IsTrue(AnchorRules.DefaultSectGuardian()[AnchorRules.DEF] <= 1 && AnchorRules.DefaultTortoise()[AnchorRules.DEF] <= 1, "no defense above the boss's: the hits would come down to nothing");
        }
    }
}
