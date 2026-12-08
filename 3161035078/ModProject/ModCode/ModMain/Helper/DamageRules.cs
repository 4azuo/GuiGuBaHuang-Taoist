using System;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The defensive steps of the damage pipeline (BattleModifyEvent, 6.6.0), pure part (unit tests). Both take a share of
    /// the hit, never an amount: the game has already applied the defense of the target to the hit, and the amounts of
    /// before (defense x basis / 400; the whole defense on a block) grew with the square of the realm, so that at the high
    /// realms every hit on a monster, an elite or a boss came down to the minimum damage (TV-xx balance reports).
    /// </summary>
    public static class DamageRules
    {
        /// <summary>The most of a hit the basis of the target takes (a basis far above BASIS_HALF).</summary>
        public const double BASIS_DEF_MAX = 0.5;
        /// <summary>The basis that takes half of BASIS_DEF_MAX (a cultivator of realm 5 has ~150, an elite of realm 5 ~1300).</summary>
        public const double BASIS_HALF = 500;
        /// <summary>The share of a hit a block takes.</summary>
        public const double BLOCK_SHARE = 0.5;
        /// <summary>The most of a hit a block takes with its bonus (refines of the equipment: BlockDmg).</summary>
        public const double BLOCK_MAX = 0.9;

        /// <summary>The share of a hit the basis of the target (of the type of the hit) takes: 0 .. BASIS_DEF_MAX.</summary>
        public static double BasisDefShare(double basis) => basis <= 0 ? 0 : BASIS_DEF_MAX * basis / (basis + BASIS_HALF);

        /// <summary>The damage the basis of the target takes from a hit.</summary>
        public static int BasisDefBlocked(int dmg, double basis) => dmg <= 0 ? 0 : (int)Math.Round(dmg * BasisDefShare(basis));

        /// <summary>The damage a block takes: BLOCK_SHARE of the hit + its bonus, at most BLOCK_MAX of the hit.</summary>
        public static int Blocked(int dmg, double bonus) => dmg <= 0 ? 0 : (int)Math.Round(Math.Min(dmg * BLOCK_MAX, dmg * BLOCK_SHARE + Math.Max(0, bonus)));
    }
}
