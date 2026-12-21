using MOD_nE7UL2.Enum;
using ModLib.Enum;
using MOD_nE7UL2.Helper;
using ModLib.Helper;
using ModLib.Mod;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using static MOD_nE7UL2.Helper.SummonRules;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The summons (6.6.0, one rule for every source: "a summon = its owner x a share"). The owner already carries every
    /// scaling (difficulty, time, area, S&amp;M, the stats of Dao of Creation / Myriad Races / constitutions of a
    /// cultivator): the summons no longer take the growth of the monsters on top of it (before, a summon that copies
    /// its owner was grown a second time and took the player's stats: up to ~10 times its owner).
    /// - Pet (the player's devil demon pet): its stats + a share of the player's (PlayerAffectSummon) x the SummonPower.
    /// - Inherited (a summon of the game that copies its owner, inheritAttr of BattleHaloSummon: artifacts, skills, most
    ///   boss summons): the game's copy x the owner's SummonPower, capped by the owner.
    /// - Minion (a summon of the game with its own stats): the owner x SummonBalance["Minion"] x SummonPower, capped.
    /// - Doc (a summon of a forged art of Dao of Creation, DocApi.IsSummoning): left to Dao of Creation (its shares of the caster).
    /// The sect guardian is not a summon (MonstStrongerEvent.Anchors.cs).
    /// Player and NPC owners alike. LegacySummons (TB-24 only) puts the rules of 6.5 back to compare them.
    /// </summary>
    public partial class MonstStrongerEvent
    {
        /// <summary>Tests only (TB-24): the summons as before 6.6.0 (the growth of the monsters and the player's stats on every summon).</summary>
        [JsonIgnore]
        public static bool LegacySummons { get; set; }

        /// <summary>A summon met (TB-24 reads them while SummonLog is not null).</summary>
        public class SummonRecord
        {
            public string Kind, Owner, Name;
            public int Grade;
            public long OwnerAtk, OwnerDef, OwnerHp, BeforeAtk, BeforeDef, BeforeHp, AfterAtk, AfterDef, AfterHp;
            /// <summary>A summon of a monster (its max HP at most BaseHp x the difficulty) and its config max HP.</summary>
            public bool MonsterOwner;
            public long BaseHp;
            public UnitCtrlBase Unit;
            /// <summary>The state of the DynInts of the game (attack, defense, max HP) as entered and as set: what makes the
            /// value differ from the base (a locked value, a scale, rates, a fixed offset).</summary>
            public string Diag;
        }

        /// <summary>A DynInt as the game keeps it (TB-24 evidence).</summary>
        public static string DynState(DynInt d)
        {
            if (d == null) return "null";
            try { return $"base {d.baseValue} value {d.value} lock {d.lockValue} last {d.lastValue} scale {d.scaleGetValue} change {d.changeRate:0.###} eff {d.effectiveRate:0.###} fix {d.offestFixValue} min {d.minValue} max {d.maxValue}"; }
            catch (Exception ex) { return ex.Message; }
        }

        [JsonIgnore]
        public static List<SummonRecord> SummonLog { get; set; }

        /// <summary>The rule (SummonRules.Scale) with the shares of the config.</summary>
        public static Power Scale(SummonKind kind, Power self, Power owner, double summonPower) =>
            SummonRules.Scale(kind, self, owner, summonPower, Configs.SummonBalance, Configs.PlayerAffectSummon);

        /// <summary>
        /// What a pet (devil demon) of the player gets from the player when it enters a battle (the rule Pet of Scale on a
        /// pet of no stats): the player's attack, defense and max HP x PlayerAffectSummon x (1 + SummonPower). Shown in the
        /// window of the imps (PotmonStatePatches); the stats of the battle may differ a little (its buffs).
        /// </summary>
        public static Power PetBonusOf(WorldUnitBase player)
        {
            if (player == null) return new Power(0, 0, 0);
            var owner = new Power(player.GetDynProperty(UnitDynPropertyEnum.Attack).value, player.GetDynProperty(UnitDynPropertyEnum.Defense).value, player.GetDynProperty(UnitDynPropertyEnum.HpMax).value);
            return Scale(SummonKind.Pet, new Power(0, 0, 0), owner, StatBonus.Plus(player, AdjTypeEnum.SummonPower) / 100d);
        }

        /// <summary>What kind of summon a unit entering the battle is (None: a plain monster).</summary>
        public static SummonKind KindOf(UnitCtrlBase e)
        {
            if (e == null) return SummonKind.None;
            if (e.IsPotmon()) return SummonKind.Pet;
            if (DocBridge.IsSummoning) return SummonKind.Doc;
            if (e.monstSummon != null) return Inherits(e) ? SummonKind.Inherited : SummonKind.Minion;
            return SummonKind.None;
        }

        /// <summary>A devil demon that is not the player's: an enemy of the player (an imp of a quest's duel).</summary>
        public static bool IsForeignPotmon(UnitCtrlBase e)
        {
            try { return e != null && e.IsPotmon() && !e.IsPlayer() && e.IsEnemy(UnitType.Player); }
            catch { return false; }
        }

        /// <summary>Does the summon copy its owner (inheritAttr of its BattleHaloSummon)? Without its config: when its attack
        /// is already near its owner's (the game copied it).</summary>
        public static bool Inherits(UnitCtrlBase e)
        {
            try
            {
                var attr = e.monstSummon?.halo?.TryCast<HaloSummon>()?.haloSummonConf?.inheritAttr;
                if (attr != null) return attr.Trim() != "0" && attr.Trim() != string.Empty;
            }
            catch (Exception) { }
            var owner = e.GetOriginSummoner();
            return owner?.data != null && e.data.attack.value >= owner.data.attack.value * 0.3;
        }

        public static DynInt[] Basis(UnitDataBase d) => new[] { d.basisBlade, d.basisEarth, d.basisFinger, d.basisFire, d.basisFist, d.basisFroze, d.basisPalm, d.basisSpear, d.basisSword, d.basisThunder, d.basisWind, d.basisWood };

        private static readonly UnitDynPropertyEnum[] BASIS_DYN =
        {
            UnitDynPropertyEnum.BasisBlade, UnitDynPropertyEnum.BasisEarth, UnitDynPropertyEnum.BasisFinger, UnitDynPropertyEnum.BasisFire,
            UnitDynPropertyEnum.BasisFist, UnitDynPropertyEnum.BasisFroze, UnitDynPropertyEnum.BasisPalm, UnitDynPropertyEnum.BasisSpear,
            UnitDynPropertyEnum.BasisSword, UnitDynPropertyEnum.BasisThunder, UnitDynPropertyEnum.BasisWind, UnitDynPropertyEnum.BasisWood,
        };

        // ------------------------------------------------------------------ the damage of the summons

        /// <summary>A summon of the battle: its kind, its owner, the owner's attack when it entered.</summary>
        private sealed class SummonOf { public SummonKind Kind; public UnitCtrlBase Owner; public double OwnerAtk; }

        private static readonly Dictionary<IntPtr, SummonOf> _summons = new Dictionary<IntPtr, SummonOf>();
        /// <summary>The raw hits of each unit of the battle (sum, count): the base of its summons' hits.</summary>
        private static readonly Dictionary<IntPtr, KeyValuePair<double, int>> _hits = new Dictionary<IntPtr, KeyValuePair<double, int>>();
        private static long _battleKey = -1;

        /// <summary>A new battle: the records of the last one dropped.</summary>
        private static void NewBattleIfNeeded()
        {
            var key = ModBattleEvent.SceneBattle == null ? -1 : ModBattleEvent.SceneBattle.Pointer.ToInt64();
            if (key == _battleKey) return;
            _battleKey = key;
            _summons.Clear();
            _hits.Clear();
            _hpGrowth.Clear();
            _hpBase.Clear();
            _atkMul.Clear();
            ClearAnchors();
        }

        /// <summary>The growth of the max HP of each monster of the battle (after / before its growths): read by the measure (TV-xx).</summary>
        private static readonly Dictionary<IntPtr, double> _hpGrowth = new Dictionary<IntPtr, double>();

        /// <summary>The max HP of each monster of the battle before its growths (its own, of the game's configs).</summary>
        private static readonly Dictionary<IntPtr, double> _hpBase = new Dictionary<IntPtr, double>();

        public static void RecordHpGrowth(UnitCtrlBase e, double growth, double hpBase)
        {
            if (e == null) return;
            NewBattleIfNeeded();
            _hpGrowth[e.Pointer] = growth;
            _hpBase[e.Pointer] = hpBase;
        }

        /// <summary>The growth of the max HP of a monster of the battle (NaN: not recorded).</summary>
        public static double HpGrowthOf(UnitCtrlBase e) => e != null && _hpGrowth.TryGetValue(e.Pointer, out var g) ? g : double.NaN;

        /// <summary>The multiplier of the attack of each monster of the battle (1 now: no formula): read by the measure.</summary>
        private static readonly Dictionary<IntPtr, double> _atkMul = new Dictionary<IntPtr, double>();

        public static void RecordAtkMultiplier(UnitCtrlBase e, double mul)
        {
            if (e == null) return;
            NewBattleIfNeeded();
            _atkMul[e.Pointer] = mul;
        }

        /// <summary>The multiplier of the attack of a monster of the battle (1: not recorded).</summary>
        public static double AtkMultiplierOf(UnitCtrlBase e) => e != null && _atkMul.TryGetValue(e.Pointer, out var m) ? m : 1;

        /// <summary>The max HP of a monster of the battle before its growths (NaN: not recorded).</summary>
        public static double HpBaseOf(UnitCtrlBase e) => e != null && _hpBase.TryGetValue(e.Pointer, out var b) ? b : double.NaN;

        /// <summary>A summon entered the battle (any kind, Dao of Creation's too).</summary>
        public static void RecordSummon(UnitCtrlBase e, SummonKind kind)
        {
            if (e == null || kind == SummonKind.None) return;
            NewBattleIfNeeded();
            UnitCtrlBase o = null; double atk = 0;
            try
            {
                o = kind == SummonKind.Pet ? ModBattleEvent.PlayerUnit : e.GetOriginSummoner();
                atk = o?.data?.attack.value ?? 0;
            }
            catch { }
            _summons[e.Pointer] = new SummonOf { Kind = kind, Owner = o, OwnerAtk = atk };
        }

        /// <summary>A summon of a known owner (tests: a monster made to stand for a summon).</summary>
        public static void RecordSummon(UnitCtrlBase e, SummonKind kind, UnitCtrlBase owner)
        {
            if (e == null || kind == SummonKind.None) return;
            NewBattleIfNeeded();
            _summons[e.Pointer] = new SummonOf { Kind = kind, Owner = owner, OwnerAtk = owner?.data?.attack.value ?? 0 };
        }

        /// <summary>The average raw hit of a unit in this battle, on any target (NaN: none yet): the base of its summons.</summary>
        public static double AvgHit(UnitCtrlBase u) => u != null && _hits.TryGetValue(u.Pointer, out var h) && h.Value > 0 ? h.Key / h.Value : double.NaN;

        /// <summary>A unit died: its records go (a new unit may take its place in memory).</summary>
        public static void ForgetUnit(UnitCtrlBase u)
        {
            if (u == null) return;
            _summons.Remove(u.Pointer);
            _hpGrowth.Remove(u.Pointer);
            _hpBase.Remove(u.Pointer);
            _atkMul.Remove(u.Pointer);
            _hits.Remove(u.Pointer);
        }

        /// <summary>
        /// The raw damage of a hit (BattleModifyEvent, before its pipeline): a summon's is kept between its share and twice its
        /// share of its owner's average hit (SummonBalance "Damage"); any other unit's is recorded as the base of its summons.
        /// </summary>
        public static int OnHitRaw(UnitCtrlBase attacker, int raw)
        {
            if (attacker == null || raw <= 0 || LegacySummons) return raw;
            NewBattleIfNeeded();
            if (_summons.TryGetValue(attacker.Pointer, out var s))
            {
                var avg = 0d;
                if (s.Owner != null && _hits.TryGetValue(s.Owner.Pointer, out var h) && h.Value > 0) avg = h.Key / h.Value;
                return ValueHelper.SafeAddInt(0, SummonRules.SummonHit(raw, avg, SummonRules.DamageShare(s.Kind, Configs.SummonBalance)));
            }
            _hits.TryGetValue(attacker.Pointer, out var r);
            _hits[attacker.Pointer] = new KeyValuePair<double, int>(r.Key + raw, r.Value + 1);
            return raw;
        }

        /// <summary>
        /// Sets a value of a summon so that the game shows the target. The DynInts of the monsters show their base times a
        /// factor (attack and defense x100, max HP x1; the base of the cultivators is shown as it is) and the factor read
        /// (scaleGetValue) was not always the one applied (TB-24: x10000 then): so the factor is measured (value / base),
        /// the base set, the value read again and the base corrected once.
        /// </summary>
        public static void Fit(DynInt d, double target, double factor = 0)
        {
            if (d == null) return;
            var k = factor > 0 ? factor : FactorOf(d);
            d.baseValue = Math.Max(0, ValueHelper.SafeAddInt(0, Math.Min(Math.Round(target / k), MaxBase(d))));
            var v = (double)d.value;
            if (d.baseValue > 0 && v > 0 && Math.Abs(v - target) > Math.Max(1, target * 0.02))
                d.baseValue = Math.Max(0, ValueHelper.SafeAddInt(0, Math.Round(d.baseValue * target / v)));
        }

        /// <summary>Attack, defense and max HP of a monster set to be shown as the power (the defense of base 0 takes the
        /// attack's factor); its HP full.</summary>
        public static void FitPower(UnitDataMonst m, Power p)
        {
            if (m == null) return;
            var kAtk = FactorOf(m.attack);
            Fit(m.attack, p.Atk, kAtk);
            Fit(m.defense, p.Def, m.defense.baseValue > 0 ? 0 : kAtk);
            Fit(m.maxHP, Math.Max(1, p.Hp));
        }

        /// <summary>
        /// The highest base of a DynInt whose shown value stays in the int range with room for the buffs of a battle (a
        /// monster shows its attack / defense as base x 100: a base above int.MaxValue / 100 came out negative): half of
        /// int.MaxValue / its scale.
        /// </summary>
        public static double MaxBase(DynInt d) => d == null ? int.MaxValue : int.MaxValue / 2d / Math.Max(1, d.scaleGetValue);

        /// <summary>Every stat of a monster kept inside MaxBase (the end of its growth: difficulty 5, S&amp;M Level 10, the
        /// boss rage of the game added).</summary>
        public static void ClampToIntRange(UnitDataMonst m)
        {
            if (m == null) return;
            foreach (var d in new[] { m.attack, m.defense, m.maxHP, m.moveSpeed }.Concat(Basis(m)))
            {
                if (d == null) continue;
                var max = MaxBase(d);
                if (d.baseValue > max) d.baseValue = (int)max;
                if (d.baseValue < 0) d.baseValue = (int)max;
            }
        }

        /// <summary>The factor of a DynInt: value / base (its scale when the base is 0).</summary>
        public static double FactorOf(DynInt d)
        {
            if (d == null) return 1;
            if (d.baseValue > 0 && d.value > 0) return (double)d.value / d.baseValue;
            return Math.Max(1, d.scaleGetValue);
        }

        /// <summary>The value a DynInt shows.</summary>
        public static double Shown(DynInt d) => d == null ? 0 : d.value;

        /// <summary>Sets a summon by the rule of its kind (OnBattleUnitInto, instead of the growth of the monsters).</summary>
        /// <summary>The basis of a summon: its share of its owner's (SummonBalance "Bas"); a pet: its own + its share of the
        /// player's (PlayerAffectSummon "Bas").</summary>
        public static void FitSummonBasis(UnitDataMonst m, SummonKind kind, long[] ownerBasis, double sp)
        {
            var bs = SummonRules.BasisShare(kind, Configs.SummonBalance);
            var basis = Basis(m);
            var petShare = SummonRules.Share(Configs.PlayerAffectSummon, "Bas", 0) * (1 + sp);
            for (var i = 0; i < basis.Length && i < ownerBasis.Length; i++)
            {
                if (bs > 0) Fit(basis[i], ownerBasis[i] * bs);
                else if (kind == SummonKind.Pet) Fit(basis[i], Shown(basis[i]) + ownerBasis[i] * petShare);
            }
        }

        /// <summary>Sets a summon by the rule of its kind. owner: its summoner (null: the one of the game,
        /// GetOriginSummoner; tests give one to a unit they made).</summary>
        public static void ApplySummon(UnitCtrlBase e, UnitDataMonst m, SummonKind kind, UnitCtrlBase owner = null)
        {
            var rec = SummonLog == null ? null : new SummonRecord { Kind = kind.ToString(), Unit = e, Name = m.unitAttrItem?.id.ToString(), Grade = m.grade.value, BeforeAtk = m.attack.value, BeforeDef = m.defense.value, BeforeHp = m.maxHP.value,
                Diag = $"entered: atk [{DynState(m.attack)}] def [{DynState(m.defense)}] hp [{DynState(m.maxHP)}]" };
            var self = new Power(Shown(m.attack), Shown(m.defense), Shown(m.maxHP));
            var o = owner ?? (kind == SummonKind.Pet ? ModBattleEvent.PlayerUnit : e.GetOriginSummoner());
            if (o?.data == null) return;
            var ownerP = new Power(o.data.attack.value, o.data.defense.value, o.data.maxHP.value);
            var ownerBasis = Basis(o.data).Select(x => (long)x.value).ToArray();
            var ow = o.IsWorldUnit() ? o.GetWorldUnit() : null;
            var sp = ow != null ? StatBonus.Plus(ow, AdjTypeEnum.SummonPower) / 100d : 0d;
            if (rec != null) { rec.Owner = ow?.GetName() ?? o.data?.TryCast<UnitDataMonst>()?.unitAttrItem?.id.ToString(); rec.MonsterOwner = ow == null; rec.BaseHp = m.maxHP.baseValue; }
            var p = Scale(kind, self, ownerP, sp);
            // a summon of a monster (not of a cultivator, nor a pet / Dao of Creation): at most its own config max HP x
            // the difficulty (its owner's HP holds the HP from the player's attack)
            if (ow == null && (kind == SummonKind.Minion || kind == SummonKind.Inherited))
                p.Hp = SummonRules.MonsterSummonHp(p.Hp, m.maxHP.baseValue, GameHelper.GetGameLevel().Parse<int>());
            FitPower(m, p);
            FitSummonBasis(m, kind, ownerBasis, sp);
            if (rec != null)
            {
                rec.OwnerAtk = (long)ownerP.Atk; rec.OwnerDef = (long)ownerP.Def; rec.OwnerHp = (long)ownerP.Hp;
                rec.AfterAtk = m.attack.value; rec.AfterDef = m.defense.value; rec.AfterHp = m.maxHP.value;
                rec.Diag += $" | set: atk [{DynState(m.attack)}] def [{DynState(m.defense)}] hp [{DynState(m.maxHP)}]";
                SummonLog.Add(rec);
            }
        }
    }
}
