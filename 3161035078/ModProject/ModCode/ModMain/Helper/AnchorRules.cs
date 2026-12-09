using System;
using System.Collections.Generic;
using static MOD_nE7UL2.Helper.SummonRules;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The sect guardian and the venerable tortoise (6.6.0), pure part (unit tests): their stats are a share of the boss of
    /// their realm (the area boss of the game at the level realm x 5, grown like every monster), not an owner's.
    /// Mostly more HP: a higher defense than the boss would bring the hits of the cultivators down to nothing.
    /// - The sect guardian: SectGuardian x the boss (default: twice its HP).
    /// - The venerable tortoise: Tortoise x the boss (default: as tough as it; its battle sends the monsters a few at a time,
    ///   so they cannot be its measure).
    /// The shares are those of monst_stronger_configs.json.
    /// </summary>
    public static class AnchorRules
    {
        public const string ATK = "Atk", DEF = "Def", MHP = "MHp", BAS = "Bas";

        /// <summary>The area bosses of the game by realm (1..10: the lairs of the world map, a region every two realms).</summary>
        public static readonly int[] REFERENCE_BOSS = { 101171, 101171, 103171, 103171, 105171, 105171, 107171, 107171, 109172, 109172 };

        /// <summary>The level of the game of a monster of a realm (BattleUnitLevel: 5 levels a realm).</summary>
        public const int LEVELS_A_REALM = 5;

        /// <summary>The area boss of a realm (clamped to 1..10).</summary>
        public static int ReferenceBossId(int grade) => REFERENCE_BOSS[Math.Max(1, Math.Min(REFERENCE_BOSS.Length, grade)) - 1];

        /// <summary>Its level of the game.</summary>
        public static int ReferenceLevel(int grade) => Math.Max(1, Math.Min(REFERENCE_BOSS.Length, grade)) * LEVELS_A_REALM;

        /// <summary>The default SectGuardian: twice the HP of the boss of its realm.</summary>
        public static Dictionary<string, double> DefaultSectGuardian() => new Dictionary<string, double> { [ATK] = 1.0, [DEF] = 1.0, [MHP] = 2.0, [BAS] = 1.0 };

        /// <summary>The default Tortoise: as tough as the boss of its realm.</summary>
        public static Dictionary<string, double> DefaultTortoise() => new Dictionary<string, double> { [ATK] = 1.0, [DEF] = 1.0, [MHP] = 1.0, [BAS] = 1.0 };

        /// <summary>The stats of a guardian / tortoise: the boss x the shares (a share left out: 1; a broken one: 0).</summary>
        public static Power Of(Power boss, Dictionary<string, double> shares) =>
            boss.Times(Valid(Share(shares, ATK, 1)), Valid(Share(shares, DEF, 1)), Valid(Share(shares, MHP, 1)));

        /// <summary>A basis: the boss's x the share of the basis.</summary>
        public static double Basis(double bossBasis, Dictionary<string, double> shares) => bossBasis * Valid(Share(shares, BAS, 1));

        private static double Valid(double v) => v > 0 && !double.IsNaN(v) && !double.IsInfinity(v) ? v : 0;
    }
}
