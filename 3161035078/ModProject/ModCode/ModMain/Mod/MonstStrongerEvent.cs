using EBattleTypeData;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Helper;
using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The stats of the monsters when they enter a battle (once a unit, monst_stronger_configs.json):
    /// - a plain monster: the S&amp;M rates, then its growths (area, time and kills, the player's attack, rebirths, basis);
    /// - a summon: a share of its owner (MonstStrongerEvent.Summons.cs);
    /// - the sect guardian and the venerable tortoise: a share of the boss of their realm (MonstStrongerEvent.Anchors.cs).
    /// </summary>
    [Cache(ModConst.MONST_STRONGER_EVENT)]
    public partial class MonstStrongerEvent : ModEvent
    {
        public static MonstStrongerEvent Instance { get; set; }
        public static MonstStrongerConfig Configs => MonstStrongerConfig.Conf;

        private static readonly MonstType[] COUNTED = { MonstType.Common, MonstType.Elite, MonstType.BOSS, MonstType.NPC };

        public IDictionary<MonstType, int> KillCounter { get; set; } = new Dictionary<MonstType, int>();

        /// <summary>The growth turns (GrowUpSpeed months each).</summary>
        public int Counter { get; set; } = 0;

        public override void OnLoadGame()
        {
            base.OnLoadGame();
            foreach (var t in COUNTED)
                if (!KillCounter.ContainsKey(t)) KillCounter.Add(t, 0);
        }

        /// <summary>A growth turn every GrowUpSpeed months: the counter, and the pets of the player 1 % stronger.</summary>
        public override void OnMonthly()
        {
            var ticks = ModMaster.Ticks(SMLocalConfigsEvent.Instance.Configs.GrowUpSpeed);
            for (var t = 0; t < ticks; t++)
            {
                Counter++;
                foreach (var pet in g.data.dataWorld.data.devilDemonData.potmonData.potMonList)
                {
                    pet.monstPropertyScale.atk = AddPotmonValue(pet.monstPropertyScale.atk, 0.01f);
                    pet.monstPropertyScale.def = AddPotmonValue(pet.monstPropertyScale.def, 0.01f);
                    pet.monstPropertyScale.hp = AddPotmonValue(pet.monstPropertyScale.hp, 0.01f);
                }
            }
        }

        /// <summary>A "type|value" scale of a pet raised by rate.</summary>
        private static string AddPotmonValue(string scale, float rate)
        {
            var s = scale.Split('|');
            var value = s[1].Parse<float>();
            return $"{s[0].Parse<int>()}|{((double)value + value * rate).ToIntClamp()}";
        }

        public override void OnBattleUnitDie(UnitDie e)
        {
            base.OnBattleUnitDie(e);
            ForgetUnit(e?.unit);
            var m = e?.unit?.data?.TryCast<UnitDataMonst>();
            if (m != null && KillCounter.ContainsKey(m.monstType))
                KillCounter[m.monstType]++;
        }

        public override void OnBattleUnitInto(UnitCtrlBase e)
        {
            base.OnBattleUnitInto(e);
            if (e == null || _makingReference || !e.IsMonster()) return;
            var m = e.data?.TryCast<UnitDataMonst>();
            if (m == null) return;

            if (e.IsSectGuardian())
            {
                ApplySectGuardian(e, m);
                return;
            }
            if (SpiritlockEvent.IsTortoise(m))
            {
                ApplyTortoise(e, m);
                return;
            }
            // a devil demon of the other side (the imps' duel of the mythical gourd quest: the ugly sage's imp): the game's
            // own stats (it took the player's as a pet of the player before: no win possible)
            if (IsForeignPotmon(e)) return;
            var kind = LegacySummons ? SummonRules.SummonKind.None : KindOf(e);
            RecordSummon(e, kind);
            if (kind == SummonRules.SummonKind.Doc) return;
            if (kind != SummonRules.SummonKind.None)
            {
                ApplySummon(e, m, kind);
                e.data.hp = e.data.maxHP.value;
                return;
            }
            Grow(e, m);
        }

        /// <summary>A plain monster: the S&amp;M rates, then every growth on the stats after them; its HP full (record: its
        /// growth in the balance measure; not for the reference boss of the guardian / tortoise).</summary>
        private void Grow(UnitCtrlBase e, UnitDataMonst m, bool record = true)
        {
            var gameLvl = GameHelper.GetGameLevel().Parse<int>();
            var sm = SMLocalConfigsEvent.Instance;
            // the max HP before every growth: the growth = after / before (the measure, TW-xx)
            var hpStart = System.Math.Max(1, m.maxHP.baseValue);

            m.attack.baseValue = sm.Calculate(m.attack.baseValue, sm.Configs.AddAtkRate).ToIntClamp();
            m.defense.baseValue = sm.Calculate(m.defense.baseValue, sm.Configs.AddDefRate).ToIntClamp();
            m.maxHP.baseValue = sm.Calculate(m.maxHP.baseValue, sm.Configs.AddHpRate).ToIntClamp();
            foreach (var b in Basis(m))
                b.baseValue = sm.Calculate(b.value, sm.Configs.AddBasisRate).ToIntClamp();

            // TB-24 only: the summons as before 6.6.0 (grown, plus the player's stats)
            if (LegacySummons && e.IsSummoned()) AddPlayerShare(e, m);

            // every growth is a share of the stats after the S&M rates
            double atk = m.attack.baseValue, def = m.defense.baseValue, mhp = m.maxHP.baseValue;
            void AddGrowth(double r)
            {
                m.attack.baseValue = ValueHelper.SafeAddInt(m.attack.baseValue, atk * r * Configs.AtkR);
                m.defense.baseValue = ValueHelper.SafeAddInt(m.defense.baseValue, def * r * Configs.DefR);
                m.maxHP.baseValue = ValueHelper.SafeAddInt(m.maxHP.baseValue, mhp * r * Configs.MHpR);
            }

            if (Configs.AreaBonus.TryGetValue(g.world.playerUnit.GetUnitPosAreaId(), out var area))
                AddGrowth(area * gameLvl);
            if (Configs.GrowRate.TryGetValue(m.monstType, out var grow))
                AddGrowth(Configs.Growth(Counter, KillCounter.TryGetValue(m.monstType, out var kills) ? kills : 0, grow, Configs.KillGrowRate[m.monstType], m.grade.value, gameLvl));
            AddGrowth(RebirthEvent.Instance.TotalGradeLvl * Configs.RebirthAffect * gameLvl);

            // S&M MonsterPropertiesDependOnPlayerProperties: HP from the attack of the player
            if (sm.Configs.MonsterPropertiesDependOnPlayerProperties && Configs.PlayerAtk2Hp.TryGetValue(m.monstType, out var atk2Hp))
                m.maxHP.baseValue = ValueHelper.SafeAddInt(m.maxHP.baseValue, g.world.playerUnit.GetDynProperty(UnitDynPropertyEnum.Attack).value * atk2Hp * gameLvl);

            var basisMul = Configs.BasisMultiplier(m.grade.value, gameLvl);
            foreach (var b in Basis(m))
                b.baseValue = ValueHelper.SafeMulInt(b.baseValue, basisMul);

            // the basis of the body raises the defense, wind the move speed
            var bodyDef = (m.basisFist.value + m.basisPalm.value + m.basisFinger.value) / 3.0 / 1000.0 + m.basisEarth.value / 1000.0;
            m.defense.baseValue = ValueHelper.SafeAddInt(m.defense.baseValue, bodyDef * m.defense.baseValue);
            m.moveSpeed.baseValue = ValueHelper.SafeAddInt(m.moveSpeed.baseValue, m.basisWind.value / 100.0);

            if (record && CalibrationKind(e, m) != null)
                RecordHpGrowth(e, m.maxHP.baseValue / (double)hpStart, hpStart);
            ClampToIntRange(m);
            e.data.hp = e.data.maxHP.value;
        }

        /// <summary>TB-24 only (LegacySummons): the share of the player's stats a summon got before 6.6.0, x its owner's SummonPower.</summary>
        private static void AddPlayerShare(UnitCtrlBase e, UnitDataMonst m)
        {
            var owner = e.GetOriginSummoner();
            var sp = 1d + (owner != null && owner.IsWorldUnit() ? StatBonus.Plus(owner.GetWorldUnit(), AdjTypeEnum.SummonPower) / 100d : 0d);
            var p = ModBattleEvent.PlayerUnit.data;
            var share = Configs.PlayerAffectSummon;
            m.attack.baseValue = ValueHelper.SafeAddInt(m.attack.baseValue, p.attack.value * share["Atk"] * sp);
            m.defense.baseValue = ValueHelper.SafeAddInt(m.defense.baseValue, p.defense.value * share["Def"] * sp);
            m.maxHP.baseValue = ValueHelper.SafeAddInt(m.maxHP.baseValue, p.hp * share["MHp"] * sp);
            var mine = Basis(m);
            var player = Basis(p);
            for (var i = 0; i < mine.Length; i++)
                mine[i].baseValue = ValueHelper.SafeAddInt(mine[i].baseValue, player[i].value * share["Bas"] * sp);
        }

        /// <summary>The kind of a monster in the balance measure: null for the summons, the pets, the sect guardians and the NPC monsters.</summary>
        public static string CalibrationKind(UnitCtrlBase e, UnitDataMonst m)
        {
            if (e == null || m == null || e.IsSummoned() || e.IsPotmon() || e.IsSectGuardian()) return null;
            if (SpiritlockEvent.IsTortoise(m)) return HpCalibration.TORTOISE;
            switch (m.monstType)
            {
                case MonstType.Common: return HpCalibration.COMMON;
                case MonstType.Elite: return HpCalibration.ELITE;
                case MonstType.BOSS: return HpCalibration.BOSS;
                default: return null;
            }
        }
    }
}
