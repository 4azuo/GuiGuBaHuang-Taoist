using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;

namespace UnitTests.Taoist
{
    /// <summary>
    /// The balance of the monsters (6.6.0, HpCalibration): the hits to bring a monster down set by the game difficulty,
    /// the multipliers of HP and attack a formula by kind (A x Q ^ (grade - 1) x D[difficulty]) measured by the balance runs.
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

        [TestMethod, Description("Formula: A x Q ^ (grade - 1) x D[difficulty]; 1 for a kind without one; a tortoise as any kind; within [MIN, MAX]")]
        public void Formula()
        {
            var f = new Dictionary<string, HpCalibration.Formula>
            {
                [HpCalibration.COMMON] = new HpCalibration.Formula { A = 2, Q = 1.5, D = new[] { 0.5, 1, 2, 3, 4 } },
                [HpCalibration.TORTOISE] = new HpCalibration.Formula { A = 0.5, Q = 2, D = new[] { 1d, 1, 1, 1, 1 } },
            };
            Assert.AreEqual(1, HpCalibration.Multiplier(null, HpCalibration.COMMON, 2, 1));
            Assert.AreEqual(1, HpCalibration.Multiplier(f, HpCalibration.ELITE, 2, 1), "a kind without a formula");
            Assert.AreEqual(2, HpCalibration.Multiplier(f, HpCalibration.COMMON, 2, 1), 1e-9, "A at the realm 1, difficulty 2");
            Assert.AreEqual(2 * 1.5 * 1.5, HpCalibration.Multiplier(f, HpCalibration.COMMON, 2, 3), 1e-9, "Q a realm");
            Assert.AreEqual(2 * 4, HpCalibration.Multiplier(f, HpCalibration.COMMON, 5, 1), 1e-9, "D of the difficulty");
            Assert.AreEqual(2 * 4, HpCalibration.Multiplier(f, HpCalibration.COMMON, 9, 1), 1e-9, "past difficulty 5: the last");
            Assert.AreEqual(2 * System.Math.Pow(1.5, 9), HpCalibration.Multiplier(f, HpCalibration.COMMON, 2, 12), 1e-9, "past grade 10: the grade 10");
            Assert.AreEqual(0.5, HpCalibration.Multiplier(f, HpCalibration.TORTOISE, 2, 1), 1e-9);
            Assert.AreEqual(2, HpCalibration.Multiplier(f, HpCalibration.TORTOISE, 2, 3), 1e-9, "a tortoise: no limit (above 1)");
            Assert.AreEqual(0, HpCalibration.Value(null, 2, 1), "no formula: 0 (the guardian keeps the HP of the summon balance)");
            Assert.AreEqual(HpCalibration.MAX, HpCalibration.Multiplier(new Dictionary<string, HpCalibration.Formula> { [HpCalibration.BOSS] = new HpCalibration.Formula { A = 1e9 } }, HpCalibration.BOSS, 2, 1));
        }
    }
}
