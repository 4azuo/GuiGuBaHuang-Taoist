using MOD_nE7UL2.Mod;
using System;
using System.Linq;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// What other mods ask of Taoist by reflection ("MOD_nE7UL2.Helper.TaoistApi", public static members, plain types:
    /// unit ids, stat names). Kept stable: a new member raises VERSION, none is removed or changed. Used by Myriad Races
    /// (the battle stats of the races). The stats are the special stats of Taoist's battle pipeline (StatBonus.STATS).
    /// </summary>
    public static class TaoistApi
    {
        public const int VERSION = 1;

        /// <summary>Taoist is loaded and a game is open (its events and configs ready).</summary>
        public static bool IsReady => ModMain.ModObj != null && SMLocalConfigsEvent.Instance?.Configs != null;

        /// <summary>The stats a source may add to: Nullify, EvadeChance, EvadeChanceMax, BlockChanceMax, BlockDmg,
        /// SCritChance, SCritChanceMax, SCritDamage, StealHp, StealMp, StealSp, Manashield, SkillCD, ItemCD, MinDamage,
        /// SkillDamage, RHp, RMp, RSp, RDp, SummonPower.</summary>
        public static string[] StatNames => StatBonus.STATS.ToArray();

        /// <summary>"count" (Nullify: the first N hits taken in a battle do no damage), "percent" (points of %: 5 = 5 %),
        /// "multiplier" (SCritDamage: 0.5 = the extra damage of a super crit +0.5 x the hit), "flat" (RHp / RMp / RSp / RDp:
        /// per tick of 0.2 s); null for an unknown stat.</summary>
        public static string StatUnit(string stat) => stat != null && StatBonus.UNITS.TryGetValue(stat, out var u) ? u : null;

        /// <summary>The hard cap of the total of a stat (base + refines + sources), 0 when none. The sources are cut to it.</summary>
        public static double StatCap(string stat) => stat != null && StatBonus.CAPS.TryGetValue(stat, out var c) ? c : 0;

        /// <summary>
        /// A provider of a source: (unit id, stat) -> value, called when Taoist computes a stat of a world unit (cached for
        /// the game month, the player recomputed outside battles: InvalidateStats after a change). Must be cheap;
        /// exceptions are caught (0). Negative values allowed. Registering again replaces it; a null provider removes it.
        /// <paramref name="displayKey"/>: a localText key of the source's name, shown with its values.
        /// </summary>
        public static bool RegisterStatProvider(string source, string displayKey, Func<string, string, double> provider) =>
            StatBonus.Register(source, displayKey, provider);

        /// <summary>A value of a source for one unit, for the game session (not saved: set it again at each load); 0 removes it.</summary>
        public static bool SetStatBonus(string source, string unitId, string stat, double value) => StatBonus.Set(source, unitId, stat, value);

        /// <summary>The total of every source for a unit (before the cap).</summary>
        public static double GetStatBonus(string unitId, string stat) => StatBonus.Raw(unitId, stat);

        /// <summary>The part of one source for a unit (its set value + its provider), as DocApi's GetStatusResist(source, ...).
        /// Two overloads: look the method up by its number of parameters.</summary>
        public static double GetStatBonus(string source, string unitId, string stat) =>
            StatBonus.Sources(unitId, stat).Where(x => x.source == source).Sum(x => x.value);

        /// <summary>The base of the stat for a unit: what a refine slot scales (AdjTypeEnum), to give "x % of the base".</summary>
        public static double GetStatBase(string unitId, string stat) => StatBonus.Base(Unit(unitId), stat);

        /// <summary>The value of the stat the battle uses: the base of the pipeline + refines + sources (capped).</summary>
        public static double GetStat(string unitId, string stat)
        {
            var w = Unit(unitId);
            var adj = StatBonus.Adj(stat);
            if (w == null || adj == null || !StatBonus.IsStat(stat)) return 0;
            var b = PipelineBase(w, stat);
            return b + StatBonus.Plus(w, adj, b);
        }

        /// <summary>Drops the cached values of a unit (a source changed for it: a race chosen...).</summary>
        public static void InvalidateStats(string unitId) => StatBonus.Invalidate(unitId);

        /// <summary>The base the battle pipeline starts from (not the refine base): the caps of the chances, the evade of
        /// the wind basis...; 0 for the stats that are only bonuses.</summary>
        public static double PipelineBase(WorldUnitBase w, string stat)
        {
            switch (stat)
            {
                case "EvadeChance": return BattleModifyEvent.GetEvadeBase(w);
                case "EvadeChanceMax": return BattleModifyEvent.GetEvadeMaxBase(w);
                case "BlockChanceMax": return BattleModifyEvent.GetBlockMaxBase(w);
                case "BlockDmg": return BattleModifyEvent.GetBlockDmgBase(w);
                case "SCritChance": return BattleModifyEvent.GetSCritChanceBase(w);
                case "SCritChanceMax": return BattleModifyEvent.GetSCritChanceMaxBase(w);
                case "SCritDamage": return BattleModifyEvent.GetSCritDamageBase(w);
                case "StealHp": return BattleModifyEvent.GetStealHpBase(w);
                case "StealMp": return BattleModifyEvent.GetStealMpBase(w);
                case "StealSp": return BattleModifyEvent.GetStealSpBase(w);
                case "MinDamage": return BattleModifyEvent.GetMinDmgBase(w);
                case "Manashield": return BattleManashieldEvent.GetManashieldBase(w);
                case "RHp": return BattleModifyEvent.GetHpRecoveryBase(w);
                case "RMp": return BattleModifyEvent.GetMpRecoveryBase(w);
                case "RSp": return BattleModifyEvent.GetSpRecoveryBase(w);
                case "RDp": return BattleModifyEvent.GetDpRecoveryBase(w);
                default: return 0;
            }
        }

        private static WorldUnitBase Unit(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return null;
            try { return g.world?.unit?.GetUnit(unitId); } catch { return null; }
        }
    }
}
