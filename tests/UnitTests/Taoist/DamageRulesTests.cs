using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;

namespace UnitTests.Taoist
{
    /// <summary>
    /// The defensive steps of the damage pipeline (6.6.0, DamageRules): a share of the hit, never an amount (the amounts of
    /// before brought every hit on a high monster down to the minimum damage: TV-xx balance reports).
    /// </summary>
    [TestClass]
    public class DamageRulesTests
    {
        [TestMethod, Description("Basis defense: 0 without basis, half of the max at BASIS_HALF, below the max however high")]
        public void Basis_Share()
        {
            Assert.AreEqual(0, DamageRules.BasisDefShare(0), 1e-9);
            Assert.AreEqual(DamageRules.BASIS_DEF_MAX / 2, DamageRules.BasisDefShare(DamageRules.BASIS_HALF), 1e-9);
            Assert.IsTrue(DamageRules.BasisDefShare(1e9) < DamageRules.BASIS_DEF_MAX);
            Assert.IsTrue(DamageRules.BasisDefShare(1300) > DamageRules.BasisDefShare(150), "an elite's basis blocks more than a cultivator's");
            Assert.AreEqual(250, DamageRules.BasisDefBlocked(1000, DamageRules.BASIS_HALF), "1000 at the half basis: -250");
            Assert.IsTrue(DamageRules.BasisDefBlocked(5000, 1e9) <= 2500, "never more than half of the hit");
        }

        [TestMethod, Description("Block: half of the hit + the bonus of the refines, at most 90 % of the hit")]
        public void Block_Share()
        {
            Assert.AreEqual(500, DamageRules.Blocked(1000, 0));
            Assert.AreEqual(700, DamageRules.Blocked(1000, 200));
            Assert.AreEqual(900, DamageRules.Blocked(1000, 1e9), "at most 90 %");
            Assert.AreEqual(0, DamageRules.Blocked(0, 100));
        }
    }
}
