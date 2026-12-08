using System;
using System.Collections.Generic;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The rule of the summons (6.6.0, "a summon = its owner x a share"), pure (no type of the game: unit tests): what
    /// stats a summon of each kind gets from its owner. Applied by MonstStrongerEvent (MonstStrongerEvent.Summons.cs);
    /// the shares are SummonBalance / PlayerAffectSummon of monst_stronger_configs.json.
    /// </summary>
    public static class SummonRules
    {
        public enum SummonKind { None, Pet, Inherited, Minion, Doc, Guardian }

        /// <summary>Attack, defense, max HP of a unit.</summary>
        public struct Power
        {
            public double Atk, Def, Hp;
            public Power(double atk, double def, double hp) { Atk = atk; Def = def; Hp = hp; }
            public Power Times(double a, double d, double h) => new Power(Atk * a, Def * d, Hp * h);
            public override string ToString() => $"{Atk:0}/{Def:0}/{Hp:0}";
        }

        /// <summary>The default SummonBalance: Minion and Guardian shares of their owner, Cap of the summons of the game.</summary>
        public static Dictionary<string, Dictionary<string, double>> DefaultBalance() => new Dictionary<string, Dictionary<string, double>>
        {
            ["Minion"] = new Dictionary<string, double> { ["Atk"] = 0.25, ["Def"] = 0.5, ["MHp"] = 0.3, ["Bas"] = 0.5 },
            ["Guardian"] = new Dictionary<string, double> { ["Atk"] = 0.6, ["Def"] = 0.8, ["MHp"] = 1.5, ["Bas"] = 0.8 },
            ["Cap"] = new Dictionary<string, double> { ["Atk"] = 1.0, ["Def"] = 1.0, ["MHp"] = 1.5 },
            // a hit of a summon: at least this share of its owner's average hit in the battle (the skills of a monster
            // body hit far below a cultivator's techniques: a copy with its owner's attack hit 1-13 % of it, TB-24)
            ["Damage"] = new Dictionary<string, double> { ["Inherited"] = 0.5, ["Minion"] = 0.3, ["Pet"] = 0.3, ["Guardian"] = 0.6, ["Doc"] = 0.3 },
        };

        /// <summary>The share of its owner's average hit a summon of this kind hits at least (0: none).</summary>
        public static double DamageShare(SummonKind kind, Dictionary<string, Dictionary<string, double>> balance) =>
            kind == SummonKind.None ? 0 : Math.Max(0, Share(Of(balance, "Damage"), kind.ToString(), 0));

        /// <summary>How far above its share a summon may hit (x the share): the skills of a monster body hit up to 6x its
        /// owner with the same attack (TB-25).</summary>
        public const double DAMAGE_SPREAD = 2.0;

        /// <summary>The raw damage of a hit of a summon: between share and share x DAMAGE_SPREAD of its owner's average hit
        /// in the battle; unchanged while its owner has not hit yet (its attack is far above its hits: a floor on it made
        /// every summon hit hard at the start).</summary>
        public static double SummonHit(double raw, double ownerAvgHit, double share)
        {
            if (share <= 0 || !(ownerAvgHit > 0)) return raw;
            var lo = ownerAvgHit * share;
            return Math.Min(Math.Max(raw, lo), lo * DAMAGE_SPREAD);
        }

        /// <summary>The default PlayerAffectSummon: the pet's share of the player's stats.</summary>
        public static Dictionary<string, double> DefaultPlayerAffect() => new Dictionary<string, double> { ["Atk"] = 0.05, ["Def"] = 0.01, ["MHp"] = 0.10, ["Bas"] = 0.01 };

        public static double Share(Dictionary<string, double> d, string k, double def) => d != null && d.TryGetValue(k, out var v) ? v : def;

        private static Dictionary<string, double> Of(Dictionary<string, Dictionary<string, double>> b, string k) => b != null && b.TryGetValue(k, out var d) ? d : null;

        /// <summary>
        /// The stats of a summon: self = its stats when it enters the battle, owner = its owner's, summonPower = the
        /// owner's SummonPower (0.1 = +10 %).
        /// - Pet: its stats + the player's x PlayerAffectSummon x SummonPower.
        /// - Inherited (a copy of its owner by the game): the copy x SummonPower, capped.
        /// - Minion (own stats): the owner x Minion x SummonPower, capped.
        /// - Guardian: the owner (the strongest of the sect) x Guardian.
        /// - Doc, None: unchanged (Dao of Creation sets its summons; a plain monster is not a summon).
        /// Cap: never above Cap x the owner.
        /// </summary>
        public static Power Scale(SummonKind kind, Power self, Power owner, double summonPower,
            Dictionary<string, Dictionary<string, double>> balance, Dictionary<string, double> playerAffect)
        {
            var sp = 1d + Math.Max(0d, summonPower);
            Power r;
            switch (kind)
            {
                case SummonKind.Pet:
                    return new Power(self.Atk + owner.Atk * Share(playerAffect, "Atk", 0) * sp, self.Def + owner.Def * Share(playerAffect, "Def", 0) * sp, self.Hp + owner.Hp * Share(playerAffect, "MHp", 0) * sp);
                case SummonKind.Inherited:
                    r = self.Times(sp, sp, sp);
                    break;
                case SummonKind.Minion:
                    var m = Of(balance, "Minion");
                    r = owner.Times(Share(m, "Atk", 0.25) * sp, Share(m, "Def", 0.5) * sp, Share(m, "MHp", 0.3) * sp);
                    break;
                case SummonKind.Guardian:
                    var gd = Of(balance, "Guardian");
                    return owner.Times(Share(gd, "Atk", 0.6), Share(gd, "Def", 0.8), Share(gd, "MHp", 1.5));
                default:
                    return self;
            }
            var cap = Of(balance, "Cap");
            return new Power(CapOf(r.Atk, owner.Atk, Share(cap, "Atk", 1)), CapOf(r.Def, owner.Def, Share(cap, "Def", 1)), CapOf(r.Hp, owner.Hp, Share(cap, "MHp", 1.5)));
        }

        /// <summary>v at most cap x owner (unchanged without an owner).</summary>
        public static double CapOf(double v, double owner, double cap) => owner <= 0 || cap <= 0 ? v : Math.Min(v, owner * cap);

        /// <summary>The share of its owner's basis a summon gets (Minion, Guardian; 0: the others keep theirs).</summary>
        public static double BasisShare(SummonKind kind, Dictionary<string, Dictionary<string, double>> balance)
        {
            var key = kind == SummonKind.Minion ? "Minion" : kind == SummonKind.Guardian ? "Guardian" : null;
            return key == null ? 0 : Share(Of(balance, key), "Bas", 0.5);
        }
    }
}
