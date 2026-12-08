using System;
using System.Collections.Generic;
using System.Linq;
using static MOD_nE7UL2.Helper.SummonRules;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The units a battle is fought around (6.6.0), pure (unit tests): their stats are a share of the mean of who they
    /// face, not of an owner and not the growth of the monsters.
    /// - The sect guardian: the mean of the NPCs of the realm of the sect war x SectGuardian.
    /// - The venerable tortoise: the mean of the monsters of its battle x Tortoise (set again as each one enters).
    /// The shares are those of monst_stronger_configs.json.
    /// </summary>
    public static class AnchorRules
    {
        public const string ATK = "Atk", DEF = "Def", MHP = "MHp", BAS = "Bas";

        /// <summary>The default SectGuardian: the cultivators of a sect war gang up on it.</summary>
        public static Dictionary<string, double> DefaultSectGuardian() => new Dictionary<string, double> { [ATK] = 1.5, [DEF] = 2.0, [MHP] = 30.0, [BAS] = 1.2 };

        /// <summary>The default Tortoise: the monsters keep coming at it, it barely fights back.</summary>
        public static Dictionary<string, double> DefaultTortoise() => new Dictionary<string, double> { [ATK] = 0.5, [DEF] = 1.0, [MHP] = 40.0, [BAS] = 1.0 };

        /// <summary>The mean of some units (zero for none).</summary>
        public static Power Mean(IEnumerable<Power> units)
        {
            var l = units?.ToList() ?? new List<Power>();
            return l.Count == 0 ? new Power(0, 0, 0) : new Power(l.Average(x => x.Atk), l.Average(x => x.Def), l.Average(x => x.Hp));
        }

        /// <summary>The stats of an anchor: the mean x the shares (a share left out: 1; a broken one: 0).</summary>
        public static Power Of(Power mean, Dictionary<string, double> shares) =>
            mean.Times(Valid(Share(shares, ATK, 1)), Valid(Share(shares, DEF, 1)), Valid(Share(shares, MHP, 1)));

        /// <summary>A basis of an anchor: the mean basis x the share of the basis.</summary>
        public static double Basis(double meanBasis, Dictionary<string, double> shares) => meanBasis * Valid(Share(shares, BAS, 1));

        private static double Valid(double v) => v > 0 && !double.IsNaN(v) && !double.IsInfinity(v) ? v : 0;
    }
}
