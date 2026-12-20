using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Mod;
using System;

namespace UnitTests.Taoist
{
    /// <summary>
    /// The commissions window (6.6.7, MissionDeclareEvent.Window): the chance an order of the bounty board arrives whole
    /// from now. The window itself: TI-16.
    /// </summary>
    [TestClass]
    public class CommissionTests
    {
        [TestMethod, Description("ChanceLeft: the chance a month to the power of the months left - 1 (the last month always succeeds)")]
        public void ChanceLeft_Formula()
        {
            Assert.AreEqual(1.0, MissionDeclareEvent.ChanceLeft(96f, 1), 1e-9, "the last month: sure");
            Assert.AreEqual(Math.Pow(0.96, 14), MissionDeclareEvent.ChanceLeft(96f, 15), 1e-9, "15 months at 96 %");
            Assert.AreEqual(1.0, MissionDeclareEvent.ChanceLeft(120f, 5), 1e-9, "a rate over 100 % (Luck): capped");
            Assert.AreEqual(0.0, MissionDeclareEvent.ChanceLeft(0f, 3), 1e-9, "no chance");
        }
    }
}
