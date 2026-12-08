using System;
using System.Collections.Generic;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The balance of the monsters (6.6.0, pure part: unit tests; the process: docs/Taoist/10-Balance.md). The standard
    /// attacker (three bare NPCs of the realm at p40 of the attack, their average) brings a common monster down in 5 / 10 /
    /// 20 / 32 / 45 hits at the realm 1 by difficulty 1-5 at the S&amp;M Level 2 (BalanceTargets), each realm after it 20 %
    /// to 40 % more; an elite, a boss, a sect guardian a ratio of it (BalanceRatio); a venerable tortoise by the hits of the
    /// monsters on it; a common monster brings the standard down in 30 / 25 / 20 / 10 / 5 hits at the realm 1, an elite in half, a boss in a
    /// fifth, 10 % to 20 % more a realm (BalanceTargetsOut).
    /// Every monster keeps its own stats (those of the base game): its max HP and its attack are multiplied, after its
    /// growths, by a formula of its kind: A x Q ^ (grade - 1) x D[difficulty] (A the realm 1, Q a realm, D the difficulty:
    /// target ratio and growth). The parameters are measured (scripts/game/calibrate-balance.py), not modelled.
    /// </summary>
    public static class HpCalibration
    {
        public const string COMMON = "Common", ELITE = "Elite", BOSS = "BOSS", TORTOISE = "Tortoise", GUARDIAN = "Guardian";
        public const double MIN = 0.0001, MAX = 10000;

        /// <summary>A multiplier by grade and difficulty: A x Q ^ (grade - 1) x D[difficulty - 1].</summary>
        public class Formula
        {
            /// <summary>The multiplier at the realm 1, difficulty 2.</summary>
            public double A { get; set; } = 1;
            /// <summary>The multiplier of a realm over the one before.</summary>
            public double Q { get; set; } = 1;
            /// <summary>The factor of each difficulty 1-5 (1 at the difficulty 2, the base cell).</summary>
            public double[] D { get; set; } = { 1, 1, 1, 1, 1 };
        }

        /// <summary>The default targets (hits by difficulty 1-5) and ratios: the same as monst_stronger_configs.json.</summary>
        public static Dictionary<string, double[]> DefaultTargets() => new Dictionary<string, double[]>
        {
            // a common monster: 5, 10, 20, 32, 45 hits at the realm 1
            [COMMON] = new[] { 5d, 10d, 20d, 32d, 45d },
            // the hits of the monsters on a venerable tortoise (the spirit lock: the monsters keep coming at it)
            [TORTOISE] = new[] { 500d, 300d, 200d, 120d, 60d },
        };

        /// <summary>The hits a monster should need to bring the standard cultivator down, by difficulty 1-5 (the S&amp;M Level 2).</summary>
        public static Dictionary<string, double[]> DefaultTargetsOut() => new Dictionary<string, double[]>
        {
            [COMMON] = new[] { 30d, 25d, 20d, 10d, 5d },
            // an elite in half the hits of a common monster, a boss in a fifth (each realm after the first: 10 % to 20 % more, scripts/game/calibrate-balance.py)
            [ELITE] = new[] { 15d, 12.5, 10d, 5d, 2.5 },
            [BOSS] = new[] { 6d, 5d, 4d, 2d, 1d },
        };

        /// <summary>The hits of an elite, a boss, a sect guardian: this many times those of a common monster.</summary>
        public static Dictionary<string, double> DefaultRatio() => new Dictionary<string, double>
        {
            [ELITE] = 4,
            [BOSS] = 15,
            // the guardian of a sect: twice a boss (the cultivators of a sect war gang up on it)
            [GUARDIAN] = 30,
        };

        /// <summary>The target hits of a kind at a difficulty (1-5); 0: no target.</summary>
        public static double Target(Dictionary<string, double[]> targets, Dictionary<string, double> ratio, string kind, int gameLvl)
        {
            if (targets == null || kind == null) return 0;
            if (targets.TryGetValue(kind, out var t)) return At(t, gameLvl);
            if (ratio != null && ratio.TryGetValue(kind, out var r) && targets.TryGetValue(COMMON, out var c)) return At(c, gameLvl) * r;
            return 0;
        }

        /// <summary>The value of a formula at a difficulty (1-5) and a grade (1-10): 0 when it is missing or broken.</summary>
        public static double Value(Formula f, int gameLvl, int grade)
        {
            if (f == null) return 0;
            var d = At(f.D, gameLvl);
            var v = f.A * Math.Pow(f.Q, Math.Max(1, Math.Min(10, grade)) - 1) * (d > 0 ? d : 1);
            return v > 0 && !double.IsNaN(v) && !double.IsInfinity(v) ? v : 0;
        }

        /// <summary>The multiplier of a kind (formulas by kind): 1 when the kind has none, within [MIN, MAX] (a broken
        /// formula only: no limit of the balance).</summary>
        public static double Multiplier(Dictionary<string, Formula> formulas, string kind, int gameLvl, int grade)
        {
            if (formulas == null || kind == null || !formulas.TryGetValue(kind, out var f)) return 1;
            var v = Value(f, gameLvl, grade);
            if (v <= 0) return 1;
            return Math.Max(MIN, Math.Min(MAX, v));
        }

        private static double At(double[] a, int oneBased) => a == null || a.Length == 0 ? 0 : a[Math.Max(0, Math.Min(a.Length - 1, oneBased - 1))];
    }
}
