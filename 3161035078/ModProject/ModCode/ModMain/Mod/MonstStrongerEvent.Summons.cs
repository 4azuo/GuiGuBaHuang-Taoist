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
    /// - Guardian (the guardian of a sect, 9371): the strongest cultivator of the sect x SummonBalance["Guardian"].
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
            public UnitCtrlBase Unit;
        }

        [JsonIgnore]
        public static List<SummonRecord> SummonLog { get; set; }

        /// <summary>The rule (SummonRules.Scale) with the shares of the config.</summary>
        public static Power Scale(SummonKind kind, Power self, Power owner, double summonPower) =>
            SummonRules.Scale(kind, self, owner, summonPower, Configs.SummonBalance, Configs.PlayerAffectSummon);

        /// <summary>What kind of summon a unit entering the battle is (None: a plain monster).</summary>
        public static SummonKind KindOf(UnitCtrlBase e)
        {
            if (e == null) return SummonKind.None;
            if (e.IsPotmon()) return SummonKind.Pet;
            if (DocBridge.IsSummoning) return SummonKind.Doc;
            if (e.IsSectGuardian()) return SummonKind.Guardian;
            if (e.monstSummon != null) return Inherits(e) ? SummonKind.Inherited : SummonKind.Minion;
            return SummonKind.None;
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

        private static DynInt[] Basis(UnitDataBase d) => new[] { d.basisBlade, d.basisEarth, d.basisFinger, d.basisFire, d.basisFist, d.basisFroze, d.basisPalm, d.basisSpear, d.basisSword, d.basisThunder, d.basisWind, d.basisWood };

        private static readonly UnitDynPropertyEnum[] BASIS_DYN =
        {
            UnitDynPropertyEnum.BasisBlade, UnitDynPropertyEnum.BasisEarth, UnitDynPropertyEnum.BasisFinger, UnitDynPropertyEnum.BasisFire,
            UnitDynPropertyEnum.BasisFist, UnitDynPropertyEnum.BasisFroze, UnitDynPropertyEnum.BasisPalm, UnitDynPropertyEnum.BasisSpear,
            UnitDynPropertyEnum.BasisSword, UnitDynPropertyEnum.BasisThunder, UnitDynPropertyEnum.BasisWind, UnitDynPropertyEnum.BasisWood,
        };

        /// <summary>The strongest cultivator of the sect of the battle (the owner of its guardian).</summary>
        private static WorldUnitBase SectStrongest()
        {
            var school = g.world.build.GetBuild<MapBuildSchool>(g.world.battle.data.schoolID);
            return school == null ? null : g.world.unit.GetUnitsInArea(school.gridData.areaBaseID, true).ToArray().GetStrongestWUnit();
        }

        /// <summary>Sets a summon by the rule of its kind (OnBattleUnitInto, instead of the growth of the monsters).</summary>
        public static void ApplySummon(UnitCtrlBase e, UnitDataMonst m, SummonKind kind)
        {
            var rec = SummonLog == null ? null : new SummonRecord { Kind = kind.ToString(), Unit = e, Name = m.unitAttrItem?.id.ToString(), Grade = m.grade.value, BeforeAtk = m.attack.value, BeforeDef = m.defense.value, BeforeHp = m.maxHP.value };
            var self = new Power(m.attack.baseValue, m.defense.baseValue, m.maxHP.baseValue);
            Power owner; double sp = 0; long[] ownerBasis = null;
            if (kind == SummonKind.Guardian)
            {
                var w = SectStrongest();
                if (w == null) return;
                owner = new Power(w.GetDynProperty(UnitDynPropertyEnum.Attack).value, w.GetDynProperty(UnitDynPropertyEnum.Defense).value, w.GetDynProperty(UnitDynPropertyEnum.HpMax).value);
                ownerBasis = BASIS_DYN.Select(x => (long)w.GetDynProperty(x).value).ToArray();
                if (rec != null) rec.Owner = w.GetName();
            }
            else
            {
                var o = kind == SummonKind.Pet ? ModBattleEvent.PlayerUnit : e.GetOriginSummoner();
                if (o?.data == null) return;
                owner = new Power(o.data.attack.value, o.data.defense.value, o.data.maxHP.value);
                ownerBasis = Basis(o.data).Select(x => (long)x.value).ToArray();
                var ow = o.IsWorldUnit() ? o.GetWorldUnit() : null;
                if (ow != null) sp = StatBonus.Plus(ow, AdjTypeEnum.SummonPower) / 100d;
                if (rec != null) rec.Owner = ow?.GetName() ?? o.data?.TryCast<UnitDataMonst>()?.unitAttrItem?.id.ToString();
            }
            var r = Scale(kind, self, owner, sp);
            m.attack.baseValue = ValueHelper.SafeAddInt(0, r.Atk);
            m.defense.baseValue = ValueHelper.SafeAddInt(0, r.Def);
            m.maxHP.baseValue = Math.Max(1, ValueHelper.SafeAddInt(0, r.Hp));
            var bs = SummonRules.BasisShare(kind, Configs.SummonBalance);
            if (ownerBasis != null)
            {
                var basis = Basis(m);
                var petShare = SummonRules.Share(Configs.PlayerAffectSummon, "Bas", 0) * (1 + sp);
                for (var i = 0; i < basis.Length; i++)
                {
                    if (bs > 0) basis[i].baseValue = ValueHelper.SafeAddInt(0, ownerBasis[i] * bs);
                    else if (kind == SummonKind.Pet) basis[i].baseValue = ValueHelper.SafeAddInt(basis[i].baseValue, ownerBasis[i] * petShare);
                }
            }
            if (rec != null)
            {
                rec.OwnerAtk = (long)owner.Atk; rec.OwnerDef = (long)owner.Def; rec.OwnerHp = (long)owner.Hp;
                rec.AfterAtk = m.attack.value; rec.AfterDef = m.defense.value; rec.AfterHp = m.maxHP.value;
                SummonLog.Add(rec);
            }
        }
    }
}
