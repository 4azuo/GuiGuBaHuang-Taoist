using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using P = MOD_nE7UL2.Helper.SummonRules.Power;

namespace UnitTests.Taoist
{
    /// <summary>The sect guardian and the venerable tortoise (AnchorRules): the mean of who they face x a share.</summary>
    [TestClass]
    public class AnchorRulesTests
    {
        [TestMethod, Description("Mean: the average of each stat; none: zero")]
        public void Mean()
        {
            var m = AnchorRules.Mean(new[] { new P(100, 10, 1000), new P(300, 30, 3000) });
            Assert.AreEqual(200, m.Atk, 1e-9); Assert.AreEqual(20, m.Def, 1e-9); Assert.AreEqual(2000, m.Hp, 1e-9);
            Assert.AreEqual(0, AnchorRules.Mean(new P[0]).Hp, 1e-9);
            Assert.AreEqual(0, AnchorRules.Mean(null).Atk, 1e-9);
        }

        [TestMethod, Description("Of: the mean x the shares; a share left out: 1; a broken one: 0; the basis x Bas")]
        public void Shares()
        {
            var mean = new P(100, 10, 1000);
            var r = AnchorRules.Of(mean, AnchorRules.DefaultSectGuardian());
            Assert.AreEqual(150, r.Atk, 1e-9); Assert.AreEqual(20, r.Def, 1e-9); Assert.AreEqual(30000, r.Hp, 1e-9);
            r = AnchorRules.Of(mean, new Dictionary<string, double> { [AnchorRules.MHP] = -5 });
            Assert.AreEqual(100, r.Atk, 1e-9, "left out: 1");
            Assert.AreEqual(0, r.Hp, 1e-9, "broken: 0");
            Assert.AreEqual(120, AnchorRules.Basis(100, AnchorRules.DefaultSectGuardian()), 1e-9);
            Assert.IsTrue(AnchorRules.DefaultTortoise()[AnchorRules.MHP] > 1, "the tortoise outlasts the monsters");
        }
    }
}
