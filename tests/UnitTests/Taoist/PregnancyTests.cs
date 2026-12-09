using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using System.Collections.Generic;
using System.Linq;

namespace UnitTests.Taoist
{
    /// <summary>
    /// Pregnancy (6.6.0, PregnancyRules): the gestation, the twins, the birth providers of other mods (Myriad Races by
    /// race, TaoistApi.RegisterBirthProvider) and the callbacks of the grown children. In the game: TX-08 (family).
    /// </summary>
    [TestClass]
    public class PregnancyTests
    {
        [TestCleanup]
        public void Cleanup()
        {
            PregnancyRules.Register("t1", null);
            PregnancyRules.Register("t2", null);
            PregnancyRules.RegisterChildCallback("t1", null);
            PregnancyRules.RegisterChildCallback("t2", null);
        }

        [TestMethod, Description("No provider: 1x the chance, 10 months, 3 % of twins")]
        public void Default()
        {
            var b = PregnancyRules.Of("f", "m");
            Assert.AreEqual(1f, b.ChanceMultiplier);
            Assert.AreEqual(PregnancyRules.GESTATION_MONTHS, b.Gestation);
            Assert.AreEqual(PregnancyRules.TWIN_RATE, b.TwinRate, 1e-6);
            Assert.AreEqual(110, PregnancyRules.Due(100, b));
        }

        [TestMethod, Description("Combine: multipliers multiply, the longest gestation wins, 0 / missing / null unchanged, limits")]
        public void Combine()
        {
            var b = PregnancyRules.Combine(new List<double[]> { new[] { 0.5, 12, 2 }, new[] { 0.5, 24 }, null, new double[0], new[] { 0, 0, 0.0 } });
            Assert.AreEqual(0.25f, b.ChanceMultiplier, 1e-6);
            Assert.AreEqual(24, b.Gestation);
            Assert.AreEqual(2f, b.TwinMultiplier, 1e-6);
            var big = PregnancyRules.Combine(new List<double[]> { new[] { 100.0, 999, 100 } });
            Assert.AreEqual(PregnancyRules.MAX_CHANCE_MULTIPLIER, big.ChanceMultiplier);
            Assert.AreEqual(PregnancyRules.MAX_GESTATION, big.Gestation);
            Assert.AreEqual(PregnancyRules.TWIN_RATE * PregnancyRules.MAX_CHANCE_MULTIPLIER, big.TwinRate, 1e-6, "twin multiplier cut to 10x");
            Assert.IsTrue(big.TwinRate <= PregnancyRules.MAX_TWIN_RATE);
        }

        [TestMethod, Description("Twins: a roll under the twin rate")]
        public void Twins()
        {
            var b = PregnancyRules.DEFAULT;
            Assert.IsTrue(PregnancyRules.Twins(b, 2.9f));
            Assert.IsFalse(PregnancyRules.Twins(b, 3f));
            b.TwinMultiplier = 0f;
            Assert.IsFalse(PregnancyRules.Twins(b, 0f), "no twins at 0x");
        }

        [TestMethod, Description("Providers: asked with the couple, replaced, removed; an exception ignored")]
        public void Providers()
        {
            string asked = null;
            PregnancyRules.Register("t1", (f, m) => { asked = f + "/" + m; return new[] { 2.0, 6 }; });
            PregnancyRules.Register("t2", (f, m) => throw new System.Exception("broken"));
            var b = PregnancyRules.Of("f", "m");
            Assert.AreEqual("f/m", asked);
            Assert.AreEqual(2f, b.ChanceMultiplier);
            Assert.AreEqual(6, b.Gestation);
            PregnancyRules.Register("t1", (f, m) => new[] { 3.0 });
            Assert.AreEqual(3f, PregnancyRules.Of("f", "m").ChanceMultiplier, "registered again: replaced");
            PregnancyRules.Register("t1", null);
            Assert.AreEqual(1f, PregnancyRules.Of("f", "m").ChanceMultiplier, "removed");
            Assert.IsFalse(PregnancyRules.Register(null, (f, m) => null));
        }

        [TestMethod, Description("Child callbacks: every one called; an error goes to onError, the others still called")]
        public void ChildCallbacks()
        {
            var calls = new List<string>();
            PregnancyRules.RegisterChildCallback("t1", (c, f, m) => throw new System.Exception("broken"));
            PregnancyRules.RegisterChildCallback("t2", (c, f, m) => calls.Add($"{c}:{f}:{m}"));
            var errors = new List<string>();
            PregnancyRules.ChildGrown("c", "f", "m", (src, ex) => errors.Add(src));
            CollectionAssert.AreEqual(new[] { "c:f:m" }, calls);
            CollectionAssert.AreEqual(new[] { "t1" }, errors);
        }

        [TestMethod, Description("Detach / Attach (TX-15: the providers of other mods set aside): none asked meanwhile, then back; one registered meanwhile kept")]
        public void DetachAttach()
        {
            PregnancyRules.Register("t1", (f, m) => new[] { 1.0, 6 });
            var others = PregnancyRules.Detach();
            Assert.AreEqual(PregnancyRules.GESTATION_MONTHS, PregnancyRules.Of("f", "m").Gestation);
            PregnancyRules.Register("t2", (f, m) => new[] { 1.0, 3 });
            PregnancyRules.Attach(others);
            CollectionAssert.AreEquivalent(new[] { "t1", "t2" }, PregnancyRules.Sources.ToList());
            Assert.AreEqual(6, PregnancyRules.Of("f", "m").Gestation);
        }
    }
}
