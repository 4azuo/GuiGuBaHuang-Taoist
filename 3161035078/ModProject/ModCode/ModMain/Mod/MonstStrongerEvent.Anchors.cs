using MOD_nE7UL2.Helper;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using static MOD_nE7UL2.Helper.SummonRules;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The sect guardian and the venerable tortoise (Helper/AnchorRules): neither a summon nor a growing monster, a share of
    /// the boss of their realm. The boss: the area boss of the game of that realm, made for a moment in the battle (once a
    /// realm a battle), grown like every monster, read, removed.
    /// </summary>
    public partial class MonstStrongerEvent
    {
        /// <summary>The stats of the boss of a realm: attack, defense, max HP and the 12 basis.</summary>
        public sealed class BossStats
        {
            public Power Power;
            public double[] Basis = new double[12];
        }

        // the boss of each realm, once a battle (null: it could not be made)
        private static readonly Dictionary<int, BossStats> _bosses = new Dictionary<int, BossStats>();
        // a reference boss is being made: left out of OnBattleUnitInto
        private static bool _makingReference;

        private static void ClearAnchors() => _bosses.Clear();

        /// <summary>The boss of a realm in this battle (null: none could be made).</summary>
        public static BossStats ReferenceBoss(int grade)
        {
            NewBattleIfNeeded();
            grade = Math.Max(1, Math.Min(AnchorRules.REFERENCE_BOSS.Length, grade));
            if (_bosses.TryGetValue(grade, out var cached)) return cached;
            BossStats r = null;
            UnitCtrlBase u = null;
            _makingReference = true;
            try
            {
                var pos = (UnityEngine.Vector2)ModBattleEvent.SceneBattle.battleMap.roomCenterPosi;
                u = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(AnchorRules.ReferenceBossId(grade), pos, UnitType.Monst, AnchorRules.ReferenceLevel(grade));
                var m = u?.data?.TryCast<UnitDataMonst>();
                if (m != null && Instance != null)
                {
                    Instance.Grow(u, m, false);
                    r = new BossStats
                    {
                        Power = new Power(m.attack.value, m.defense.value, m.maxHP.value),
                        Basis = Basis(m).Select(x => (double)x.value).ToArray(),
                    };
                }
            }
            catch (Exception ex) { DebugHelper.WriteLine($"MonstStrongerEvent: the boss of realm {grade}: {ex.Message}"); }
            finally
            {
                _makingReference = false;
                if (u != null)
                {
                    try { ModBattleEvent.SceneBattle.unit.RemoveUnit(u); u.Destroy(false); } catch { }
                }
            }
            _bosses[grade] = r;
            return r;
        }

        /// <summary>The sect guardian: the boss of the realm of the sect war (its grade; the player's when it has none) x
        /// SectGuardian; the game's own stats when no boss could be made.</summary>
        public static void ApplySectGuardian(UnitCtrlBase e, UnitDataMonst m, int grade = 0)
        {
            if (grade <= 0) grade = m.grade.value > 0 ? m.grade.value : g.world.playerUnit.GetGradeLvl();
            ApplyAnchor(e, m, grade, Configs.SectGuardian);
        }

        /// <summary>The venerable tortoise: the boss of its realm x Tortoise.</summary>
        public static void ApplyTortoise(UnitCtrlBase e, UnitDataMonst m) =>
            ApplyAnchor(e, m, m.grade.value > 0 ? m.grade.value : g.world.playerUnit.GetGradeLvl(), Configs.Tortoise);

        private static void ApplyAnchor(UnitCtrlBase e, UnitDataMonst m, int grade, Dictionary<string, double> shares)
        {
            var boss = ReferenceBoss(grade);
            if (boss != null)
            {
                FitPower(m, AnchorRules.Of(boss.Power, shares));
                var basis = Basis(m);
                for (var i = 0; i < basis.Length; i++)
                    if (boss.Basis[i] > 0) Fit(basis[i], AnchorRules.Basis(boss.Basis[i], shares));
                ClampToIntRange(m);
            }
            RecordHpGrowth(e, 1, m.maxHP.value);
            e.data.hp = e.data.maxHP.value;
        }
    }
}
