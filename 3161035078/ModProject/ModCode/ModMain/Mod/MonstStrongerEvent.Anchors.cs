using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using static MOD_nE7UL2.Helper.SummonRules;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The units a battle is fought around (Helper/AnchorRules): neither a summon nor a growing monster.
    /// - The sect guardian: the mean of the NPCs of the realm of the sect war (its grade) x SectGuardian.
    /// - The venerable tortoise: the mean of the monsters of its battle x Tortoise, set again as each one enters (its HP
    ///   ratio kept); the game's own stats until the first.
    /// </summary>
    public partial class MonstStrongerEvent
    {
        /// <summary>The mean of the NPCs of a realm: attack, defense, max HP and the 12 basis.</summary>
        public sealed class UnitMean
        {
            public Power Power;
            public double[] Basis = new double[12];
            public int Count;
        }

        // the mean of the NPCs of a realm, once a battle
        private static readonly Dictionary<int, UnitMean> _npcMeans = new Dictionary<int, UnitMean>();
        // the monsters of the battle (their sum) and its tortoises
        private static UnitMean _monsterSum = new UnitMean();
        private static readonly List<UnitCtrlBase> _tortoises = new List<UnitCtrlBase>();

        private static void ClearAnchors()
        {
            _npcMeans.Clear();
            _monsterSum = new UnitMean();
            _tortoises.Clear();
        }

        /// <summary>The mean of the living NPCs of the world of a realm (the player left out; none: null).</summary>
        public static UnitMean NpcMean(int grade)
        {
            NewBattleIfNeeded();
            if (_npcMeans.TryGetValue(grade, out var cached)) return cached;
            var npcs = g.world.unit.GetUnits().ToArray().Where(x => x != null && !x.isDie && !x.IsPlayer() && x.GetGradeLvl() == grade).ToList();
            UnitMean r = null;
            if (npcs.Count > 0)
            {
                r = new UnitMean
                {
                    Count = npcs.Count,
                    Power = AnchorRules.Mean(npcs.Select(x => new Power(x.GetDynProperty(UnitDynPropertyEnum.Attack).value, x.GetDynProperty(UnitDynPropertyEnum.Defense).value, x.GetDynProperty(UnitDynPropertyEnum.HpMax).value))),
                };
                for (var i = 0; i < BASIS_DYN.Length; i++)
                    r.Basis[i] = npcs.Average(x => (double)x.GetDynProperty(BASIS_DYN[i]).value);
            }
            _npcMeans[grade] = r;
            return r;
        }

        /// <summary>The sect guardian: the NPCs of the realm of the sect war (its grade; the player's when it has none) x
        /// SectGuardian; the game's own stats when no NPC is of that realm.</summary>
        public static void ApplySectGuardian(UnitCtrlBase e, UnitDataMonst m, int grade = 0)
        {
            if (grade <= 0) grade = m.grade.value > 0 ? m.grade.value : g.world.playerUnit.GetGradeLvl();
            var mean = NpcMean(grade);
            if (mean != null) Set(m, mean, Configs.SectGuardian);
            RecordHpGrowth(e, 1, m.maxHP.value);
            e.data.hp = e.data.maxHP.value;
        }

        /// <summary>A tortoise enters: set by the monsters already in the battle.</summary>
        public static void ApplyTortoise(UnitCtrlBase e, UnitDataMonst m)
        {
            NewBattleIfNeeded();
            _tortoises.Add(e);
            if (_monsterSum.Count > 0) SetTortoise(e, m);
            RecordHpGrowth(e, 1, m.maxHP.value);
            e.data.hp = e.data.maxHP.value;
        }

        /// <summary>A monster grown: counted in the mean of the battle, the tortoises set again.</summary>
        private static void OnMonsterGrown(UnitCtrlBase e, UnitDataMonst m)
        {
            if (e.IsSummoned() || e.IsPotmon() || m.monstType == MonstType.NPC) return;
            NewBattleIfNeeded();
            var s = _monsterSum;
            s.Power = new Power(s.Power.Atk + m.attack.value, s.Power.Def + m.defense.value, s.Power.Hp + m.maxHP.value);
            var basis = Basis(m);
            for (var i = 0; i < basis.Length; i++) s.Basis[i] += basis[i].value;
            s.Count++;
            _tortoises.RemoveAll(x => x == null || x.isDie);
            foreach (var t in _tortoises)
                SetTortoise(t, t.data.TryCast<UnitDataMonst>());
        }

        private static void SetTortoise(UnitCtrlBase e, UnitDataMonst m)
        {
            if (m == null) return;
            var s = _monsterSum;
            var mean = new UnitMean { Count = s.Count, Power = s.Power.Times(1d / s.Count, 1d / s.Count, 1d / s.Count), Basis = s.Basis.Select(x => x / s.Count).ToArray() };
            var ratio = e.data.maxHP.value > 0 ? (double)e.data.hp / e.data.maxHP.value : 1;
            Set(m, mean, Configs.Tortoise);
            e.data.hp = Math.Max(1, (int)(e.data.maxHP.value * Math.Min(1, ratio)));
        }

        /// <summary>Attack, defense, max HP and basis of a unit: the mean x the shares.</summary>
        private static void Set(UnitDataMonst m, UnitMean mean, Dictionary<string, double> shares)
        {
            FitPower(m, AnchorRules.Of(mean.Power, shares));
            var basis = Basis(m);
            for (var i = 0; i < basis.Length; i++)
                if (mean.Basis[i] > 0) Fit(basis[i], AnchorRules.Basis(mean.Basis[i], shares));
            ClampToIntRange(m);
        }
    }
}
