using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using System;

namespace UnitTests.Taoist
{
    /// <summary>
    /// Prices of the town shops set by other mods (6.6.0, PriceRules; TaoistApi.RegisterPriceProvider, VERSION 3: Myriad
    /// Races by the race of the town master): the multipliers of the providers, the buy rate x m, the sell rate / m.
    /// </summary>
    [TestClass]
    public class PriceRulesTests
    {
        [TestCleanup]
        public void Cleanup()
        {
            PriceRules.Register("t1", null);
            PriceRules.Register("t2", null);
        }

        [TestMethod, Description("No provider: 1x, the rates unchanged")]
        public void Default()
        {
            Assert.AreEqual(1.0, PriceRules.Of("town", "unit"));
            Assert.AreEqual(105f, PriceRules.BuyRate(105f, 1.0), 1e-4);
            Assert.AreEqual(95f, PriceRules.SellRate(95f, 1.0), 1e-4);
        }

        [TestMethod, Description("Providers: asked with the town and the buyer, multiplied; the buy rate x m, the sell rate / m")]
        public void Providers()
        {
            string seenTown = null, seenBuyer = null;
            PriceRules.Register("t1", (t, b) => { seenTown = t; seenBuyer = b; return 1.2; });
            PriceRules.Register("t2", (t, b) => 0.9);
            var m = PriceRules.Of("town1", "buyer1");
            Assert.AreEqual("town1", seenTown);
            Assert.AreEqual("buyer1", seenBuyer);
            Assert.AreEqual(1.08, m, 1e-9);
            Assert.AreEqual(108f, PriceRules.BuyRate(100f, m), 1e-3);
            Assert.AreEqual(100f, PriceRules.SellRate(108f, m), 1e-3);
            // registering again replaces, null removes
            PriceRules.Register("t2", (t, b) => 1.0);
            Assert.AreEqual(1.2, PriceRules.Of("town1", "buyer1"), 1e-9);
            PriceRules.Register("t1", null);
            Assert.AreEqual(1.0, PriceRules.Of("town1", "buyer1"), 1e-9);
        }

        [TestMethod, Description("0, negative, infinite or a throwing provider: unchanged; the total cut to 0.5..2")]
        public void Limits()
        {
            Assert.AreEqual(1.0, PriceRules.Combine(new[] { 0.0, -1.0, double.PositiveInfinity, double.NaN }));
            Assert.AreEqual(PriceRules.MAX_MULTIPLIER, PriceRules.Combine(new[] { 3.0 }));
            Assert.AreEqual(PriceRules.MIN_MULTIPLIER, PriceRules.Combine(new[] { 0.1 }));
            PriceRules.Register("t1", (t, b) => throw new InvalidOperationException());
            PriceRules.Register("t2", (t, b) => 1.1);
            Assert.AreEqual(1.1, PriceRules.Of("town", "unit"), 1e-9);
            Assert.IsFalse(PriceRules.Register(null, (t, b) => 1.0));
        }
    }
}
