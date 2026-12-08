using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;

namespace UnitTests.Taoist
{
    /// <summary>
    /// The yardstick of the balance measure (6.6.0, HpCalibration): the hits to bring a monster down by game difficulty.
    /// </summary>
    [TestClass]
    public class HpCalibrationTests
    {
        [TestMethod, Description("Targets: a common monster 5 / 10 / 20 / 32 / 45 hits by difficulty, an elite x4, a boss x15, a sect guardian x30, the tortoise 500 .. 60")]
        public void Targets()
        {
            var t = HpCalibration.DefaultTargets();
            var r = HpCalibration.DefaultRatio();
            Assert.AreEqual(5, HpCalibration.Target(t, r, HpCalibration.COMMON, 1));
            Assert.AreEqual(45, HpCalibration.Target(t, r, HpCalibration.COMMON, 5));
            Assert.AreEqual(40, HpCalibration.Target(t, r, HpCalibration.ELITE, 2), "an elite: 4 x 10");
            Assert.AreEqual(150, HpCalibration.Target(t, r, HpCalibration.BOSS, 2), "a boss: 15 x 10");
            Assert.AreEqual(300, HpCalibration.Target(t, r, HpCalibration.GUARDIAN, 2), "a sect guardian: 30 x 10");
            Assert.AreEqual(5, HpCalibration.Target(HpCalibration.DefaultTargetsOut(), null, HpCalibration.COMMON, 5), "a common monster on the standard cultivator: 5 hits at difficulty 5");
            Assert.AreEqual(300, HpCalibration.Target(t, r, HpCalibration.TORTOISE, 2));
            Assert.AreEqual(60, HpCalibration.Target(t, r, HpCalibration.TORTOISE, 9), "past difficulty 5: the last");
            Assert.AreEqual(0, HpCalibration.Target(t, r, "NPC", 2), "no target");
            for (var d = 2; d <= 5; d++)
                Assert.IsTrue(HpCalibration.Target(t, r, HpCalibration.COMMON, d) > HpCalibration.Target(t, r, HpCalibration.COMMON, d - 1), "harder: more hits");
        }
    }
}
